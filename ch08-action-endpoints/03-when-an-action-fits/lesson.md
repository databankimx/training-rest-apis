# When an Action Fits

~~~paths
@all
An action fits when the result depends only on what the caller sends, and the server doesn't need to remember it. The calculation is a good fit. Given the same terms, it always gives the same payment, and nobody needs to come back and find it.

Here's a simple test. Ask whether the caller would ever need to find this result again, change it, or cancel it. If yes, it's a resource. If no, it's probably an action.

> **Common mistake: turning every operation into an action.** Once you start, it's tempting to write `POST /delete-quote` or `POST /change-rate`. Those are resource changes, and the HTTP methods already describe them: `DELETE /loan-quotes/{id}` and `PATCH /loan-quotes/{id}`. An action in the address hides the method, and it makes the API harder for a caller to guess.

Keep the verbs in the methods for resources. Use an action when the server does a job with no record to keep, as the calculation does.

There's no code in this step. The next step goes back to the quote, and the homework asks you to design an action of your own.
~~~
