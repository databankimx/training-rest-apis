# Reading a Real Exchange

You've read the parts, and you've built a server that answers two of them. Now send real requests and see the parts come back. Keep the server you built in the steps before this one running, and send the requests from a second terminal. The examples use `localhost:5000`, the address the server listens on.

## Ping, as raw text

A `GET /ping` request has a start line and a Host header, and nothing else. Here it is as the client sends it:

```
GET /ping HTTP/1.1
Host: localhost:5000
```

The response comes back with a `200 OK` status and a plain-text body:

```
HTTP/1.1 200 OK
Content-Type: text/plain; charset=utf-8

2026-12-09T14:32:05Z - Loan Calculator is online
```

## Sending the request with Invoke-RestMethod

We recommend `Invoke-RestMethod` for this tutorial, because it's built into PowerShell and turns the JSON response into an object for you:

```pwsh
Invoke-RestMethod -Uri http://localhost:5000/ping
```

Now send a Test request. Build the body as a hashtable, convert it to JSON, and post it:

```pwsh
$body = @{ RequestId = "123ABC" } | ConvertTo-Json
Invoke-RestMethod -Uri http://localhost:5000/test -Method Post -Body $body -ContentType "application/json"
```

`Invoke-RestMethod` shows you the body, but it hides the start line and the headers, and it stops with an error on a `4xx` or `5xx` response. When you want to see the status code or a header, use `curl.exe`.

## Seeing the whole exchange with curl.exe

`curl.exe` is an alternative. It ships with Windows 10 and 11, and it shows the whole response when you add `-i`. Use `curl.exe` and not `curl` in PowerShell, because PowerShell has its own `curl` alias that behaves differently:

```pwsh
curl.exe -i -X POST http://localhost:5000/test -H "Content-Type: application/json" -d '{"RequestId":"123ABC"}'
```

The `-i` flag prints the start line and the headers before the body, which is the view this chapter has been building toward.

## Checking a bad request

Send a Test request without a `RequestId`, and see the `400` come back with its `Errors` array:

```pwsh
curl.exe -i -X POST http://localhost:5000/test -H "Content-Type: application/json" -d '{"Amount":10000}'
```

The start line should say `400 Bad Request`, and the body should list the problem: `RequestId is required.`

Then send the same request with the wrong `Content-Type`, and see the `415` come back:

```pwsh
curl.exe -i -X POST http://localhost:5000/test -H "Content-Type: text/plain" -d '{"RequestId":"123ABC"}'
```

The server doesn't read the body at all when the type is wrong, so the answer depends only on the header.
