# Safe and Idempotent

Two properties decide how a method behaves when a request is repeated. A client repeats a request whenever it isn't sure the first one arrived, so these properties matter.

* A **safe** method changes nothing on the server. `GET` is safe. A client can send it a thousand times and the server is unchanged.
* An **idempotent** method leaves the same result whether it runs once or many times. `DELETE` is idempotent, as the previous step showed, because the quote is gone after the first call.

The calculator's methods line up as follows:

| Method | Safe | Idempotent |
|---|---|---|
| `GET` | Yes | Yes |
| `POST` | No | No |
| `DELETE` | No | Yes |

`POST` is neither. Repeating `POST /loan-quotes` adds another quote each time. That's the reason a retry after a timeout can leave you with duplicates, and Chapter 12 covers how to prevent it.

Chapter 11 uses the safe property to decide what a cache may store, and Chapter 12 uses the idempotent property to decide what a client may retry.
