# What the Store Does Not Do

The store works, and it's easy to read. It also has limits, and a design isn't finished until you know where they are. This lesson names them so you can judge them before a database replaces the store.

## It forgets everything when it stops

The store lives in the server process. When the server stops, every quote goes with it, and the seed quote comes back the next time the server starts. Nothing is written to a disk, so a crash loses the same data as a clean stop.

## It holds one process only

Each server process has its own store. Two copies of the server, running behind a load balancer, would each hold a different set of quotes, and a caller could create a quote on one copy and find it missing on the other. A database solves this by being the one place every copy reads from.

## It has no limit

The list route answers with every quote the store holds. That's fine for a demonstration, but a store with thousands of quotes would send thousands of quotes in one answer. A production API pages the list, so each answer carries a bounded number of quotes and a way to ask for the next page.

## It doesn't check who is asking

Any caller can read, change, delete, or accept any quote, because the server doesn't know who the caller is. Real quotes belong to customers and loan officers, and a real API checks the caller before it reads or changes anything. This tutorial leaves that out for simplicity, and a later chapter on security would have to add it.

## Two requests can race on the acceptance check

The acceptance route checks the status, and then it changes the status. Those are two separate steps. Suppose two callers send an accept for the same open quote at the same moment. Each request can read `Open` before either one writes `Accepted`. Both then pass the `409` check, and both answers say `200 OK`.

The answer depends on how the server runs the requests:

* In the C# server, each request runs on its own thread, so two accepts can interleave. The dictionary is safe to use from several threads, but a check followed by a write is not one safe step, even when each part is safe on its own.
* In the Python server, the check and the write happen with no `await` between them, so one worker runs them without interruption. A deployment with several workers would have the same race as the C# server.
* In the JavaScript server, each route runs to the end before the next request starts, so this race doesn't happen. That's a property of this server, not a rule any caller can rely on.

The homework asks you to close the race in the C# server. The fix is to make the check and the write one step.

## It has no rule for deleting an accepted quote

The delete route removes an accepted quote as easily as an open one. That's a choice, and the homework asks you to argue it. A customer may have acted on an accepted quote, and removing it can leave the loan office with no record of what was agreed.
