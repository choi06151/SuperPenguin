import asyncio
from datetime import datetime, timezone

from fastapi import APIRouter, Depends
from pydantic import BaseModel, Field

from . import supabase
from .auth import current_user
from .errors import ApiError

router = APIRouter()
MAX = 2**62
TABLES = ("upgrades", "drop_items", "helpers", "talisman_levels", "universities")


class Save(BaseModel):
    version: int = Field(ge=0)
    money: int = Field(ge=0, le=MAX)
    intel: int = Field(ge=0, le=MAX)
    height: int = Field(default=0, ge=0, le=MAX)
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
async def ranking(user_id: str = Depends(current_user)):
    return await supabase.rpc("get_ranking", {"p_user": user_id})
