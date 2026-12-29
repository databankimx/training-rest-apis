# Show the Errors

When the host rejects a request, it still answers with the same JSON shape: `RequestId`, `Success` and `Errors`. The page can show those messages to the learner instead of a bare status code.

Try the form with a negative amount. The host answers 400 Bad Request, and its `Errors` list has the message for the rule that failed: `Amount must be greater than 0.`

Your script changes the answer in two ways:

* If the status is 201, the script shows the Location as before.
* Otherwise, the script reads the JSON body and lists each message in `Errors`.

The body might not be JSON at all, for example when a host answers with plain text. `response.json()` would then fail, so the script reads the text first and parses it only when it is JSON.
