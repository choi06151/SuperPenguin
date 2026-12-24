import re
import secrets
from typing import Annotated

from fastapi import APIRouter, Header
from pydantic import AfterValidator, BaseModel, Field

from . import supabase
from .errors import ApiError

router = APIRouter(prefix="/auth")

# Supabase는 이메일로만 가입하므로, 이메일이 아닌 아이디에는 우리 서버 주소를 붙여 저장한다. 메일은 보내지 않는다.
ID_DOMAIN = "@skycastle-api.onrender.com"
LETTERS = "abcdefghjkmnpqrstuvwxyz23456789"  # 헷갈리는 글자(l, 1, o, 0, i)는 뺀다
MOODS = ("뒤뚱뒤뚱", "배고픈", "졸린", "꽁꽁언", "미끄러운", "엉뚱한", "날쌘", "통통한", "멍한", "수줍은", "용감한", "춤추는",
         "심심한", "느긋한", "퇴근하는", "반짝이는", "수상한", "소심한", "우아한", "바쁜")
QUICK_TRIES = 5


def _login_id(value: str) -> str:
    value = value.strip().lower()
    if not re.fullmatch(r"[a-z0-9_]{4,20}|[^@\s]+@[^@\s]+", value) or value.endswith(ID_DOMAIN):
        raise ValueError("아이디 형식이 아닙니다")
    return value


def _nickname(value: str) -> str:
    # 순위표에 그대로 그려지므로 글꼴에 있는 글자만 받고, 글자 크기를 바꾸는 태그 같은 것은 막는다
    value = value.strip()
    if not re.fullmatch(r"[0-9A-Za-z가-힣ㄱ-ㅎㅏ-ㅣ_ ]{2,12}", value):
        raise ValueError("닉네임 형식이 아닙니다")
    return value


LoginId = Annotated[str, Field(max_length=100), AfterValidator(_login_id)]
Password = Annotated[str, Field(min_length=6, max_length=72)]
Nickname = Annotated[str, Field(max_length=40), AfterValidator(_nickname)]


class Credentials(BaseModel):
    login_id: LoginId
    password: Password


class Signup(Credentials):
    nickname: Nickname


class AccountChange(BaseModel):
    """바꿀 것만 보낸다."""
    login_id: LoginId | None = None
    password: Password | None = None
    nickname: Nickname | None = None


class Refresh(BaseModel):
    refresh_token: str


def _email(login_id: str) -> str:
    return login_id if "@" in login_id else login_id + ID_DOMAIN


async def _token(grant_type: str, body: dict, fail_code: str) -> dict:
    response = await supabase.request("POST", "/auth/v1/token", params={"grant_type": grant_type}, json=body)
    if response.status_code == 429:  # 계정이 틀린 것이 아니다. 클라이언트가 저장한 계정을 지우지 않게 구분한다
        raise ApiError("SERVER_ERROR", "지금 접속이 많아요. 잠시 뒤 다시 눌러 주세요")
    if response.is_error:
        raise ApiError(fail_code)
    data = response.json()
    return {key: data[key] for key in ("access_token", "refresh_token", "expires_in")}


async def _password_token(login_id: str, password: str, fail_code: str) -> dict:
    return await _token("password", {"email": _email(login_id), "password": password}, fail_code)


def _check_auth(response):
    if response.is_error:
        body = response.json()
        if body.get("error_code") == "email_exists":
            raise ApiError("ID_TAKEN")
        raise ApiError("BAD_REQUEST", body.get("msg", "계정을 저장할 수 없습니다"))


def _check_nickname(response):
    if response.is_error:
        if response.json().get("code") == "23505":
            raise ApiError("NICKNAME_TAKEN")
        raise ApiError("SERVER_ERROR", "닉네임을 저장할 수 없습니다")


async def _create(login_id: str, password: str, nickname: str) -> dict:
    # 게임잼용: 이메일 인증 없이 바로 가입
    response = await supabase.request(
        "POST", "/auth/v1/admin/users", json={"email": _email(login_id), "password": password, "email_confirm": True})
    _check_auth(response)
    user_id = response.json()["id"]
    created = await supabase.request("POST", "/rest/v1/rpc/init_player", json={"p_user": user_id, "p_nickname": nickname})
    if created.is_error:
        await supabase.request("DELETE", f"/auth/v1/admin/users/{user_id}")
    _check_nickname(created)
    return await _password_token(login_id, password, "SERVER_ERROR")


