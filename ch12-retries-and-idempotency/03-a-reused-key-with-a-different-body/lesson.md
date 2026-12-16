# A Reused Key with a Different Body

~~~paths
@all
A key is a promise that two requests are the same request. Without a check, a key could be reused for something else. A client that accidentally sends a different amount with the same key would get back the old quote, and it would believe its new request succeeded.

The server stores a fingerprint with each saved answer. The fingerprint is the parts of the body that matter for the create: the amount, the rate and the term. A reused key with a different fingerprint is refused with `422 Unprocessable Entity`. That's the same status the server uses for any well-formed request with a bad value, because the request is well formed but can't be done as sent.

Same key, same body still replays, so a genuine retry keeps working.

The complete files for this step are in the Complete files lesson after this one.

@csharp
The stored answer now includes its fingerprint, and the create route compares it before it replays:

```csharp
string fingerprint = string.Join("|", loan.Amount, loan.AnnualRate, loan.TermMonths);
if (key != "" && Idempotency.TryGetValue(key, out var saved))
{
    if (saved.Fingerprint != fingerprint)
    {
        return Rejected(422, requestId, new List<string> { "This Idempotency-Key was used with a different request." });
    }
    Response.Headers.Location = saved.Location;
    return StatusCode(saved.Status, saved.Answer);
}
```

* The fingerprint is built from the loan's parsed values, so the spacing and key order in the JSON don't change it.
* The `Rejected` helper from Chapter 6 sends the error shape with status 422.

@python
The fingerprint is part of the saved record, and `replay_answer` checks it:

```python
def replay_answer(key: str, fingerprint: str):
    saved = IDEMPOTENCY.get(key)
    if saved is None:
        return None
    if saved["fingerprint"] != fingerprint:
        return rejected(422, None, ["This Idempotency-Key was used with a different request."])
    return JSONResponse(saved["answer"], status_code=saved["status"], headers=saved["headers"])
```

* The create route builds the fingerprint from the body and passes it in.
* `json.dumps` turns the three values into the same text each time, so a replay matches.

@javascript
The check runs before a replay is sent:

```javascript
const fingerprint = JSON.stringify([body.Amount, body.AnnualRate, body.TermMonths]);
if (key !== undefined && idempotency.has(key)) {
  const replay = idempotency.get(key);
  if (replay.fingerprint !== fingerprint) return rejected(res, 422, requestId, ["This Idempotency-Key was used with a different request."]);
  return res.status(replay.status).set(replay.headers).json(replay.answer);
}
```

* `JSON.stringify` on an array gives the same text for the same three values.
* `rejected` sends the error shape with the status it's given.

Send the request above with `Idempotency-Key: lesson-key-1`. Then change `Amount` to `20000` in the editor, and send it again with the same header. The answer is `422 Unprocessable Entity`, and the message says the key was used with a different request.
~~~
