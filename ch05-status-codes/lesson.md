# Status Codes

Every answer from an API starts with a status code. It's the first line the caller reads, and often the only one that scripts, caches, and monitoring tools look at before they decide what to do next. A wrong status code sends every one of them down the wrong path.

This chapter covers the five classes of status codes, the codes a loan API needs, and why a `200 OK` with an error hidden in the body is a bug, even when the body says what went wrong.

Quotes gain one new field in this chapter. Chapter 3 listed five fields for a quote. The server now also keeps a `Status`, which is `Open` when the quote is created and `Accepted` once a caller accepts it. The Status gives the 409 conflict in step 4 something to clash with.

As before, the examples aren't runnable. Each lesson shows the requests, the answers, and what the server keeps.

---
