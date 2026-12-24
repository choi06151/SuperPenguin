"""Supabase 없이 확인하는 API 기본 동작.
실행: uv run --with-requirements requirements.txt python tests/test_api.py
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).parent.parent))

from fastapi.testclient import TestClient

from app import supabase
from app.auth import current_user
from app.main import app

client = TestClient(app)
assert client.get("/health").json() == {"ok": True}
assert client.get("/player").json()["code"] == "UNAUTHORIZED"
assert client.put("/player", json={"version": 0, "money": 1, "intel": 1}).json()["code"] == "UNAUTHORIZED"
assert client.get("/ranking", headers={"Authorization": "Basic x"}).json()["code"] == "UNAUTHORIZED"  # 토큰이 틀리면 거절
assert client.post("/auth/login", json={}).json()["code"] == "BAD_REQUEST"

# 순위표는 로그인 없이도 열리고, 저장은 정수 범위를 넘는 수도 받는다
calls = []


async def fake_rpc(name, args):
    calls.append((name, args))
    return {"ok": True}


supabase.rpc = fake_rpc
assert client.get("/ranking").json() == {"ok": True} and calls[-1] == ("get_ranking", {"p_user": None})
assert client.get("/visit", params={"nickname": "배고픈펭귄"}).json() == {"ok": True}
assert calls[-1] == ("get_visit", {"p_nickname": "배고픈펭귄"})
assert client.get("/visit").status_code == 422 and client.get("/visit", params={"nickname": "가"}).status_code == 422
app.dependency_overrides[current_user] = lambda: "me"
huge = {"version": 3, "money": 6.6e147, "intel": 1.4e131, "height": 1.4e105}
assert client.put("/player", json=huge).status_code == 200 and calls[-1][1]["p_intel"] == 1.4e131
assert client.put("/player", content='{"version":0,"money":Infinity,"intel":1}', headers={"Content-Type": "application/json"}).status_code == 422
assert client.put("/player", json={**huge, "money": 1e301}).status_code == 422
print("API OK")
