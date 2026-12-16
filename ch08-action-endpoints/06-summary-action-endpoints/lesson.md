# Summary: Action Endpoints

## What the server does now

* `POST /calculate-payment` takes loan terms and answers `200 OK` with the monthly payment. It stores nothing.
* `POST /loan-quotes` creates a quote from the same terms, and the quote is kept.
* `POST /loan-quotes/{id}/acceptance` creates an acceptance under the quote, and a repeat accept answers `409 Conflict`.
* The calculation and the quote use the same library function, so their numbers always match.

## The rules to remember

* An action names the work in its address and keeps no record. Use one when the server does a job and nothing needs to be found again.
* A resource is something the caller creates, reads, changes, deletes, or accepts. Its address names the thing, and the method carries the verb.
* Don't put a verb in the address when a method already says it. `DELETE /loan-quotes/{id}` is better than `POST /delete-quote`.
* Acceptance is a sub-resource, because the agreement has to be kept and found again.

## Check yourself

```quiz
A caller sends the same terms to POST /calculate-payment twice. What is stored after the second request?
○ The second payment replaces the first.
→ Nothing is stored, so there is nothing to replace.
○ One quote, with the payment on it.
→ That's what POST /loan-quotes does. The calculation doesn't create a quote.
◉ Nothing. The action keeps no record, so each request stands on its own.
→ Right. An action answers from what was sent and doesn't store the answer.
○ An acceptance, because the caller asked for a payment.
→ An acceptance is a separate resource, and a calculation never creates one.
```

```quiz
Which design fits a customer who wants to come back later and accept the loan they were quoted?
○ POST /calculate-payment, with the terms in the body each time.
→ An action keeps nothing, so the customer couldn't find the loan again.
◉ POST /loan-quotes, and then POST /loan-quotes/{id}/acceptance.
→ Right. The quote is a resource the customer can find again, and the acceptance is kept under it.
○ POST /accept-quote, with the Id in the body.
→ That works, but it hides the acceptance. A sub-resource keeps it findable at its own address.
○ PUT /calculate-payment.
→ A calculation is an action, and PUT here would still store nothing.
```

```quiz
A developer writes POST /delete-quote/{id} to remove a quote. What is the problem?
○ POST is the wrong method for deleting anything.
→ POST is fine for creating things and for actions. The problem is the verb in the address.
○ The address should be plural, so it should be /delete-quotes.
→ Plural names are good for collections, but the real problem is the verb in the address.
○ Deleting needs a 201 Created answer.
→ A delete answers 204 No Content when it succeeds, not 201.
◉ The method already says the verb, so the address should be DELETE /loan-quotes/{id}.
→ Right. Putting the verb in the address hides the method, and callers can't guess it as easily.
```
