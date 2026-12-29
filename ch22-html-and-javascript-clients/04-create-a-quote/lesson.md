# Create a Quote

Now the page creates a quote. Your script adds a small form with three fields, Amount, Annual rate and Term in months, and a button that sends them to `POST /loan-quotes`.

The request body is JSON, the same one the hosts from Chapters 16 to 20 accept:

* `RequestId` is a new value for each request. `crypto.randomUUID()` makes one.
* `Amount`, `AnnualRate` and `TermMonths` come from the form. The form gives text, so the script changes each one to a number with `Number`.

`JSON.stringify` turns the object into text, and the `Content-Type` header tells the host it is JSON. A successful create answers 201 Created, and its `Location` header gives the address of the new quote. The script shows both.
