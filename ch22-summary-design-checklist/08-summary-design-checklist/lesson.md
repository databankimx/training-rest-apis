# Summary: Design Checklist

## What the chapter gathered

* The order a designer meets the decisions, from the shape of a request to the choice of host.
* Four parts of a checklist: resources, methods and codes; bodies, storage and actions; the behavior every API needs; and platforms and tests.
* A worked review of the loan calculator, which names its gaps.

## What to remember

* Decide the decisions that apply to the whole API before the ones that apply to one part.
* A review ends with three kinds of answer: done, done with a known gap, and not yet decided.
* A host changes how the API is built and run, not what it promises a caller.
* A checklist is a tool for reviewing a design. It doesn't replace the judgment that the design needs.

## Check yourself

```quiz
Which decision should a designer make first?
◉ The decisions that apply to the whole API, such as the URLs and the error shape.
→ Right. Later decisions depend on those, so make them first.
○ The choice of host, because it decides everything else.
→ The host changes how the API is built and run, but not the contract, so it doesn't come first.
○ The paging rules, because a large collection is the hardest part.
→ Paging depends on the URLs and the error shape, so it comes later.
○ The description, because it is the last thing a caller reads.
→ The description describes decisions made earlier, so it comes near the end.
```

```quiz
A review finds that retried POSTs can create duplicates, and the team has not decided how to fix it. How should the review record this?
○ As done, because the service works for most callers.
→ A known problem is not done.
○ As done with a known gap, with the fix already in place.
→ The fix is not in place, so this is not a known gap with a fix.
○ It should be left out of the review, because it is not yet decided.
→ A review should name what is not decided, not hide it.
◉ As not yet decided, and named in the review.
→ Right. A review should say which answers are still open.
```

```quiz
Why does a serverless function need a separate check before deployment?
○ Because the function can't return JSON.
→ A function can return JSON. The concern is what in-process checks can't reach.
◉ Because an in-process check does not test the route, the settings, or the platform's limits.
→ Right. Those parts belong to the deployed function app, so a deployment check must cover them.
○ Because functions can't be tested at all.
→ Functions can be tested in process, with a built request.
○ Because functions always keep state between calls.
→ A function keeps no state between calls, which is why the design must be stateless.
```
