# The Five Classes

A status code is three digits. The first digit names the class, and the class tells the caller what kind of answer it got:

| Class | Meaning | Examples |
|---|---|---|
| `1xx` | Information. The request is still in progress | `100 Continue` |
| `2xx` | Success. The request worked | `200 OK`, `201 Created`, `204 No Content` |
| `3xx` | Redirection. The caller must look somewhere else | `301 Moved Permanently`, `304 Not Modified` |
| `4xx` | Client error. The request was wrong, and sending it again unchanged won't help | `400 Bad Request`, `404 Not Found`, `409 Conflict` |
| `5xx` | Server error. The request may have been fine, and the server failed | `500 Internal Server Error` |

Two classes need the most care. The `4xx` class says the caller must change the request, and the `5xx` class says the server failed. A caller that gets a `4xx` should stop and fix the request. A caller that gets a `5xx` may send the request again, because the request could have been fine.

The quote API never sends a `1xx` or a `3xx` code. A caller should still know they exist, because a proxy or a framework can send them, and a caller that assumes every answer is `2xx` or `4xx` will be surprised.

> **Aside: the class is the contract.** A caller that understands only the five classes can still handle most of an API correctly. The exact codes in the rest of this chapter add detail for callers that need it.
