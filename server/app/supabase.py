"""Supabase REST 호출. secret key는 서버에서만 쓴다."""
import httpx

from . import config
from .errors import ApiError

client = httpx.AsyncClient(timeout=10)


async def request(method: str, path: str, *, token: str | None = None, **kwargs) -> httpx.Response:
    key = config.SUPABASE_SECRET_KEY
    if not config.SUPABASE_URL or not key:
        raise ApiError("SERVER_ERROR", "Supabase 환경 변수가 없습니다")
    headers = {"apikey": key}
    if token:
        headers["Authorization"] = f"Bearer {token}"
    elif key.startswith("eyJ"):  # 구형 service_role JWT
        headers["Authorization"] = f"Bearer {key}"
    try:
        response = await client.request(method, config.SUPABASE_URL + path, headers=headers, **kwargs)
    except httpx.HTTPError as error:
        raise ApiError("SERVER_ERROR", "DB 서버에 연결할 수 없습니다") from error
    if response.status_code >= 500:
        raise ApiError("SERVER_ERROR", "DB 서버 오류")
    return response


def _data(response: httpx.Response):
    if response.is_error:
        raise ApiError("SERVER_ERROR", "DB 요청 실패: " + response.text[:200])
    return response.json() if response.content else None


async def select(table: str, **params):
    return _data(await request("GET", f"/rest/v1/{table}", params={"select": "*", **params}))


async def rpc(name: str, args: dict):
    data = _data(await request("POST", f"/rest/v1/rpc/{name}", json=args))
    if isinstance(data, dict) and "error" in data:
        raise ApiError(data["error"])
    return data
