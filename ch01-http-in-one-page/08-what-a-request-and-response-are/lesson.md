# What a Request and a Response Are

An HTTP exchange is two pieces of text. The client sends a request, and the server sends a response. Each piece has the same three parts, in the same order:

* A start line.
* Headers, one per line, each written as a name and a value.
* A blank line, followed by an optional body.

Here is a request that sends a request object to the Test endpoint:

```
POST /test HTTP/1.1
Host: localhost:5000
Content-Type: application/json

{"RequestId":"123ABC"}
```

The start line says what the client wants: the method (`POST`), the path (`/test`), and the HTTP version. The headers describe the request. The body is the request object from Chapter 0. Test uses only one field, so this body carries only a `RequestId`.

The server's answer has the same shape:

```
HTTP/1.1 200 OK
Content-Type: application/json

{"RequestId":"123ABC","Success":true,"Errors":[]}
```

This time, the start line holds the status: `200 OK`. The body is the response object from Chapter 0. The client reads the status first, and then the body.

Keep this shape in mind. Every exchange in the tutorial is one of these two pieces of text, whatever platform produced it.
