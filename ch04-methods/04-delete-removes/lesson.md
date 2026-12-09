# DELETE Removes

`DELETE` removes the resource at the address. The calculator uses it once, on a single quote:

```
DELETE /loan-quotes/3f2a9c1e-8b7d-4e6a-9f10-2c5d8e7b1a44 HTTP/1.1
```

A successful delete answers `204 No Content`, with no body. If the quote is already gone, the server answers `404 Not Found`, as the Chapter 0 table says.

That second answer is worth a moment. Send the same delete twice. The first removes the quote, and the second finds nothing and answers `404`. The quote is gone either way, so the end state is the same. The status code differs because the second call found nothing to remove. The method is idempotent, which means repeating it leaves the same result, even when the response differs.
