# Complete Files for FastAPI Console Harness

~~~paths
@all
Copy the files below into your project. Each file is complete, so it replaces the copy you have from an earlier lesson.

### `harness.py`

```python
"""The console harness for the FastAPI host. It sends the requests, checks each answer, and prints a PASS or a FAIL for each check.

Start the host first, from the FastAPI host project: python -m ch15_reference_server.app
Then run this file from a second terminal: python harness.py
"""
import json
import os
import urllib.error
import urllib.request

BASE = os.environ.get("BASE_URL", "http://127.0.0.1:5000")
SEED = "7c9e6679-7425-40de-944b-e07fc1f90ae7"
MISSING = "00000000-0000-4000-8000-0000000000ff"


def send(method, path, body=None, content_type="application/json"):
    """Sends one request. A dictionary is sent as JSON, and a string is sent as it is."""
    headers = {}
    data = None
    if body is not None:
        headers["Content-Type"] = content_type
        data = body.encode("utf-8") if isinstance(body, str) else json.dumps(body).encode("utf-8")
    request = urllib.request.Request(f"{BASE}{path}", data=data, headers=headers, method=method)
    try:
        with urllib.request.urlopen(request, timeout=5) as response:
            return response.status, response.read().decode("utf-8"), response.headers.get("Location")
    except urllib.error.HTTPError as error:
        return error.code, error.read().decode("utf-8"), error.headers.get("Location")


# Each check returns None when it passes, and a message saying what was wrong when it fails.
def expect_status(actual, wanted):
    return None if actual == wanted else f"expected {wanted}, got {actual}"


def check_ping():
    status, text, _ = send("GET", "/ping")
    return expect_status(status, 200) or (None if "Loan Calculator is online" in text else "the text does not say the server is online")


def check_test_echoes():
    status, text, _ = send("POST", "/test", {"RequestId": "harness-test"})
    return expect_status(status, 200) or (None if json.loads(text)["RequestId"] == "harness-test" else "RequestId was not echoed")


def check_test_by_url():
    status, text, _ = send("GET", "/test/harness-test")
    return expect_status(status, 200) or (None if json.loads(text)["RequestId"] == "harness-test" else "RequestId was not echoed")


def check_test_rejects_text():
    status, _, _ = send("POST", "/test", "RequestId=x", "text/plain")
    return expect_status(status, 415)


def check_test_rejects_bad_json():
    status, _, _ = send("POST", "/test", '{"RequestId": ')
    return expect_status(status, 400)


def check_read_one_seed():
    status, text, _ = send("GET", f"/loan-quotes/{SEED}")
    if status != 200:
        return expect_status(status, 200)
    return None if abs(json.loads(text)["TotalPaid"] - 10327.92) < 0.005 else "TotalPaid was not 10327.92"


def check_read_one_missing():
    status, _, _ = send("GET", f"/loan-quotes/{MISSING}")
    return expect_status(status, 404)


def check_create_good_body():
    status, _, location = send("POST", "/loan-quotes", {"RequestId": "harness-create", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12})
    if status != 201:
        return expect_status(status, 201)
    return None if location and location.startswith("/loan-quotes/") else "the Location header was missing"


def check_create_rejects_text():
    status, _, _ = send("POST", "/loan-quotes", "RequestId=x", "text/plain")
    return expect_status(status, 415)


def check_create_rejects_text_amount():
    status, text, _ = send("POST", "/loan-quotes", {"RequestId": "harness-create", "Amount": "ten thousand", "AnnualRate": 0.06, "TermMonths": 12})
    if status != 400:
        return expect_status(status, 400)
    return None if "Amount must be a number." in text else "the message for Amount was missing"


def check_create_rejects_rule():
    status, _, _ = send("POST", "/loan-quotes", {"RequestId": "harness-create", "Amount": -1, "AnnualRate": 0.06, "TermMonths": 12})
    return expect_status(status, 400)


def check_description():
    status, text, _ = send("GET", "/openapi.json")
    if status != 200:
        return expect_status(status, 200)
    return None if json.loads(text)["info"]["title"] == "Loan Calculator" else "the title was not Loan Calculator"


CHECKS = [
    ("ping answers with the online text", check_ping),
    ("test echoes the RequestId", check_test_echoes),
    ("test by URL echoes the RequestId", check_test_by_url),
    ("test answers 415 for text", check_test_rejects_text),
    ("test answers 400 for bad JSON", check_test_rejects_bad_json),
    ("read one answers the seed quote with its total", check_read_one_seed),
    ("read one answers 404 for a missing Id", check_read_one_missing),
    ("create answers 201 with a Location header", check_create_good_body),
    ("create answers 415 for text", check_create_rejects_text),
    ("create answers 400 for an amount that is text", check_create_rejects_text_amount),
    ("create answers 400 for a loan rule", check_create_rejects_rule),
    ("the description is served at /openapi.json", check_description),
]


def main() -> int:
    failed = 0
    for name, check in CHECKS:
        try:
            problem = check()
        except OSError as error:
            problem = f"could not reach the host ({error})"
        if problem is None:
            print(f"PASS  {name}")
        else:
            failed += 1
            print(f"FAIL  {name}: {problem}")
    print(f"{len(CHECKS) - failed} passed, {failed} failed.")
    return 0 if failed == 0 else 1


if __name__ == "__main__":
    raise SystemExit(main())
```

~~~
