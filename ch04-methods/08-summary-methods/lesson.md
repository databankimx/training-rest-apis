# Summary: Methods

This chapter covered the five methods a quote API needs, the promise each one makes about the server, and how to choose between them.

## The rules

* A method is safe if calling it changes nothing, and idempotent if repeating it leaves the same state as one call.
* `GET` reads, and it's safe and idempotent. Keep side effects out of it.
* `POST` creates a record and picks its address. Two identical calls make two records.
* `PUT` replaces the whole record, so the body must carry every field. It's idempotent.
* `PATCH` changes only the fields it names. It's an alternative to `PUT`, which this tutorial uses. A patch is idempotent when it sets values, and not when it adds to them.
* `DELETE` removes the record. It's idempotent, though a repeated call answers `404 Not Found`.
* The answer can change between calls to an idempotent method. The stored state is what has to stay the same.

## Check yourself

```quiz
Which method is both safe and idempotent?
○ POST
→ POST creates a record each time, so it's neither safe nor idempotent.
○ PATCH
→ PATCH changes the record, so it isn't safe, and it isn't always idempotent.
◉ GET
→ Right. A GET reads the record and changes nothing, so repeating it has no effect.
○ DELETE
→ DELETE is idempotent, but it changes the record, so it isn't safe.
```

```quiz
A caller sends the same create request twice with identical terms. How many quotes does the server hold afterward?
○ One quote, because the terms match.
→ The server doesn't compare terms when it creates a quote, so the second call adds another one.
○ One quote, and the second call answers 409 Conflict.
→ This design doesn't check for duplicates, so the second call doesn't fail.
◉ Two quotes, each with its own identifier.
→ Right. POST creates a new record each time, and the server picks a new address for it.
○ No quotes, because the second call cancels the first.
→ Nothing in this design cancels a create.
```

```quiz
A caller wants to change only the annual rate of an existing quote. Which request should they send?
○ POST to the quote's address with the new rate
→ POST creates a record, so this would add a new quote rather than change the existing one.
◉ PUT to the quote's address with all three terms, and the new rate
→ Right. This API uses PUT for changes, so the caller sends the whole quote with the rate changed.
○ DELETE the quote, then create it again with the new rate
→ That removes the quote and adds another one, which changes its identifier.
○ PATCH to the quote's address, sending only the new rate
→ PATCH is a real alternative, but this tutorial's API has no PATCH endpoint.
```

---
