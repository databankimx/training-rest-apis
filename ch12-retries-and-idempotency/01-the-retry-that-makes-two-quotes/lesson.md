# The Retry That Makes Two Quotes

Nothing in the code changes in this step. You're going to see the problem before you fix it.

Send the request below, then send it again. The body is the same both times, so the second send is what a client does after a timeout it can't explain.

```json
{
  "RequestId": "lesson-1",
  "Amount": 10000,
  "AnnualRate": 0.06,
  "TermMonths": 12
}
```

Each send answers `201 Created` with a different `Id`. The list's `TotalCount` goes up by two, which is the proof that two quotes now exist. The client that sent both requests can't tell from either answer whether the first one was lost. It only knows it got two successes.

A `POST` is unsafe to repeat because the server has no way to recognize the second request as a repeat of the first. The next step gives it one.

Send `POST /loan-quotes` with the body above. Send it again. Each answer has a different `Id`, so you have two quotes where the client meant to make one.
