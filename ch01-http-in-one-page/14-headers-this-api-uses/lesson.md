# What a Header Tells the Other Side

Headers sit between the start line and the blank line. Each one is a name and a value, and each one tells the other side something about the message. Most of them are background noise, and HTTP clients add several without asking you. This API relies on one of them: `Content-Type`.

`Content-Type` tells the other side how to read the body. The body is only text, and the text of a JSON body looks much like plain text, so the header is how the server knows what it's holding. When a request has a body, this API expects it to say `Content-Type: application/json`:

```
POST /test HTTP/1.1
Content-Type: application/json
```

When the header is missing, or says something else, the server can't trust the body, so it refuses the request with `415 Unsupported Media Type`. The check that does this is in The Content-Type Check lesson. Its error answer has the same shape as every other error answer in the API:

```
HTTP/1.1 415 Unsupported Media Type
Content-Type: application/json

{"RequestId":null,"Success":false,"Errors":["The Content-Type must be application/json."]}
```

The response carries the header too, so the client knows the error body is JSON. Depending on the platform, the server may add a parameter such as `charset=utf-8` after the media type. That doesn't change the meaning.

Later, when the API creates a loan quote, another header appears in the answer. This lesson only needs the one idea: a header tells the other side how to read what comes after it.
