# One Contract, Many Hosts

A contract is the set of answers a client can count on. A client that sends a request to the loan calculator knows which address to call, what the body must hold, what comes back, and which status code says what happened. Any host that keeps those promises can replace any other host, and the client never notices the difference.

The contract covers what a caller sees. It doesn't cover how the host is written. Routing, validation, error handling, and the tool that builds the description all belong to the host, and each host chapter shows how its framework does them.

## An example from outside this course

A USB-C cable works with a laptop from one company and a phone from another. Neither company built the other's device, and neither company needed to ask permission. The reason it works is that both follow the USB-C standard. The plug's shape, the pins, and the rules for power are fixed by the standard. How each company builds the circuits inside its own device is up to that company.

USB-C is a contract between a cable and a device. The cable can't see inside the laptop, and the laptop can't see inside the phone. Each side only has to keep the promises the standard names.

## The same idea in the loan calculator

Suppose a client sends this request:

```
POST /loan-quotes
Content-Type: application/json

{
    "Amount": 10000,
    "AnnualRate": 0.06,
    "TermMonths": 12
}
```

The contract says what happens next. A valid request gets a `201 Created` answer with a `Location` header that names the new quote. A request with a loan term outside its limits gets a `400 Bad Request`, with each problem listed in `Errors`.

If the request reaches an Express host, a FastAPI host, or an ASP.NET Core host, the client gets the same answer from each one. The client's code is the same too. It doesn't matter which framework the host uses, because the client only depends on the contract.

## Where the contract fits

The diagram shows the client on one side and the hosts on the other. The contract sits between them, and the client never reaches past it.

```mermaid
flowchart TB
    Client["Client<br>calls an address and reads the answer"] --> Contract["The contract<br>routes, bodies, status codes, response envelope, check messages"]
    Contract --> Express["Express host<br>own routing, validation, and description"]
    Contract --> FastAPI["FastAPI host<br>own routing, validation, and description"]
    Contract --> Flask["Flask host<br>own routing, validation, and description"]
    Contract --> MVC["ASP.NET Core MVC host<br>own routing, validation, and description"]
    Contract --> Minimal["ASP.NET Core Minimal API host<br>own routing, validation, and description"]
```

The arrows run from the contract to each host, and that's the point. Each host is built to meet the contract, so a host can be swapped for another without the client changing. Anything that sits below the contract line, such as how a host reads a body, is the host's own business.

That split is why this course builds five hosts. Once the contract is fixed, the differences between frameworks become visible, and you can test each host with the same requests. A difference that breaks a client is a bug in the host. A difference in how the host is written is the framework's business.
