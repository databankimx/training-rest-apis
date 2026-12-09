# Reading a Real Exchange

You've read the parts. Now send a real request and see them come back. Start the calculator in the way your platform's chapter describes. The examples here use `localhost:5000`, so replace the port if your platform uses another one.

## Ping, as raw text

A `GET /ping` request has a start line and a Host header, and nothing else. Here it is as the client sends it:

```
GET /ping HTTP/1.1
Host: localhost:5000
```

The response comes back with a `200 OK` status and a plain-text body:

```
HTTP/1.1 200 OK
Content-Type: text/plain

2026-12-09T14:32:05Z - Loan Calculator is online
```

## Sending the request with Invoke-RestMethod

We recommend `Invoke-RestMethod` for this tutorial, because it's built into PowerShell and turns the JSON response into an object for you:

```pwsh
Invoke-RestMethod -Uri http://localhost:5000/ping
```

Now send the calculate-payment request. Build the body as a hashtable, convert it to JSON, and post it:

```pwsh
$body = @{ RequestId = "123ABC"; Amount = 10000; AnnualRate = 0.06; TermMonths = 12 } | ConvertTo-Json
Invoke-RestMethod -Uri http://localhost:5000/calculate-payment -Method Post -Body $body -ContentType "application/json"
```

`Invoke-RestMethod` shows you the body, but it hides the start line and the headers, and it stops with an error on a `4xx` or `5xx` response. When you want to see the status code or a header, use one of the two tools below.

## Seeing the whole exchange with curl.exe

`curl.exe` is an alternative. It ships with Windows 10 and 11, and it shows the whole response when you add `-i`. Use `curl.exe` and not `curl` in PowerShell, because PowerShell has its own `curl` alias that behaves differently:

```pwsh
curl.exe -i -X POST http://localhost:5000/calculate-payment -H "Content-Type: application/json" -d '{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":12}'
```

The `-i` flag prints the start line and the headers before the body, which is the view this chapter has been building toward.

## Checking a bad request

Send a request with a zero amount and see the `400` come back with its `Errors` array. Change `Amount` to `0` in the body above, and run the `curl.exe` command again. The start line should now say `400 Bad Request`, and the body should list the problem.
