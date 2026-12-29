# One Contract, Many Hosts

A contract is the set of answers a client can count on. A client that sends a request to the loan calculator knows which address to call, what the body must hold, what comes back, and which status code says what happened. Any host that keeps those promises can replace any other host, and the client never notices the difference.

The contract covers what a caller sees. It doesn't cover how the host is written. Routing, validation, error handling, and the tool that builds the description all belong to the host, and each host chapter shows how its framework does them.

That split is why this course builds five hosts. Once the contract is fixed, the differences between frameworks become visible, and you can test each host with the same requests. A difference that breaks a client is a bug in the host. A difference in how the host is written is the framework's business.
