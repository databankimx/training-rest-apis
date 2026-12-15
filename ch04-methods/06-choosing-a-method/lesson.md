# Choosing a Method

Once you know what each method promises, the choice for each job is mostly mechanical. The table below gives each job a method and the URL it uses, for the loan quotes in this tutorial.

| Job | Method | URL |
|---|---|---|
| List the quotes | `GET` | `/loan-quotes` |
| Read one quote | `GET` | `/loan-quotes/{id}` |
| Read the payment schedule | `GET` | `/loan-quotes/{id}/payment-schedule` |
| Create a quote | `POST` | `/loan-quotes` |
| Replace all of a quote's terms | `PUT` | `/loan-quotes/{id}` |
| Change some of a quote's terms | `PATCH` | `/loan-quotes/{id}` |
| Remove a quote | `DELETE` | `/loan-quotes/{id}` |

The rules behind the table are short:

* If the caller only reads, use `GET`, and make sure nothing changes.
* If the server creates a new record and picks its address, use `POST` on the collection.
* If the caller has the whole record and sends all of it back, use `PUT`.
* If the caller sends only the fields that change, use `PATCH`.
* If the record should go away, use `DELETE`.

## The action from Chapter 2 is a POST

The `calculate-payment` action from Chapter 2 doesn't store anything, and it's still a `POST`. The reason is the body. The terms are the input, and a `GET` request has no body that a server is required to read. A `POST` carries the terms in the body and creates nothing.

That's the one place where a method doesn't follow the job's name. The action runs a calculation, and the method is `POST` because the terms have to travel in the body.

> **Common mistake.** Sending a body with `GET` because the request is "just a read". Some servers ignore the body, some reject the request, and some caches never store the answer. If the read needs input, send it in the URL or use `POST`, and document which one you chose.

---
