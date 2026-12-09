# Two Ways to Model the Calculation

Suppose you want an API that works out a loan payment. There are two natural ways to design it, and the difference is what the API treats as a thing.

* **Resource style** treats the calculation as a thing the API keeps. You create a quote. The quote has an address, so you can read it back later, list all of them, or delete one.
* **Action style** treats the calculation as something the API does. You ask for a payment. The API works it out, answers, and forgets the request.

Both styles use the same loan terms and the same formula from Chapter 0. The payment a quote holds is the payment an action returns, for the same terms. The designs differ in shape, not in arithmetic.

## When each one fits

A resource fits when the things you create need to be found again. A quote a customer will come back to, compare, or cancel is a resource. An action fits when you need an answer and nothing else. A single calculation that nobody needs to revisit is an action.

Neither is better in general. The rest of this chapter shows each one, and the last step puts them side by side.
