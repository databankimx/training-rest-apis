# Choosing a Design

The rule is simple. If the caller wants a result, and nothing needs to be kept, use an action. If the caller creates things, reads them back, changes them, or removes them, use resources.

A payment calculation fits an action. It returns a result, and nothing about the calculation needs to be kept. A loan quote fits a resource. A customer comes back to a quote, compares it with another, and may change its terms, so the server has to keep it.

Some things sit on the boundary, and you can decide either way. A payment schedule could be an action that takes the terms and returns every row, or a resource that belongs to a quote. Choose the one that matches how callers use it, and keep the choice the same across the whole API.

Repeating an action is safe here. The same terms give the same answer, and nothing changes on the server. The method is still `POST`, though, and `POST` isn't defined as repeatable, so a client that retries a `POST` after a timeout could run it twice. A later part of this tutorial covers how an API protects against that.
