from fastapi import APIRouter, Header
from pydantic import BaseModel, Field

from . import supabase
from .errors import ApiError

router = APIRouter(prefix="/auth")


class Credentials(BaseModel):
    email: str = Field(min_length=3, max_length=100)
    password: str = Field(min_length=6, max_length=72)


class Signup(Credentials):
    nickname: str = Field(min_length=2, max_length=12)


class Refresh(BaseModel):
    refresh_token: str


async def _token(grant_type: str, body: dict, fail_code: str) -> dict:
    response = await supabase.request("POST", "/auth/v1/token", params={"grant_type": grant_type}, json=body)
    if response.is_error:
        raise ApiError(fail_code)
    data = response.json()
    return {key: data[key] for key in ("access_token", "refresh_token", "expires_in")}


@router.post("/signup")
async def signup(body: Signup):
    # 게임잼용: 이메일 인증 없이 바로 가입
    response = await supabase.request(
        "POST", "/auth/v1/admin/users",
        json={"email": body.email, "password": body.password, "email_confirm": True})
    if response.is_error:
        if response.json().get("error_code") == "email_exists":
            raise ApiError("EMAIL_TAKEN")
        raise ApiError("BAD_REQUEST", response.json().get("msg", "가입할 수 없습니다"))
    user_id = response.json()["id"]

    created = await supabase.request(
        "POST", "/rest/v1/rpc/init_player", json={"p_user": user_id, "p_nickname": body.nickname})
    if created.is_error:
        await supabase.request("DELETE", f"/auth/v1/admin/users/{user_id}")
        if created.json().get("code") == "23505":
            raise ApiError("NICKNAME_TAKEN")
        raise ApiError("SERVER_ERROR", "유저 생성 실패")
    return await _token("password", {"email": body.email, "password": body.password}, "SERVER_ERROR")


@router.post("/login")
async def login(body: Credentials):
    return await _token("password", body.model_dump(), "INVALID_CREDENTIALS")


@router.post("/refresh")
async def refresh(body: Refresh):
    return await _token("refresh_token", body.model_dump(), "UNAUTHORIZED")


async def current_user(authorization: str = Header(default="")) -> str:
    scheme, _, token = authorization.partition(" ")
    if scheme.lower() != "bearer" or not token:
        raise ApiError("UNAUTHORIZED")
    response = await supabase.request("GET", "/auth/v1/user", token=token)
    if response.is_error:
        raise ApiError("UNAUTHORIZED")
    return response.json()["id"]
