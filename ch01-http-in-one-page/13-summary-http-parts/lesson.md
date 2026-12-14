# Summary: The Parts of an HTTP Exchange

## What the server does so far

* `GET /` answers with a short hint, and `GET /ping` answers with the time and the words "online".
* `POST /test` takes a JSON object with a `RequestId`, checks it, and returns the same `RequestId`.
* `GET /test/{RequestId}` gives the same answer, with the value in the address. Both Test routes call one shared answer.
* The checks run in a fixed order: the `Content-Type` first, then the body must be valid JSON, then the body must be an object, then `RequestId` must be present.
* Every error has the same shape: `Success` is `false`, and `Errors` lists each problem.

```mermaid
flowchart LR
    Client["Client"] -->|"GET /ping"| Ping["Ping: a plain-text status line"]
    Client -->|"POST /test with a JSON body"| TestPost["Test (POST): reads RequestId from the body"]
    Client -->|"GET /test/RequestId"| TestGet["Test (GET): reads RequestId from the address"]
    TestPost --> Answer["Shared answer: checks RequestId and echoes it back"]
    TestGet --> Answer
```

## Structure

* Start line, then headers, then a blank line, then an optional body.
* A request's start line holds the method, the path, and the version.
* A response's start line holds the version, the status code, and the status text.

## Methods used

* `GET` reads. No body. The server uses it for `GET /ping` and `GET /test/{RequestId}`.
* `POST` sends a request object. Has a body.
* `PUT` replaces a quote's terms. Has a body.
* `DELETE` removes. No body.

## Status codes used

* `200 OK`: the request worked.
* `415 Unsupported Media Type`: the `Content-Type` was not `application/json`.
* `201 Created`: a quote was created. Includes `Location`.
* `400 Bad Request`: the request was wrong. See `Errors`.
* `404 Not Found`: the URL names nothing that exists.

## Headers used

* `Content-Type: application/json` on any message with a body.
* `Location` on a `201 Created` response.

## Tools

* `Invoke-RestMethod` for the body.
* `curl.exe -i` for the start line and headers.

## Check yourself

```quiz
Where does a response's status appear?
○ In the body.
→ The body holds the response object. The status comes earlier.
○ In the Content-Type header.
→ Content-Type says how to read the body, not whether the request worked.
○ In the Location header.
→ Location names a new resource after a 201. It is not the status.
◉ In the start line.
→ Right. The start line holds the version, the status code, and the status text.
```

```quiz
Which method reads a quote?
◉ GET.
→ Right. GET reads a resource and has no body.
○ POST.
→ POST creates a quote or sends a request for work.
○ DELETE.
→ DELETE removes a quote.
○ PATCH.
→ PATCH changes part of a resource, and the calculator does not use it.
```

```quiz
Which header tells the server how to read the body?
○ Location.
→ Location names a new resource after a 201.
◉ Content-Type.
→ Right. Content-Type says whether the body is JSON, for example.
○ Host.
→ Host names the server the request is for.
○ Errors.
→ Errors is a field in the response body, not an HTTP header.
```
