# Homework: Name the Resources

Each item is a design problem with no fixed output, so there's no check to run. Write your answers down first, then open the spoiler to compare. Your answers can be different from the ones shown and still be good, as long as the reasons hold up.

## Item 1: Design a support ticket API

A support system keeps tickets, and each ticket has messages. Write the method and URL for each of these jobs:

* List all tickets.
* Create a ticket.
* Read one ticket.
* Change one ticket.
* Remove one ticket.
* List the messages on one ticket.
* Add a message to one ticket.

~~~spoiler
Here's one design that covers all seven jobs:

* `GET /tickets` lists the tickets.
* `POST /tickets` creates a ticket.
* `GET /tickets/{id}` reads one ticket.
* `PUT /tickets/{id}` changes one ticket.
* `DELETE /tickets/{id}` removes one ticket.
* `GET /tickets/{id}/messages` lists the messages on a ticket.
* `POST /tickets/{id}/messages` adds a message to a ticket.

Notice what's missing. There's no `/close` URL. Closing a ticket changes its status, so it's a `PUT /tickets/{id}` with the new status in the body. A separate `/close` URL would be a second way to change a ticket, which is the problem the last step of this chapter warns about.
~~~

## Item 2: Review five URLs

Here are five URLs from a real API. For each one, say what's wrong with it and write the URL you would use instead.

* `/Tickets.json`
* `/get-ticket?id=7`
* `/tickets/7/close`
* `/ticket/7/`
* `/ticket_messages/7`

~~~spoiler
* `/Tickets.json` has mixed case and a file extension. Use `/tickets`, and let the `Accept` header choose the format.
* `/get-ticket?id=7` has a verb in the path, and the identifier sits in the query string. Use `GET /tickets/7`.
* `/tickets/7/close` has an action at the end. Use `PUT /tickets/7` with the new status.
* `/ticket/7/` uses the singular, and it ends in a slash. Use `/tickets/7`.
* `/ticket_messages/7` uses an underscore, and it puts the messages at the top level, away from the ticket they belong to. Use `/tickets/7/messages`.
~~~

---
