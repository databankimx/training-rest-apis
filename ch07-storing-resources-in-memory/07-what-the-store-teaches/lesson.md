# What the Store Teaches, and What It Doesn't

The store teaches four things. A resource needs an identifier that the server assigns. A resource needs operations to create, read, update, and delete it. A resource's payment and schedule come from its stored terms. And a store needs a lock when more than one request can touch it at once.

It doesn't teach persistence, and the limits are worth knowing.

* **A restart loses every quote.** The dictionary lives in memory, and memory is cleared when the program stops.
* **Two copies of the program don't share quotes.** Each copy has its own dictionary. If a load balancer sends a `POST` to one copy and the next `GET` to the other, the `GET` finds nothing, and the client sees a 404 for a quote it just created.
* **Serverless hosts can't keep this store at all.** AWS Lambda and Azure Functions start a fresh process for each request, or reuse one unpredictably. Chapters 16 and 17 explain this, and they use only the action design for that reason.

The lock needs a word of its own. The C# and Python stores take a lock around every change to the dictionary, because a server can run two requests at the same time, and two threads changing one dictionary at once can corrupt it. The JavaScript store doesn't take a lock, because Node.js runs one piece of JavaScript at a time. That changes if a host hands the same store to several worker threads, and then the JavaScript store needs the same care.

Real APIs that need their data to survive use a database. This tutorial doesn't teach one. Everything the store does is a stepping stone toward that, so the rules in this chapter still hold when the dictionary is replaced.

---
