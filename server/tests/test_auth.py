"""Supabase 흉내로 확인하는 가입·빠른 시작·계정 변경.
실행: uv run --with-requirements requirements.txt python tests/test_auth.py
"""
import sys
import uuid
from pathlib import Path

import httpx

sys.path.insert(0, str(Path(__file__).parent.parent))

from fastapi.testclient import TestClient

from app import auth, supabase
from app.main import app

users, names, tokens = {}, {}, {}  # id -> {email, password}, id -> 닉네임, 토큰 -> id
busy = False


def reply(status, body=None):
    return httpx.Response(status, json=body if body is not None else {})


async def fake(method, path, *, token=None, params=None, json=None):
    user_id = path.rsplit("/", 1)[-1]
    if path == "/auth/v1/user":
        return reply(200, {"id": tokens[token], "email": users[tokens[token]]["email"]}) if token in tokens else reply(403)
    if path == "/auth/v1/token":
        if busy:
            return reply(429)
        found = tokens.pop(json["refresh_token"], None) if params["grant_type"] == "refresh_token" else next(
            (k for k, u in users.items() if (u["email"], u["password"]) == (json["email"], json["password"])), None)
        if not found:
            return reply(400)
        made = {"access_token": uuid.uuid4().hex, "refresh_token": uuid.uuid4().hex, "expires_in": 3600}
        tokens.update({made["access_token"]: found, made["refresh_token"]: found})
        return reply(200, made)
    if path.startswith("/auth/v1/admin/users"):
        if method == "DELETE":
            users.pop(user_id)
            return reply(200)
        user_id = str(uuid.uuid4()) if method == "POST" else user_id
        if any(u["email"] == json.get("email") for k, u in users.items() if k != user_id):
            return reply(422, {"error_code": "email_exists", "msg": "exists"})
        users[user_id] = {**users.get(user_id, {}), **json}
        if method == "PUT" and "password" in json:  # Supabase처럼 예전 로그인을 끊는다
            for key in [k for k, v in tokens.items() if v == user_id]:
                tokens.pop(key)
        return reply(200, {"id": user_id})
    if path == "/rest/v1/rpc/init_player" or method == "PATCH":
        user_id, name = (json["p_user"], json["p_nickname"]) if method == "POST" else (params["user_id"][3:], json["nickname"])
        if any(v == name for k, v in names.items() if k != user_id):
            return reply(409, {"code": "23505"})
        names[user_id] = name
        return httpx.Response(204)
    if path == "/rest/v1/profiles":
        key = params["user_id"][3:]
        return reply(200, [{"nickname": names[key]}] if key in names else [])
    raise AssertionError((method, path))


supabase.request = fake
client = TestClient(app)


def bearer(session):
    return {"Authorization": "Bearer " + session["access_token"]}


# 빠른 시작: 지어 준 아이디와 비밀번호로 다시 로그인할 수 있다
me = client.post("/auth/quick").json()
assert auth._login_id(me["login_id"]) == me["login_id"] and auth._nickname(me["nickname"]) == me["nickname"]
assert all(2 <= len(f"{mood}펭귄9999") <= 12 for mood in auth.MOODS)
assert client.get("/auth/account", headers=bearer(me)).json() == {"login_id": me["login_id"], "nickname": me["nickname"]}
assert "access_token" in client.post("/auth/login", json={"login_id": me["login_id"].upper(), "password": me["password"]}).json()

# 이름이 겹치면 다시 짓고, 겹쳤던 계정은 남기지 않는다
numbers = iter([7, 7, 8])
original, auth.secrets.randbelow = auth.secrets.randbelow, lambda _: next(numbers)
moods, auth.MOODS = auth.MOODS, ("졸린",)
first, second = client.post("/auth/quick").json(), client.post("/auth/quick").json()
assert (first["nickname"], second["nickname"]) == ("졸린펭귄8", "졸린펭귄9") and len(users) == len(names) == 3
auth.secrets.randbelow, auth.MOODS = original, moods

# 직접 가입: 아이디도 이메일도 되고, 겹치면 무엇이 겹쳤는지 알려 준다
join = {"login_id": "hello_1", "password": "secret1", "nickname": "안녕 펭귄"}
assert "refresh_token" in client.post("/auth/signup", json=join).json()
assert client.post("/auth/signup", json=join).json()["code"] == "ID_TAKEN"
assert client.post("/auth/signup", json={**join, "login_id": "a@b.co"}).json()["code"] == "NICKNAME_TAKEN"
assert client.post("/auth/signup", json={**join, "login_id": "a@b.co", "nickname": "이메일"}).status_code == 200
for bad in ({"login_id": "한글아이디"}, {"login_id": "abc"}, {"login_id": "x" + auth.ID_DOMAIN}, {"password": "12345"},
            {"nickname": "<size=99>"}, {"nickname": "가"}, {"nickname": "가" * 13}):
    assert client.post("/auth/signup", json={**join, "login_id": "other_1", **bad}).status_code == 422, bad

# 계정 바꾸기: 보낸 것만 바뀐다. 비밀번호를 바꾸면 새 토큰이 오고 예전 토큰은 끊긴다
assert client.put("/auth/account", json={"nickname": "새이름"}).json()["code"] == "UNAUTHORIZED"
assert client.put("/auth/account", json={"nickname": "새이름"}, headers=bearer(me)).json() == {"login_id": me["login_id"], "nickname": "새이름"}
assert client.put("/auth/account", json={"nickname": "안녕 펭귄"}, headers=bearer(me)).json()["code"] == "NICKNAME_TAKEN"
assert client.put("/auth/account", json={"nickname": "또다른", "login_id": "hello_1"}, headers=bearer(me)).json()["code"] == "ID_TAKEN"
assert client.get("/auth/account", headers=bearer(me)).json()["nickname"] == "새이름"  # 아이디가 안 되면 이름도 그대로
fresh = client.put("/auth/account", json={"login_id": "my_id", "password": "newpass"}, headers=bearer(me)).json()
assert (fresh["login_id"], fresh["nickname"]) == ("my_id", "새이름")
assert client.get("/auth/account", headers=bearer(me)).json()["code"] == "UNAUTHORIZED"
assert client.get("/auth/account", headers=bearer(fresh)).json()["login_id"] == "my_id"
assert client.post("/auth/login", json={"login_id": me["login_id"], "password": me["password"]}).json()["code"] == "INVALID_CREDENTIALS"

# 이어하기: 접속이 몰려 막힌 것과 로그인이 끊긴 것을 구분한다
busy = True
assert client.post("/auth/refresh", json={"refresh_token": fresh["refresh_token"]}).json()["code"] == "SERVER_ERROR"
busy = False
assert "access_token" in client.post("/auth/refresh", json={"refresh_token": fresh["refresh_token"]}).json()
assert client.post("/auth/refresh", json={"refresh_token": "nope"}).json()["code"] == "UNAUTHORIZED"
print("AUTH OK")
