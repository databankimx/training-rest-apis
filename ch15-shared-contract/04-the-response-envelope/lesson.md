# The Response Envelope

Every JSON answer in the contract carries the same three fields, the response base:

* `RequestId` is copied from the request, so a caller can match an answer to the request that produced it.
* `Success` is `true` when the request worked and `false` when it didn't.
* `Errors` is an array of strings, one for each problem.

`Errors` is always an array. It is empty when `Success` is `true`, and it is never `null`. A caller can loop over it without a check first.

`RequestId` comes back whenever the request carried one. A `GET` request sends it in the query string, such as `?RequestId=123ABC`, and the `GET` answer repeats it in its body. A `DELETE` answer has no body, so it sends the `RequestId` back in a response header. `GET /ping` is the exception: it answers plain text, with no envelope at all.

When a request has several problems, every problem goes into `Errors`, not just the first one. The caller can then fix the whole request in one pass.
