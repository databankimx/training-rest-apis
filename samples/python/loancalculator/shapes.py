"""The request and response shapes from Chapter 0, step 3.

Attributes use snake_case, as PEP 8 asks. The JSON on the wire uses PascalCase, so to_wire() maps the names.
A field that is None is left out of the JSON, which is how a GET response has no RequestId.
"""
import json
from dataclasses import dataclass, field
from decimal import Decimal


@dataclass(kw_only=True)
class RequestBase:
    request_id: str


@dataclass(kw_only=True)
class LoanRequest(RequestBase):
    amount: Decimal
    annual_rate: Decimal
    term_months: int


@dataclass(kw_only=True)
class ResponseBase:
    request_id: str | None = None
    success: bool = True
    errors: list[str] = field(default_factory=list)


@dataclass(kw_only=True)
class PaymentResponse(ResponseBase):
    monthly_payment: Decimal | None = None


def _pascal(name: str) -> str:
    return "".join(part.capitalize() for part in name.split("_"))


def _json_value(value):
    if isinstance(value, Decimal):
        number = float(value)
        return int(number) if number.is_integer() else number
    return value


def to_wire(obj) -> dict:
    wire = {}
    for name, value in vars(obj).items():
        if value is not None:
            wire[_pascal(name)] = _json_value(value)
    return wire


def to_json(obj) -> str:
    return json.dumps(to_wire(obj))
