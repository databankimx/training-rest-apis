# Automatic check for the Ping stage. The server must already be running on port 5000.
import urllib.request

BASE = "http://localhost:5000"


def test_ping_answers_200_with_the_online_line():
    with urllib.request.urlopen(f"{BASE}/ping", timeout=5) as response:
        assert response.status == 200
        body = response.read().decode("utf-8")
    assert "Loan Calculator is online" in body
