# Summary: Bodies and Errors

This summary lists the rules for bodies and errors. It has no explanations, so use the earlier steps for the reasons.

## Bodies

* `POST` and `PUT` send a request object in their bodies. `GET` and `DELETE` send none.
* A body is JSON, and its `Content-Type` is `application/json`.
* `204 No Content` has no body.

## Checks, in order

1. `Content-Type` is `application/json`, or `415`.
2. The body is present and valid JSON, or `400`.
3. `RequestId` is present and not empty, or `400`.
4. Each loan term is within its limit, or `400`.

## Errors

* Each failed check adds one sentence to `Errors`.
* All failed checks are reported in one response.
* `Errors` is an empty array when nothing failed, and it is never `null`.
* A response has no `RequestId` when the server couldn't read a request object.

## Check yourself

```quiz
Which check does the server run first on a POST?
○ The loan terms against their limits.
→ The limits come last. The server must first know what kind of body it has.
◉ The Content-Type header.
→ Right. A body it does not recognize can't be read, so the server checks the type first.
○ The RequestId.
→ The RequestId is read from the body, so the body must be checked first.
○ The Errors array.
→ Errors is part of the response, which is built after the checks.
```

```quiz
A request has a zero Amount and a TermMonths of 0. What does the response contain?
○ One message, for the first problem only.
→ The checks do not stop at the first failure, so both problems are reported.
○ An empty Errors array, with a 200 status.
→ Bad terms are a client error, so the status is 400, and Errors is not empty.
○ A 500 status, because two terms were wrong.
→ Bad input is a client mistake, so it gets a 4xx, not a 5xx.
◉ Two messages in Errors, one for each bad term, with a 400 status.
→ Right. Each failed check adds its own sentence, and the status is 400.
```

```quiz
Why is Errors an array of sentences rather than codes?
○ Because codes are not allowed in JSON.
→ JSON allows codes, so this is not the reason.
○ Because the server cannot count codes.
→ Counting is not the issue.
◉ Because a person reading the response can see what to fix from the sentence.
→ Right. The status code gives the family, and the sentence gives the detail.
○ Because the spec requires sentences in every API.
→ The spec describes this calculator, not every API, and the reason is the reader.
```
