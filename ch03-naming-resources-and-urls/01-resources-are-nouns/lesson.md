# Resources Are Nouns

A resource is a thing the API keeps track of. A loan quote is a resource, so its URL names it with a noun: `/loan-quotes`. The method then says what you want done with the quotes. `GET` reads them, and `POST` adds one.

An action is different. The action design's endpoint, `/calculate-payment`, names something the API does, so the URL names a verb phrase. You don't keep an action, so there's nothing to find later. Chapter 2 drew the same line between the two designs, and the URLs follow it.

The rule of thumb is simple. If the thing can be found again, name it with a noun. If the thing is a request for work, name it with a verb.

Avoid verbs in resource URLs. `/create-loan-quote` puts the method into the name, which means the method is no longer doing its job. Use `POST /loan-quotes` instead.
