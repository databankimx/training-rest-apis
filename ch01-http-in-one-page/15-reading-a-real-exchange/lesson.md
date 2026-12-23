~~~paths
@all
# Reading a Real Exchange

You've seen the parts of a request and a response on paper. This lesson finds them in a real exchange, so you can check the server yourself.

A response has three parts, and you can point to each one. Here is a ping response, written out as text:

```
HTTP/1.1 200 OK
Content-Type: text/plain; charset=utf-8

2026-12-23T17:02:44Z - Loan Calculator is online
```

The start line holds the status, `200 OK`. The next line is a header, and it tells you how to read the body. The blank line ends the headers, and the body comes after it. The timestamp changes on every call, so your text will differ from this example in that one place.

A bad request has the same three parts. Only the start line and the body change. This is what the server sends back when `RequestId` is missing:

```
HTTP/1.1 400 Bad Request
Content-Type: application/json

{"RequestId":null,"Success":false,"Errors":["RequestId is required."]}
```

Depending on the platform, the server may add `; charset=utf-8` after `application/json`. That doesn't change what the header means.

The easiest way to see all three parts is `curl.exe` with the `-i` flag, which prints the start line and the headers before the body. The Run it section sends each of these requests from a second PowerShell 7 window, while the server runs in the lesson runner.

@csharp
## Run it

Click **Start server** in the lesson runner, or run `dotnet run` in the `ReferenceServer` folder in PowerShell 7. Wait for the listening line.

@python
## Run it

Click **Start server** in the lesson runner, or run `python -m ch01_reference_server.app` in your project folder in PowerShell 7. Wait for the listening line.

@javascript
## Run it

Click **Start server** in the lesson runner, or run `node server.js` in your project folder in PowerShell 7. Wait for the listening line.

@all
From a second PowerShell 7 window, start with a `GET` to the ping endpoint:

```pwsh
curl.exe -i http://localhost:5000/ping
```

The start line should say `HTTP/1.1 200 OK`, the headers should include `Content-Type: text/plain; charset=utf-8`, and the body should be the timestamp and `Loan Calculator is online`.

Next, send a good `POST` to the Test endpoint:

```pwsh
curl.exe -i -X POST http://localhost:5000/test -H "Content-Type: application/json" -d '{"RequestId":"123ABC"}'
```

The start line should say `HTTP/1.1 200 OK`, and the body should repeat `123ABC` as `RequestId`, with `Success` set to `true` and an empty `Errors` list.

Then send a request without a `RequestId`:

```pwsh
curl.exe -i -X POST http://localhost:5000/test -H "Content-Type: application/json" -d '{"Amount":10000}'
```

The start line should say `HTTP/1.1 400 Bad Request`, and the body should list `RequestId is required.` in its `Errors` array.

Last, send the same body with the wrong `Content-Type`:

```pwsh
curl.exe -i -X POST http://localhost:5000/test -H "Content-Type: text/plain" -d '{"RequestId":"123ABC"}'
```

The start line should say `HTTP/1.1 415 Unsupported Media Type`. The server checks the header before it looks at the body, so the answer depends only on the header.

Stop the server with Ctrl+C before you move on.
~~~
