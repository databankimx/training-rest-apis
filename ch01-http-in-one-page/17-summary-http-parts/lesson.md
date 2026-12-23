# Summary: The Parts of an HTTP Exchange

## What the server does

* `GET /` answers with a short hint, and `GET /ping` answers with the time and the words "online".
* `POST /test` takes a JSON object with a `RequestId`, checks it, and returns the same `RequestId`.
* `GET /test/{RequestId}` gives the same answer, with the value taken from the address. Both Test routes use the same `RequestId` check.
* The checks run in a fixed order: the `Content-Type` first, then the body must be valid JSON, then the body must be a JSON object, then `RequestId` must be present and not blank.
* Every error has the same shape: `RequestId` (`null` when the request didn't give one), `Success` set to `false`, and an `Errors` list.

```mermaid
flowchart LR
    Client["Client"] -->|"GET /ping"| Ping["Ping: a plain-text status line"]
    Client -->|"POST /test with a JSON body"| TestPost["Test (POST): reads RequestId from the body"]
    Client -->|"GET /test/RequestId"| TestGet["Test (GET): reads RequestId from the address"]
    TestPost --> Answer["Shared check: RequestId is present and not blank"]
    TestGet --> Answer
```

## Structure

* A start line, then headers, then a blank line, then an optional body.
* A request's start line holds the method, the path, and the version.
* A response's start line holds the version, the status code, and the status text.

## Methods used

* `GET` reads, and it has no body. The server uses it for `GET /ping` and `GET /test/{RequestId}`.
* `POST` sends something to be handled, and it has a body. The server uses it for `POST /test`.
* `PUT` and `DELETE` act on quotes, which the later lessons add.

## Status codes used

* `200 OK`: the request worked.
* `400 Bad Request`: the request was wrong. The `Errors` list says what to fix.
* `404 Not Found`: the framework's answer when the address matches no route.
* `415 Unsupported Media Type`: the `Content-Type` header isn't `application/json`.

The later lessons add `201 Created`, which comes with a `Location` header.

## Headers used

* `Content-Type: application/json` on any message with a body.

## Tools

* `curl.exe -i` shows the start line, the headers, and the body.
* `Invoke-RestMethod` reads a JSON body as an object.

## Check yourself

```quiz
Where does a response's status appear?
○ In the Content-Type header.
→ Content-Type says how to read the body, not whether the request worked.
◉ In the start line.
→ Right. The start line holds the version, the status code, and the status text.
○ In the body.
→ The body holds the response object. The status comes earlier.
○ In the Location header.
→ Location names a new resource after a 201. It is not the status.
```

```quiz
Which method reads a quote?
○ POST.
→ POST creates a quote or sends a request for work.
○ DELETE.
→ DELETE removes a quote.
○ PATCH.
→ PATCH changes part of a resource, and the calculator does not use it.
◉ GET.
→ Right. GET reads a resource and has no body.
```

```quiz
Which header tells the server how to read the body?
◉ Content-Type.
→ Right. Content-Type says whether the body is JSON, for example.
○ Location.
→ Location names a new resource after a 201.
○ Host.
→ Host names the server the request is for.
○ Errors.
→ Errors is a field in the response body, not an HTTP header.
```
