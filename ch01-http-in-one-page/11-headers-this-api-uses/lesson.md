# Headers This API Uses

Headers are the lines between the start line and the blank line. Most of them are background noise, and HTTP clients add several on their own. The calculator relies on two of them.

## Content-Type

`Content-Type` tells the other side how to read the body. Every request with a body sends `Content-Type: application/json`, and every response with a body sends it back. Without this header, the server doesn't know the body is JSON, and it answers with `415 Unsupported Media Type`:

```
HTTP/1.1 415 Unsupported Media Type
Content-Type: application/json

{"Success":false,"Errors":["The Content-Type must be application/json."]}
```

Step 06 added that check, and the status codes step explains the `415` response.

## Location

The second header arrives in Chapter 2. When `POST /loan-quotes` succeeds, the server answers `201 Created` and includes a `Location` header. It names the new quote, so the client knows where to read it back:

```
HTTP/1.1 201 Created
Location: /loan-quotes/3f2a9c1e-8b7d-4e6a-9f10-2c5d8e7b1a44
Content-Type: application/json
```

The client doesn't have to guess the new quote's address. The server tells it.
