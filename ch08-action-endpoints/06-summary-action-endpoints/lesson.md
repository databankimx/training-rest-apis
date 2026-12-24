# Summary: Action Endpoints

This chapter showed when a job is an action and when it's a resource. The calculation is the action, and the quote is the resource. Both give the same payment, and they differ in what the server keeps.

## The rules

* A calculation is an action. It takes terms, gives an answer, and stores nothing.
* An action names the work in its address, with a verb and no Id, as in `POST /calculate-payment`.
* A resource names what the server keeps, with a noun, as in `POST /loan-quotes`.
* Accepting a quote is a sub-resource with a noun address, `POST /loan-quotes/{id}/acceptance`. A second accept answers `409 Conflict`.
* When you're unsure, ask whether the server keeps the result and whether the caller will need to read it again.

## Check yourself

```quiz
Why does POST /calculate-payment use a verb in its address when resources use nouns?
○ Verbs are shorter than nouns.
→ Length has nothing to do with it.
○ The verb tells the client which HTTP method to use.
→ The method is the verb. The address names the work.
◉ The action keeps nothing, so naming the work in the address is honest.
→ Right. An action names the job, and nothing the server keeps needs an address.
○ Calculations are always sent with GET.
→ A calculation sends a body, so it uses POST.
```

```quiz
A customer accepts a quote, and the server then changes its status. Which address fits this?
○ POST /accept-quote
→ That's a verb-based action address. The acceptance is kept, so it's a resource.
◉ POST /loan-quotes/{id}/acceptance
→ Right. The acceptance is a thing the server keeps, so its address is a noun.
○ PUT /loan-quotes/{id}/status
→ PUT replaces a whole thing. This design creates an acceptance.
○ GET /loan-quotes/{id}?accept=true
→ A GET must not change anything, and this one would.
```

```quiz
Which question is the best first test for choosing between an action and a resource?
○ Is the address short?
→ Length doesn't decide the design.
○ Does the request have a body?
→ Many actions and resources both have bodies.
○ Is the job written in English?
→ Language doesn't matter here.
◉ Does the server need to keep the result, so the caller can come back to it?
→ Right. If the server keeps the result, the caller needs an address for it.
```
