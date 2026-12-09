"""The HTTP methods and their safe and idempotent rules (Chapter 4)."""

SAFE_AND_IDEMPOTENT = {
    "GET": (True, True),
    "POST": (False, False),
    "PUT": (False, True),
    "PATCH": (False, False),
    "DELETE": (False, True),
}


def describe_method(method: str) -> str:
    safe, idempotent = SAFE_AND_IDEMPOTENT[method]
    properties = [name for name, holds in (("safe", safe), ("idempotent", idempotent)) if holds]
    return f"{method}: {', '.join(properties) if properties else 'neither safe nor idempotent'}"
