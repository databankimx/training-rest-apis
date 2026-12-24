# Summary: Bodies and Errors

This chapter covered the shape of every answer, the content types that tell a server how to read a body, and the error shape that every failure uses.

## The rules

* Every answer carries `Success` and `Errors`, and it carries `RequestId` first when the request sent one.
* `Errors` is always a list. It's empty when there are no errors, and never `null`.
* A request with a body sends `Content-Type: application/json`. A missing or wrong type gets `415 Unsupported Media Type`.
* `Accept` chooses the response format, and a format never belongs in the URL.
* Every error uses the same shape, and the status code says what kind of error it is.
* A request with several problems gets all of them in one answer.
* A production API can use objects with a stable `Code`, a `Field`, and a `Message` for each error. This tutorial uses strings, and the change would be breaking.

## Check yourself

```quiz
Why is Errors an empty list rather than null when a request succeeds?
○ A null would take up more space in the response.
→ The size of the answer isn't the reason.
○ The caller needs the list to hold the request ID.
→ The request ID is in its own field, RequestId.
◉ A caller can loop over the list without checking for null first.
→ Right. An empty list lets every caller loop over Errors safely.
○ The JSON format doesn't allow null values.
→ JSON allows null. The rule is about what callers can safely do.
```

```quiz
A request has a valid JSON body but no Content-Type header. Which status code should the answer carry?
○ 400 Bad Request
→ 400 is for a body the server read and found malformed, and this body wasn't read.
◉ 415 Unsupported Media Type
→ Right. The server can't be sure how to read the body, so it refuses to guess.
○ 406 Not Acceptable
→ 406 is about the response format the caller asked for, which is Accept, not the request body.
○ 422 Unprocessable Entity
→ 422 is for a body the server read and found to break a rule.
```

```quiz
Why does the tutorial keep Errors as a list of strings, even though a production API might use objects?
○ Strings are the only type JSON supports for messages.
→ JSON supports objects, and the richer model uses them.
○ Objects can't carry a field name.
→ An object can carry a field name, and that's one of its advantages.
○ The status code already gives the field name.
→ The status code says what kind of error it is, not which field it's about.
◉ A list of strings is simple to read and test, and the object form would add a type, a code table, and a breaking change.
→ Right. The tutorial teaches the habits first, and the lesson A Production Error Model shows the richer model.
```

---
