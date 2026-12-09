# Summary: The Parts of an HTTP Exchange

This summary lists what the chapter covers. It has no explanations, so use the earlier steps for the reasons.

## Structure

* Start line, then headers, then a blank line, then an optional body.
* A request's start line holds the method, the path, and the version.
* A response's start line holds the version, the status code, and the status text.

## Methods used

* `GET` reads. No body.
* `POST` sends a request object. Has a body.
* `DELETE` removes. No body.

## Status codes used

* `200 OK`: the request worked.
* `201 Created`: a quote was created. Includes `Location`.
* `400 Bad Request`: the request was wrong. See `Errors`.
* `404 Not Found`: the URL names nothing that exists.

## Headers used

* `Content-Type: application/json` on any message with a body.
* `Location` on a `201 Created` response.

## Tools

* `Invoke-RestMethod` for the body.
* `curl.exe -i` for the start line and headers.
