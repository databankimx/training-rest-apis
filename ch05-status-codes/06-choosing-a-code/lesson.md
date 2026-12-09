# Choosing a Code

When you write an endpoint, you decide the code for each outcome. Ask these questions in order.

1. Did the request work? If so, was something created (`201`), was there nothing to return (`204`), or is the answer in the body (`200`)?
2. If not, did the client send something wrong? If so, it's a `4xx`. Pick the one that names the problem: `400` for bad input, `404` for a missing address, `405` for a wrong method, `415` for a wrong body type.
3. Is the server at fault? If so, it's a `5xx`. A bug is `500`. Infrastructure trouble is `502`, `503`, or `504`, depending on which part failed.

Two rules keep the answers consistent. Give the same scenario the same code every time, and give every platform the same code for the same scenario. Chapter 0's table is the reference for this calculator, so any platform that differs from it has a bug.