@router.post("/signup")
async def signup(body: Signup):
    return await _create(body.login_id, body.password, body.nickname)


@router.post("/quick")
async def quick():
    """입력 없이 가입한다. 아이디·비밀번호·닉네임을 지어서 토큰과 함께 돌려준다. 비밀번호는 이때만 알려 준다."""
    for left in reversed(range(QUICK_TRIES)):
        login_id = "penguin_" + "".join(secrets.choice(LETTERS) for _ in range(6))
        password = "".join(secrets.choice(LETTERS) for _ in range(10))
        nickname = f"{secrets.choice(MOODS)}펭귄{secrets.randbelow(9999) + 1}"
        try:
            tokens = await _create(login_id, password, nickname)
        except ApiError as error:
            if left and error.code in ("ID_TAKEN", "NICKNAME_TAKEN"):
                continue  # 겹치면 다시 짓는다
            raise
        return {**tokens, "login_id": login_id, "password": password, "nickname": nickname}


@router.post("/login")
async def login(body: Credentials):
    return await _password_token(body.login_id, body.password, "INVALID_CREDENTIALS")


@router.post("/refresh")
async def refresh(body: Refresh):
    return await _token("refresh_token", body.model_dump(), "UNAUTHORIZED")


async def _user(authorization: str) -> dict:
    scheme, _, token = authorization.partition(" ")
    if scheme.lower() != "bearer" or not token:
        raise ApiError("UNAUTHORIZED")
    response = await supabase.request("GET", "/auth/v1/user", token=token)
    if response.is_error:
        raise ApiError("UNAUTHORIZED")
    return response.json()


async def current_user(authorization: str = Header(default="")) -> str:
    return (await _user(authorization))["id"]


async def optional_user(authorization: str = Header(default="")) -> str | None:
    """로그인하지 않았으면 None. 토큰을 보냈는데 만료됐으면 클라이언트가 갱신하도록 UNAUTHORIZED를 낸다."""
    return await current_user(authorization) if authorization else None


async def _saved_nickname(user_id: str) -> str:
    rows = await supabase.select("profiles", user_id=f"eq.{user_id}")
    if not rows:
        raise ApiError("NO_PLAYER")
    return rows[0]["nickname"]


async def _rename(user_id: str, nickname: str):
    _check_nickname(await supabase.request(
        "PATCH", "/rest/v1/profiles", params={"user_id": f"eq.{user_id}"}, json={"nickname": nickname}))


@router.get("/account")
async def account(authorization: str = Header(default="")):
    user = await _user(authorization)
    return {"login_id": user["email"].removesuffix(ID_DOMAIN), "nickname": await _saved_nickname(user["id"])}


@router.put("/account")
async def change_account(body: AccountChange, authorization: str = Header(default="")):
    """비밀번호를 바꾸면 Supabase가 예전 로그인을 모두 끊으므로, 새 토큰을 함께 돌려준다."""
    user = await _user(authorization)
    before = await _saved_nickname(user["id"])
    login_id = body.login_id or user["email"].removesuffix(ID_DOMAIN)
    if body.nickname and body.nickname != before:
        await _rename(user["id"], body.nickname)
    changes = {}
    if body.login_id:
        changes |= {"email": _email(body.login_id), "email_confirm": True}
    if body.password:
        changes["password"] = body.password
    if changes:
        try:
            _check_auth(await supabase.request("PUT", f"/auth/v1/admin/users/{user['id']}", json=changes))
        except ApiError:
            if body.nickname and body.nickname != before:
                await _rename(user["id"], before)  # 하나라도 안 되면 모두 그대로 둔다
            raise
    tokens = await _password_token(login_id, body.password, "SERVER_ERROR") if body.password else {}
    return {**tokens, "login_id": login_id, "nickname": body.nickname or before}
