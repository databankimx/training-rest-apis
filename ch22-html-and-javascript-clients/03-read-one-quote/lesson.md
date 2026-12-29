# Read One Quote

The page now reads a quote from the API. The seed quote has the Id `7c9e6679-7425-40de-944b-e07fc1f90ae7`, which Chapter 14 stores in every host, so the request always finds it.

Your script sends `GET /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7`, and the host answers with the quote as JSON.

* `response.json()` reads the body and turns it into a JavaScript object.
* The object's fields have the same names as the JSON, such as `TotalPaid`.
* The script shows `TotalPaid` on the page. This is the same total the hosts from Chapters 16 to 20 send back for this quote, 10327.92.

If the host answers with a status other than 200, the script shows that status instead of reading the fields.
