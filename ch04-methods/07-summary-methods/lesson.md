# Summary: Methods

This summary lists the methods. It has no explanations, so use the earlier steps for the reasons.

## Methods the calculator uses

* `GET`: read a ping, a quote, or a schedule. No body. Safe and idempotent.
* `POST`: create a quote, or calculate a payment. Has a body. Neither safe nor idempotent.
* `DELETE`: remove a quote. No body. Idempotent.

## Methods the calculator doesn't use

* `PUT`: replace the whole resource. Idempotent.
* `PATCH`: change part of the resource. Not guaranteed idempotent.

## Status codes for these methods

* `GET` finds the resource: `200 OK`. Missing: `404 Not Found`.
* `POST` creates a quote: `201 Created`. Calculates a payment: `200 OK`.
* `DELETE` removes a quote: `204 No Content`. Missing: `404 Not Found`.
