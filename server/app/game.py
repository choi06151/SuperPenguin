import asyncio
from datetime import datetime, timezone

from fastapi import APIRouter, Depends, Query
from pydantic import BaseModel, Field

from . import supabase
from .auth import current_user, optional_user
from .errors import ApiError

router = APIRouter()
MAX = 1e300  # 성장에는 끝이 없다. double이 넘치지 않게만 막는다
TABLES = ("upgrades", "drop_items", "helpers", "talisman_levels", "universities")


class Save(BaseModel):
    version: int = Field(ge=0)
    money: float = Field(ge=0, le=MAX, allow_inf_nan=False)
    intel: float = Field(ge=0, le=MAX, allow_inf_nan=False)
    height: float = Field(default=0, ge=0, le=MAX, allow_inf_nan=False)
    upgrades: dict[str, int] = Field(default_factory=dict)
    helpers: dict[str, int] = Field(default_factory=dict)


class Enhance(BaseModel):
    version: int = Field(ge=0)


@router.get("/gamedata")
async def gamedata():
    *tables, rows = await asyncio.gather(*(supabase.select(t) for t in TABLES), supabase.select("game_config"))
    config = {row["key"]: row["value"] for row in rows}
    return {
        **dict(zip(TABLES, tables)),
        "exam_at": config["exam_at"],
        "server_now": datetime.now(timezone.utc).isoformat(),
    }


@router.get("/player")
async def player(user_id: str = Depends(current_user)):
    rows = await supabase.select("player_state", user_id=f"eq.{user_id}")
    if not rows:
        raise ApiError("NO_PLAYER")
    return rows[0]


@router.put("/player")
async def save(body: Save, user_id: str = Depends(current_user)):
    return await supabase.rpc("save_progress", {
        "p_user": user_id, "p_version": body.version, "p_money": body.money,
        "p_intel": body.intel, "p_height": body.height, "p_upgrades": body.upgrades, "p_helpers": body.helpers})


@router.post("/player/talisman")
async def enhance(body: Enhance, user_id: str = Depends(current_user)):
    return await supabase.rpc("enhance_talisman", {"p_user": user_id, "p_version": body.version})


@router.get("/ranking")
async def ranking(user_id: str | None = Depends(optional_user)):
    """순위표는 로그인하지 않아도 볼 수 있다. 그때는 me가 null이다."""
    return await supabase.rpc("get_ranking", {"p_user": user_id})


@router.get("/visit")
async def visit(nickname: str = Query(min_length=2, max_length=12)):
    """다른 펭귄의 슬라이드·점프대·차림. 순위표처럼 로그인하지 않아도 볼 수 있다."""
    return await supabase.rpc("get_visit", {"p_nickname": nickname})
