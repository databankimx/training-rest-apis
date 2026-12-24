# Homework: Choose the Methods

Each item is a design problem with no fixed output, so there's no check to run. Write your answers first, then open the spoiler to compare.

## Item 1: Payment reminders

A quote can have payment reminders, and each reminder has its own send date. The caller needs to:

* List the reminders on a quote.
* Add a reminder to a quote.
* Read one reminder.
* Change one reminder's send date and nothing else.
* Cancel one reminder.

Write the method and URL for each job.

~~~spoiler
* `GET /loan-quotes/{id}/reminders` lists the reminders on a quote.
* `POST /loan-quotes/{id}/reminders` adds a reminder. The server picks its `Id`.
* `GET /loan-quotes/{id}/reminders/{reminderId}` reads one reminder.
* `PATCH /loan-quotes/{id}/reminders/{reminderId}` changes the send date. `PATCH` fits because the caller sends only the field that changes.
* `DELETE /loan-quotes/{id}/reminders/{reminderId}` cancels the reminder.

The reminders are nested one level under the quote, for the same reason the payment schedule nests under the quote in Nesting and When to Stop. A reminder has no meaning without its quote.
~~~

## Item 2: Is a repeated PUT safe?

A caller says: "I'll send the same `PUT` three times in case the first one failed. A `PUT` is safe to repeat, right?"

Is that right? Give a reason, and say what the caller would see after each call.

~~~spoiler
Yes, the caller is right that repeating a `PUT` leaves the same state. `PUT` is idempotent, so after three identical calls the record holds the same terms it held after one.

It isn't safe in the sense of changing nothing. The `PUT` does change the record the first time it runs. The caller should expect the same `200 OK` on each call, and the same stored record after all three.

The caller should be careful about the phrase "safe". A patch that adds months to the term is different: repeating it would add months three times. That's why the choice between setting a value and adding to one matters for retries.
~~~

---
