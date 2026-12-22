# The Function

This step writes the function. It reads the body, checks the terms, calculates the payment with the shared library, and returns the answer in the same shape as Chapter 8.

The function checks its input in this order:

* It reads the body as JSON. A body that isn't JSON gets a 400 answer.
* It checks that `Amount`, `AnnualRate` and `TermMonths` are present. A missing term gets a 400 answer.
* It runs the shared loan rules. A rule that fails, such as an amount of zero or less, gets a 422 answer.
* It calculates the payment with the shared library and returns a 200 answer.

Every answer goes through one helper, `respond`, so each one has the same keys: `RequestId`, `Success`, `Errors`, and `MonthlyPayment` when the calculation works.

The HTTP trigger is declared in the code. In Python it is the `@app.route` decorator. In JavaScript it is the `app.http` call. The trigger names the route, the method and the authorization level, so no separate settings file is needed for these samples.

The step ends by calling the function with a request built in code, and printing the status and the body. The library is copied into the step's run folder, so the imports work the same way as in the other chapters.

The complete files are in the "Complete files" sub-lesson below.
