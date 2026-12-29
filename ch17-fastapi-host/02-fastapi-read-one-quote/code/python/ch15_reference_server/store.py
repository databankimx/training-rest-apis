"""The in-memory store for loan quotes. It lives as long as the server process does."""
import uuid

# The quote that is here when the server starts. The lessons use its Id, so each request has a quote to work on.
SEED_ID = "7c9e6679-7425-40de-944b-e07fc1f90ae7"
# Twenty-four more quotes, generated from fixed terms, so a list has enough quotes to page through.
_quotes: dict[str, dict] = {
    "7c9e6679-7425-40de-944b-e07fc1f90ae7": {"Id": "7c9e6679-7425-40de-944b-e07fc1f90ae7", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12, "MonthlyPayment": 860.66, "Status": "Open"},
    "00000000-0000-4000-8000-000000000001": {"Id": "00000000-0000-4000-8000-000000000001", "Amount": 5000, "AnnualRate": 0.03, "TermMonths": 12, "MonthlyPayment": 423.47, "Status": "Open"},
    "00000000-0000-4000-8000-000000000002": {"Id": "00000000-0000-4000-8000-000000000002", "Amount": 7500, "AnnualRate": 0.035, "TermMonths": 24, "MonthlyPayment": 324.02, "Status": "Open"},
    "00000000-0000-4000-8000-000000000003": {"Id": "00000000-0000-4000-8000-000000000003", "Amount": 10000, "AnnualRate": 0.04, "TermMonths": 36, "MonthlyPayment": 295.24, "Status": "Open"},
    "00000000-0000-4000-8000-000000000004": {"Id": "00000000-0000-4000-8000-000000000004", "Amount": 12500, "AnnualRate": 0.045, "TermMonths": 48, "MonthlyPayment": 285.04, "Status": "Open"},
    "00000000-0000-4000-8000-000000000005": {"Id": "00000000-0000-4000-8000-000000000005", "Amount": 15000, "AnnualRate": 0.05, "TermMonths": 60, "MonthlyPayment": 283.07, "Status": "Accepted"},
    "00000000-0000-4000-8000-000000000006": {"Id": "00000000-0000-4000-8000-000000000006", "Amount": 17500, "AnnualRate": 0.055, "TermMonths": 12, "MonthlyPayment": 1502.14, "Status": "Open"},
    "00000000-0000-4000-8000-000000000007": {"Id": "00000000-0000-4000-8000-000000000007", "Amount": 20000, "AnnualRate": 0.06, "TermMonths": 24, "MonthlyPayment": 886.41, "Status": "Open"},
    "00000000-0000-4000-8000-000000000008": {"Id": "00000000-0000-4000-8000-000000000008", "Amount": 22500, "AnnualRate": 0.065, "TermMonths": 36, "MonthlyPayment": 689.6, "Status": "Open"},
    "00000000-0000-4000-8000-000000000009": {"Id": "00000000-0000-4000-8000-000000000009", "Amount": 25000, "AnnualRate": 0.03, "TermMonths": 48, "MonthlyPayment": 553.36, "Status": "Open"},
    "00000000-0000-4000-8000-000000000010": {"Id": "00000000-0000-4000-8000-000000000010", "Amount": 27500, "AnnualRate": 0.035, "TermMonths": 60, "MonthlyPayment": 500.27, "Status": "Accepted"},
    "00000000-0000-4000-8000-000000000011": {"Id": "00000000-0000-4000-8000-000000000011", "Amount": 30000, "AnnualRate": 0.04, "TermMonths": 12, "MonthlyPayment": 2554.5, "Status": "Open"},
    "00000000-0000-4000-8000-000000000012": {"Id": "00000000-0000-4000-8000-000000000012", "Amount": 32500, "AnnualRate": 0.045, "TermMonths": 24, "MonthlyPayment": 1418.55, "Status": "Open"},
    "00000000-0000-4000-8000-000000000013": {"Id": "00000000-0000-4000-8000-000000000013", "Amount": 35000, "AnnualRate": 0.05, "TermMonths": 36, "MonthlyPayment": 1048.98, "Status": "Open"},
    "00000000-0000-4000-8000-000000000014": {"Id": "00000000-0000-4000-8000-000000000014", "Amount": 37500, "AnnualRate": 0.055, "TermMonths": 48, "MonthlyPayment": 872.12, "Status": "Open"},
    "00000000-0000-4000-8000-000000000015": {"Id": "00000000-0000-4000-8000-000000000015", "Amount": 40000, "AnnualRate": 0.06, "TermMonths": 60, "MonthlyPayment": 773.31, "Status": "Accepted"},
    "00000000-0000-4000-8000-000000000016": {"Id": "00000000-0000-4000-8000-000000000016", "Amount": 42500, "AnnualRate": 0.065, "TermMonths": 12, "MonthlyPayment": 3667.6, "Status": "Open"},
    "00000000-0000-4000-8000-000000000017": {"Id": "00000000-0000-4000-8000-000000000017", "Amount": 45000, "AnnualRate": 0.03, "TermMonths": 24, "MonthlyPayment": 1934.15, "Status": "Open"},
    "00000000-0000-4000-8000-000000000018": {"Id": "00000000-0000-4000-8000-000000000018", "Amount": 47500, "AnnualRate": 0.035, "TermMonths": 36, "MonthlyPayment": 1391.85, "Status": "Open"},
    "00000000-0000-4000-8000-000000000019": {"Id": "00000000-0000-4000-8000-000000000019", "Amount": 50000, "AnnualRate": 0.04, "TermMonths": 48, "MonthlyPayment": 1128.95, "Status": "Open"},
    "00000000-0000-4000-8000-000000000020": {"Id": "00000000-0000-4000-8000-000000000020", "Amount": 52500, "AnnualRate": 0.045, "TermMonths": 60, "MonthlyPayment": 978.76, "Status": "Accepted"},
    "00000000-0000-4000-8000-000000000021": {"Id": "00000000-0000-4000-8000-000000000021", "Amount": 55000, "AnnualRate": 0.05, "TermMonths": 12, "MonthlyPayment": 4708.41, "Status": "Open"},
    "00000000-0000-4000-8000-000000000022": {"Id": "00000000-0000-4000-8000-000000000022", "Amount": 57500, "AnnualRate": 0.055, "TermMonths": 24, "MonthlyPayment": 2535.5, "Status": "Open"},
    "00000000-0000-4000-8000-000000000023": {"Id": "00000000-0000-4000-8000-000000000023", "Amount": 60000, "AnnualRate": 0.06, "TermMonths": 36, "MonthlyPayment": 1825.32, "Status": "Open"},
    "00000000-0000-4000-8000-000000000024": {"Id": "00000000-0000-4000-8000-000000000024", "Amount": 62500, "AnnualRate": 0.065, "TermMonths": 48, "MonthlyPayment": 1482.18, "Status": "Open"},
}
_acceptances: dict[str, str] = {
    "00000000-0000-4000-8000-000000000005": "2026-11-30T15:00:00Z",
    "00000000-0000-4000-8000-000000000010": "2026-11-30T15:00:00Z",
    "00000000-0000-4000-8000-000000000015": "2026-11-30T15:00:00Z",
    "00000000-0000-4000-8000-000000000020": "2026-11-30T15:00:00Z",
}


def all_quotes() -> list[dict]:
    # Sorted by Id, so every request sees the same order. A page is only meaningful if the order is fixed.
    return sorted(_quotes.values(), key=lambda quote: quote["Id"])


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
