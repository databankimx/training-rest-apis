# Request Bodies

A request body carries the data the caller sends. The server needs to know how to read it, and the `Content-Type` header says so. This API takes JSON, so every request with a body sends this header:

```text
POST /loan-quotes
Content-Type: application/json
{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":12}
```

If the header is missing, or it names another format, the server can't be sure how to read the body. It answers `415 Unsupported Media Type`, and it doesn't try to guess:

```text
POST /loan-quotes
Content-Type: text/plain
{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":12}
```

```text
415 Unsupported Media Type
```

```json
{
  "Success": false,
  "Errors": [
    "The Content-Type must be application/json."
  ]
}
```

The answer has no `RequestId`, because the server didn't read the body, so it can't find the one the caller sent.

## What the caller asks for: Accept

The `Accept` header goes the other way. It tells the server which format the caller wants back. A caller that wants JSON sends this:

```text
GET /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7
Accept: application/json
```

The server answers in JSON, and the format is chosen by the header, not by the address. That's why the lesson URLs to Avoid called `GET /loan-quotes.json` the wrong design. A format belongs in `Accept`.

> **Aside: other formats.** A server that can answer in more than one format reads `Accept` to pick one. This tutorial supports JSON only. A caller that asks for something else, such as `text/html`, gets `406 Not Acceptable`, which is the answer the server gives when it can't match the request.

> **Common mistake.** Sending a body with `GET`. The body is allowed by the protocol, but some servers ignore it, and some caches never store the answer. Put the terms in the URL or use `POST`, as the lesson Choosing a Method explained.

---
