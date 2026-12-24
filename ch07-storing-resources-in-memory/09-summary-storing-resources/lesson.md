# Summary: Storing Resources in Memory

This chapter gave the server a store, so quotes survive between requests. The store is a plain collection in the server process, and it's the simplest storage a resource API can have.

## The rules

* A `POST` to the collection creates a resource, answers `201 Created`, and sets a `Location` header to the new address.
* A `GET` on one resource answers `200 OK`, or `404 Not Found` when the Id isn't in the store.
* A `PUT` replaces all the terms of an open resource, and it answers `409 Conflict` for an accepted one.
* A `DELETE` answers `204 No Content`. A successful delete has no body, so it sends `RequestId` in a header.
* A `POST` to `/acceptance` changes an open quote to `Accepted`. A second accept answers `409 Conflict`.
* The store forgets everything when the process stops, holds one process only, has no limit on the list, and doesn't check the caller.
* A check followed by a write is not one step. Two requests can race between them unless the server makes the pair atomic.

## Check yourself

```quiz
Which status code does a successful create answer with, and why not 200?
○ 200 OK, because every success uses the same code.
→ Creating a resource is a different result from reading one, and the code says so.
◉ 201 Created, because a new resource now exists and the Location header says where it is.
→ Right. The caller learns that something new was made, and where to find it.
○ 204 No Content, because the body is only needed for reads.
→ A create sends the new quote back, so the answer has a body.
○ 202 Accepted, because the quote isn't final until a loan officer reviews it.
→ 202 means the work will finish later, and this create is finished when the answer comes back.
```

```quiz
A caller sends a successful DELETE with RequestId in the query string. Where does the RequestId come back?
◉ In a response header named RequestId, because a 204 has no body.
→ Right. The header is the only place a 204 can carry it.
○ In the body, the same as every other answer.
→ A 204 has no body, so the header is the only place to repeat it.
○ Nowhere, because a successful delete doesn't repeat anything.
→ The rule is that a request's RequestId comes back whenever the request carried one.
○ In the Location header, next to the address of the deleted quote.
→ Location is for a new resource's address. A delete has no new address.
```

```quiz
Why can two accept requests for the same quote both answer 200 OK in the C# server?
○ The dictionary in the store can't be read by two threads at once.
→ The dictionary is safe for several threads. The problem is the steps around it.
○ The Status field is a string, so comparing it is unreliable.
→ The comparison is reliable. The problem is when the comparison happens.
○ The 409 check runs after the write, not before it.
→ The check runs before the write. The trouble is the gap between the two.
◉ The check and the write are separate steps, so both requests can read Open before either one writes Accepted.
→ Right. A safe container doesn't make a check followed by a write safe. The pair needs a lock.
```
