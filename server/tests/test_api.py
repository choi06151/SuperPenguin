"""Supabase 없이 확인하는 API 기본 동작.
실행: uv run --with-requirements requirements.txt python tests/test_api.py
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).parent.parent))

from fastapi.testclient import TestClient

from app.main import app

client = TestClient(app)
assert client.get("/health").json() == {"ok": True}
assert client.get("/player").json()["code"] == "UNAUTHORIZED"
assert client.post("/auth/login", json={}).json()["code"] == "BAD_REQUEST"
print("API OK")
