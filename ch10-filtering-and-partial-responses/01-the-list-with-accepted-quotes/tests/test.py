# Automatic check for this step. The server must already be running on port 5000.
import json
import urllib.error
import urllib.request

BASE = "http://localhost:5000"
SEED = "7c9e6679-7425-40de-944b-e07fc1f90ae7"


def ID(n):
    return f"00000000-0000-4000-8000-{n:012d}"


def get(path):
    try:
        with urllib.request.urlopen(f"{BASE}{path}", timeout=5) as response:
            return response.status, json.loads(response.read().decode("utf-8")), response.headers
    except urllib.error.HTTPError as error:
        return error.code, json.loads(error.read().decode("utf-8")), error.headers


def post(path, body):
    data = json.dumps(body).encode("utf-8")
    request = urllib.request.Request(f"{BASE}{path}", data=data, headers={"Content-Type": "application/json"}, method="POST")
    try:
        with urllib.request.urlopen(request, timeout=5) as response:
            return response.status
    except urllib.error.HTTPError as error:
        return error.code


def ids(answer):
    return [quote["Id"] for quote in answer["Quotes"]]


def test_the_list_holds_all_the_quotes_and_four_are_accepted():
    status, answer, _ = get("/loan-quotes?pageSize=100")
    assert status == 200
    assert len(answer["Quotes"]) == 25
    accepted = [quote["Id"] for quote in answer["Quotes"] if quote["Status"] == "Accepted"]
    assert accepted == [ID(5), ID(10), ID(15), ID(20)]


def test_a_seeded_accepted_quote_answers_409_on_a_second_accept():
    assert post(f"/loan-quotes/{ID(5)}/acceptance", {"RequestId": "x"}) == 409
