# What a Request and a Response Are

Before you can read an error from the API, or write a client that calls it, you need to know what the traffic actually looks like. The good news is that it's plain text, and you can read it with your own eyes.

An HTTP exchange is two pieces of text. The client sends a request, and the server sends back a response. Both pieces have the same three parts, in the same order:

* A start line.
* Headers, one per line, each written as a name, a colon, and a value.
* A blank line, followed by an optional body.

Here is a request that sends the request object from The Message Shapes lesson to the Test endpoint. Read it from top to bottom:

```
POST /test HTTP/1.1
Host: localhost:5000
Content-Type: application/json

{"RequestId":"123ABC"}
```

The start line says what the client wants: the method (`POST`), the path (`/test`), and the HTTP version (`HTTP/1.1`). The headers describe the request. `Host` says which server the request is for, and `Content-Type` says what kind of body follows. The blank line separates the headers from the body, and the body is the request object. Test reads only one field, so this body holds just a `RequestId`.

The server's answer follows the same pattern:

```
HTTP/1.1 200 OK
Content-Type: application/json

{"RequestId":"123ABC","Success":true,"Errors":[]}
```

This time the start line holds the status, `200 OK`, which is the answer in a short phrase. The headers describe the response, and the body is the response object from the same lesson. A client reads the start line first, to learn whether the request worked, and then reads the body.

The three parts always come in this order, and the blank line is always there, even when the body is empty. A request with no body still ends with a blank line. A response with no body, such as the `204 No Content` that a successful delete returns, ends the same way.

Keep this shape in mind. Every exchange in this tutorial is one of these two pieces of text, whatever platform produced it.
