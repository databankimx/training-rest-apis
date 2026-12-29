# Checklist: Behavior Every API Needs

This part covers the behavior a caller depends on across many requests. Each question has a chapter that taught it.

## Paging and sorting (Chapter 9)

* [ ] Large collections are paged, with a default size and a maximum size.
* [ ] The response says how to reach the next page.
* [ ] You have chosen offset paging or cursor paging, and you can say why.

## Filtering and partial responses (Chapter 10)

* [ ] A collection can be filtered on the fields that callers need.
* [ ] A caller can ask for only the fields it needs, and the response leaves out the rest.
* [ ] An unknown filter or field gets a clear error, not a silent result.

## Caching and conditional requests (Chapter 11)

* [ ] Each response says how long it may be cached, with `Cache-Control`.
* [ ] A response that can change has an `ETag`.
* [ ] A caller that sends `If-None-Match` can get a 304 when nothing has changed.

## Retries and idempotency (Chapter 12)

* [ ] A retried POST cannot create two resources. An idempotency key or a similar rule prevents it.
* [ ] The service returns 429 or 503 when a caller should retry, and `Retry-After` says when.

## Versioning and change (Chapter 13)

* [ ] You have written down how the API is versioned: in the URL, or in a header.
* [ ] Additive changes, such as a new optional field, do not break a caller.
* [ ] You have a short list of changes that do break a caller, and a rule for when to make them.

## Describing the API (Chapter 14)

* [ ] The API has a description, such as an OpenAPI file.
* [ ] The description matches the real behavior, and a test checks it.
* [ ] The reference docs have request and response examples.
* [ ] A changelog records each change to the API.
