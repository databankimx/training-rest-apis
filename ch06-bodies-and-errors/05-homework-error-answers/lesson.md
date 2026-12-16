# Homework: Error Answers

Each item is a design problem with no fixed output, so there's no check to run. Write your answer first, then open the spoiler.

## Item 1: A create with three problems

A caller sends this request:

```text
POST /loan-quotes
{"RequestId":"abc","Amount":"","AnnualRate":1.5,"TermMonths":"twelve"}
```

Write the status code and the complete answer, using the shapes from this chapter. Explain each choice in one sentence.

~~~spoiler
Every problem is in one answer, so the caller can fix all of them at once. The status is `400 Bad Request`, because the shape is wrong: `Amount` isn't a number, and `TermMonths` isn't a number either. A `422` would apply only if every field had the right type.

```json
{
  "RequestId": "abc",
  "Success": false,
  "Errors": [
    "Amount must be a number.",
    "AnnualRate must be between 0 and 1.",
    "TermMonths must be a number."
  ]
}
```

The `AnnualRate` problem would be a `422` on its own, because its value is a number that breaks a rule. Here, the wrong types on the other two fields set the status, so the answer is a `400`, and the rule problem is still listed.
~~~

## Item 2: The missing Content-Type

A caller sends a valid JSON body, but forgets the `Content-Type` header. Write the status code, the `RequestId` in the answer, and one sentence on why the server can't include the caller's `RequestId`.

~~~spoiler
The status is `415 Unsupported Media Type`. The `RequestId` is `null` in the answer, because the server doesn't read the body when the content type is wrong, so it can't find the `RequestId` the caller sent. Reading the body first and then rejecting it would be a bad design, because the server can't tell what kind of body it has been sent.
~~~

---
