# Summary: Two Designs

## What the server does now

* `POST /calculate-payment` takes the loan terms in the request body and returns the monthly payment.
* The checks run in order: the body shape and the `RequestId` (when one is sent) first, then each term must be present and a number, and then the library's limits check the values.
* Every problem, whether a missing term or a value outside its limit, goes into one `Errors` list, and the answer is `400 Bad Request`.
* A loan at a rate of 0 is divided evenly over its months, rounded to cents.
* Nothing is stored. Each request stands alone.

## The rules to remember

* Use an action when the caller wants a result and nothing needs to be kept.
* Use resources when the caller creates, reads, changes, or removes something that lasts.
* Keep the choice the same across the whole API.

## Check yourself

```quiz
Which design keeps nothing on the server?
○ The resource design.
→ A resource is something the server keeps, such as a loan quote.
◉ The action design.
→ Right. An action returns its result, and the server doesn't keep it.
○ Both designs keep everything.
→ The action design keeps nothing. Only the resource design keeps its results.
○ Neither design can run without a database.
→ The action design runs without any storage at all.
```

```quiz
What does calculate-payment answer for an amount of 0?
○ 200 OK, with a payment of 0.00.
→ A zero amount is outside the limit, so the server doesn't calculate it.
○ 422 Unprocessable Entity, with "Amount must be greater than 0." in Errors.
→ The course doesn't use 422 for this. A limit problem is a bad request, so the answer is 400.
◉ 400 Bad Request, with "Amount must be greater than 0." in Errors.
→ Right. The library's limit check reports the problem, and the answer is 400 with the message in Errors.
○ 500 Internal Server Error.
→ A 500 is for a bug. A bad amount is a caller's mistake, so the answer is 400.
```

```quiz
What is the monthly payment for 10000 at a rate of 0, over 12 months?
○ 0.00.
→ A rate of 0 still spreads the amount over the months. The payment is not zero.
○ 10000.00.
→ That's the whole amount in one payment. The amount is spread over 12 months.
○ 860.66.
→ 860.66 is the payment at a rate of 6 percent. At a rate of 0, there is no interest.
◉ 833.33.
→ Right. The library divides the amount by the months and rounds to cents.
```
