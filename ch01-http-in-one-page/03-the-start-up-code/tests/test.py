# Automatic check for the start-up stage. The server must already be running on port 5000.
import urllib.request

BASE = "http://localhost:5000"


def test_root_answers_200_with_the_hint():
    with urllib.request.urlopen(f"{BASE}/", timeout=5) as response:
        assert response.status == 200
        body = response.read().decode("utf-8")
    assert "Loan Calculator reference server" in body
