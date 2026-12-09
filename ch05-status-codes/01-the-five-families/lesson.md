# The Five Families

The first digit of a status code tells you the family, and the family tells you who to blame, or whether to blame anyone.

* `1xx` is informational. The server is still working on the request. You'll rarely see these in an API.
* `2xx` means the request worked.
* `3xx` means the answer is somewhere else, or hasn't changed since the client last asked.
* `4xx` means the request was wrong. The client can fix it and try again.
* `5xx` means the server failed. The request may have been fine, and retrying it later might succeed.

The family is the first thing to check. A `4xx` tells you to look at what you sent. A `5xx` tells you to look at the server. A `2xx` means you can stop looking.
