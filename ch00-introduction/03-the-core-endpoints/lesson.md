# The Core Endpoints

An endpoint is one address that the API answers, together with the method a caller uses to reach it. `GET /ping` is an endpoint: `/ping` is the address, and `GET` is the method. A caller sends a request to an endpoint, and the endpoint sends back a response.

Every API in this tutorial has two endpoints that have nothing to do with loans. They exist so you can check the platform before you check the calculator. Think of them as the smoke test: if they don't work, nothing else will either.

## Ping

Ping takes no arguments. It answers with one line of text that says when the answer was produced and which API answered:

```
2026-12-09T14:32:05Z - Loan Calculator is online
```

The timestamp is in ISO 8601 format, in UTC. The `Z` at the end means UTC. That format is the same text in every language, and it sorts in time order, so a log of pings reads cleanly. If you see an old timestamp, you know you're reading an old answer.

Ping returns plain text, not a JSON object. It has nothing to report except that the API is up, and wrapping one sentence in an object would be extra work for no gain.

## Test

Test takes a request object and returns a response object. The response carries the same `RequestId` that the request carried. Test has no business logic. Its only job is to show that a request can go in, a response can come back, and the message shapes work from end to end.

Test uses the request and response base types, which the next step explains. That's why it comes second. Ping proves the platform can answer. Test proves the messages can travel.

Test has a second form that takes its value from the address instead of the body:

```
GET /test/{RequestId}
```

The `RequestId` goes in the path, so a browser can call it from the address bar. It gives the same response as the `POST` form. A `GET` is a safe method, which means calling it changes nothing on the server. The step where the endpoint is built explains what that means in practice.

## Why these two come first

Both are small enough to test completely. Ping has no inputs and one output. Test has one input, and its output is fixed by that input. Once each platform's first two steps work, you know the server, the routing, the JSON handling, and the test harness all function before any arithmetic is involved. If the arithmetic goes wrong later, you'll know where to look.
