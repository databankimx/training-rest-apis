# Caching and Conditional Requests

Every answer so far has been sent in full, even when the client already has it. A client that reads the same quote every minute gets the whole quote every minute, and the server builds it every time. HTTP has a way around that, and it has been part of the protocol since Chapter 1.

There's an old joke that cache invalidation is one of the two hard problems in computing. HTTP at least gives you the tools, and this chapter uses three of them:

* `Cache-Control` tells a client how long it may keep its copy without asking again.
* `ETag` is a short fingerprint of one version of a resource. When the resource changes, the fingerprint changes.
* Conditional requests let a client say "only answer if this has changed" with `If-None-Match`, or "only do this if it's still the version I read" with `If-Match`.

The quote API uses all three. Reads can be cached, the server answers `304 Not Modified` when a client's copy is still current, and an accept only goes through when the quote is still the version the client read.

Each lesson adds one piece to the same quote and list routes, and each one builds on the one before it. The last two lessons are a homework problem and a summary.
