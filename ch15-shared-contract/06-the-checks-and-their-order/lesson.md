# The Checks and Their Order

When a create request arrives, the host checks the body against the loan terms. Each check that fails adds its message to `Errors`, and the checks run in the same order on every host.

The order matters because a caller, or a test, can compare the whole list of messages. Suppose a body has an `Amount` of -5 and a `TermMonths` of 0. Both checks fail, and the host reports both messages, in the order the contract sets:

```
Amount must be greater than 0.
TermMonths must be between 1 and 600.
```

Two hosts that run the same checks in a different order give the same problems in a different list. A test that compares the lists fails, even though both hosts caught the same mistakes.

The wording of each message comes from the contract, and every host uses it. A host may write its checks in its own way, by hand, with attributes, with models, or with middleware, but the message and its place in the list must match.
