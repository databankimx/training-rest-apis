# Create, Read, Update, and Delete

A loan quote is a record the API keeps. Once the API keeps records, callers need a way to make one, look at it, change it, and remove it. Most resource APIs come down to those four operations, and their first letters make the acronym CRUD: create, read, update, and delete.

When you design a resource, check each of the four. If an operation is missing, the reason should be a decision you made, not something you forgot.

For the loan quote, the four operations map onto HTTP methods like this:

* **Create:** `POST /loan-quotes` makes a new quote.
* **Read:** `GET /loan-quotes` lists the quotes, and `GET /loan-quotes/{id}` reads one. The payment schedule is a read of one part of a quote, too.
* **Update:** `PUT /loan-quotes/{id}` replaces a quote's loan terms and works out the payment again.
* **Delete:** `DELETE /loan-quotes/{id}` removes a quote.

Chapter 4 explains why each method was chosen. For now, notice that the four operations fit the resource, and the action design doesn't need them. `calculate-payment` keeps nothing, so there's nothing to create, read, update, or delete. Its only operation is to calculate.
