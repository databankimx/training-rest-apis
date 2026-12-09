# Two Ways to Model the Calculation

Suppose you want an API that works out a loan payment. There are two natural ways to design it, and the difference is what the API treats as a thing.

* **Resource style** treats the calculation as a thing the API keeps. You create a quote. The quote has an address, so you can read it back later, list all of them, change one's terms, or delete one.
* **Action style** treats the calculation as something the API does. You ask for a payment. The API works it out, answers, and forgets the request.

Both styles use the same loan terms and the same formula from Chapter 0. The payment a quote holds is the payment an action returns, for the same terms. The designs differ in shape, not in arithmetic.

## What REST means

REST stands for Representational State Transfer. Roy Fielding described it in his 2000 doctoral dissertation as an architectural style for networked software, and the web itself is the best-known example. A REST API treats the things it manages as resources, gives each resource an address, and lets the client work with a representation of it, usually JSON, through a small set of standard methods.

The resource design in this chapter is the REST half of the tutorial. The quote has an address, and you create, read, update, and delete it with the standard methods.

The action design is different. `calculate-payment` names a procedure, not a thing the API keeps. Designers call that style remote procedure call, or RPC. Many APIs in practice mix the two, and the action design is here so you can see the difference, not because it is REST. The tutorial calls both designs REST APIs because they share the same HTTP machinery.

## When each one fits

A resource fits when the things you create need to be found again. A quote a customer will come back to, compare, or cancel is a resource. An action fits when you need an answer and nothing else. A single calculation that nobody needs to revisit is an action.

Neither is better in general. The rest of this chapter shows each one, and the last step puts them side by side.
