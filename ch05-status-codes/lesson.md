# Status Codes

Every answer from an API starts with a status code. It's the first line the caller reads, and often the only one that scripts, caches, and monitoring tools check before they decide what to do next. A wrong status code sends every one of them down the wrong path.

This chapter covers the five classes of status codes, the codes the quote API uses, and why a `200 OK` with an error hidden in the body is a bug.

The quote API gains one field and one action in this chapter. A quote's `Status` is `Open` when the quote is created, and `Accepted` after a caller accepts it. Accepting is a `POST` to `/loan-quotes/{id}/acceptance`. An accepted quote can't change, so some requests now answer `409 Conflict`.

As before, the examples aren't runnable. Each lesson shows the requests, the answers, and what the server keeps.

---
