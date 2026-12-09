# The Running Example

Every chapter in this tutorial uses one service, a loan calculator. It takes three numbers: how much you borrow, the yearly interest rate, and how many months you'll take to pay it back. It returns the monthly payment.

The service is deliberately dull. Its rules are plain arithmetic that you can check by hand, and it needs no database, no network call, and no account. That lets each chapter focus on the design of the API, not on everything around it. It also keeps the early chapters honest. When a request misbehaves, the problem is in the API, not somewhere in a system you haven't met yet.

## Two designs for the same calculation

The service comes in two designs, and Chapter 2 introduces both.

* **Resource style.** You create a loan quote, which is a stored record of a calculation. You can read it back, list all the quotes, read a quote's payment schedule, and delete it. Quotes are things the API keeps track of, so the URLs name them: `/loan-quotes`.
* **Action style.** You call one action, `calculate-payment`, with the loan terms. It returns the result and stores nothing. An action is something the API does, so the URL names the verb: `/calculate-payment`.

Both designs produce the same numbers. Put the two requests side by side, and the difference is in how the request is shaped, not in the arithmetic. That's deliberate. It lets you judge each design on its own merits, instead of judging one by how it happens to compute.

## Where the quotes live

The resource design keeps its quotes in memory, in a dictionary that lasts as long as the program runs. When the program stops, the quotes are gone. Chapter 7 says so plainly, because it's better to hear it there than to find out the hard way.

The serverless chapters use only the action design, and Chapters 16 and 17 explain why. If you want to learn about databases and persistent storage, this tutorial will point you elsewhere.
