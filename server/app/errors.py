STATUS = {
    "UNAUTHORIZED": 401,
    "INVALID_CREDENTIALS": 401,
    "NO_PLAYER": 404,
    "EMAIL_TAKEN": 409,
    "NICKNAME_TAKEN": 409,
    "VERSION_CONFLICT": 409,
    "INVALID_PROGRESS": 400,
    "NOT_ENOUGH_MONEY": 400,
    "MAX_LEVEL": 400,
    "BAD_REQUEST": 422,
    "SERVER_ERROR": 502,
}


class ApiError(Exception):
    def __init__(self, code: str, message: str = ""):
        super().__init__(code)
        self.code = code
        self.message = message or code
        self.status = STATUS.get(code, 400)
