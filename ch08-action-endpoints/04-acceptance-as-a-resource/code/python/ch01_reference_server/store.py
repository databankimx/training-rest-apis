"""The in-memory store for loan quotes. It lives as long as the server process does."""
import uuid

# The quote that is here when the server starts. The lessons use its Id, so each request has a quote to work on.
SEED_ID = "7c9e6679-7425-40de-944b-e07fc1f90ae7"
_quotes: dict[str, dict] = {
    SEED_ID: {"Id": SEED_ID, "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12, "MonthlyPayment": 860.66, "Status": "Open"},
}
_acceptances: dict[str, str] = {}


def all_quotes() -> list[dict]:
    return list(_quotes.values())


def find(quote_id: str) -> dict | None:
    return _quotes.get(quote_id)


def add(amount, annual_rate, term_months, payment: float) -> dict:
    quote_id = str(uuid.uuid4())
    quote = {
        "Id": quote_id,
        "Amount": amount,
        "AnnualRate": annual_rate,
        "TermMonths": term_months,
        "MonthlyPayment": payment,
        "Status": "Open",
    }
    _quotes[quote_id] = quote
    return quote


def replace(quote_id: str, amount, annual_rate, term_months, payment: float) -> dict | None:
    existing = _quotes.get(quote_id)
    if existing is None:
        return None
    updated = {**existing, "Amount": amount, "AnnualRate": annual_rate, "TermMonths": term_months, "MonthlyPayment": payment}
    _quotes[quote_id] = updated
    return updated


def remove(quote_id: str) -> bool:
    _acceptances.pop(quote_id, None)
    return _quotes.pop(quote_id, None) is not None


def accept(quote_id: str, accepted_at: str) -> None:
    _quotes[quote_id] = {**_quotes[quote_id], "Status": "Accepted"}
    _acceptances[quote_id] = accepted_at


def accepted_at(quote_id: str) -> str | None:
    return _acceptances.get(quote_id)
