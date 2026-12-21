from fastapi import FastAPI, Request
from fastapi.exceptions import RequestValidationError
from fastapi.middleware.cors import CORSMiddleware
from fastapi.responses import JSONResponse

from . import auth, config, game
from .errors import ApiError

app = FastAPI(title="SkyCastle API")
app.add_middleware(CORSMiddleware, allow_origins=config.ALLOWED_ORIGINS, allow_methods=["*"], allow_headers=["*"])
app.include_router(auth.router)
app.include_router(game.router)


@app.exception_handler(ApiError)
async def api_error(_: Request, error: ApiError):
    return JSONResponse({"code": error.code, "message": error.message}, status_code=error.status)


@app.exception_handler(RequestValidationError)
async def validation_error(_: Request, __: RequestValidationError):
    return JSONResponse({"code": "BAD_REQUEST", "message": "입력값을 확인해 주세요"}, status_code=422)


@app.get("/health")
async def health():
    return {"ok": True}
