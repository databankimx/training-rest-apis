# An Idempotency Key on Create

~~~paths
@all
A `POST` creates something, and that's why a retry is risky. Say the server creates a quote, but the answer is lost on the way back. The client doesn't know whether the quote exists, so it sends the same request again, and now there are two quotes.

An idempotency key fixes that. The client picks a value, such as a random GUID, and sends it in an `Idempotency-Key` header. It uses the same key for every attempt at the same request.

The first attempt creates the quote, and the server saves the answer under that key. A later attempt with the same key gets the saved answer back, and nothing new is created. The retry can't tell it was a replay, because the status, the `Location` header, and the body match the first answer.

The server reads the key after it checks the body. A request that fails validation is never saved, so a corrected retry with the same key still works. A blank key answers `400 Bad Request`.

The saved answers live in memory, just like the quotes. A restart clears them.

@csharp
The create route looks for a saved answer before it stores anything new:

```csharp
if (SavedAnswers.TryGetValue(key, out var saved))
{
    Response.Headers.Location = saved.Location;
    return StatusCode(saved.Status, saved.Body);
}
```

* `SavedAnswers` maps each key to the answer its first attempt got.
* After the new quote is stored, the answer is saved under the key, so the next retry finds it.

@python
The create route checks the saved answers first:

```python
saved = SAVED_ANSWERS.get(key)
if saved is not None:
    return JSONResponse(saved["Body"], status_code=saved["Status"], headers=saved["Headers"])
```

* `SAVED_ANSWERS` is a dictionary from each key to the answer its first attempt got.
* `request.headers.get` returns `None` when no key was sent, and then the create runs as it always did.

@javascript
The create route checks the saved answers first:

```javascript
const saved = SAVED_ANSWERS.get(key);
if (saved) return res.status(saved.status).set(saved.headers).json(saved.body);
```

* `SAVED_ANSWERS` is a `Map` from each key to the answer its first attempt got.
* `req.get` returns `undefined` when no key was sent, and then the create runs as it always did.

~~~

~~~paths
@all
## Try it

Start the server from the runner for this lesson. If the server has run checks from earlier lessons, restart it, so the count starts at 25.

Send the same create twice with the same key. Both answers are `HTTP/1.1 201 Created`, and the second answer has the same `Id` as the first:

```pwsh
curl.exe -i -X POST http://localhost:5000/loan-quotes -H "Content-Type: application/json" -H "Idempotency-Key: demo-1" -d '{"Amount":10000,"AnnualRate":0.06,"TermMonths":12}'
curl.exe -i -X POST http://localhost:5000/loan-quotes -H "Content-Type: application/json" -H "Idempotency-Key: demo-1" -d '{"Amount":10000,"AnnualRate":0.06,"TermMonths":12}'
```

Now count the quotes. The two sends added one quote between them, so `TotalCount` is `26`:

```pwsh
curl.exe -s "http://localhost:5000/loan-quotes?pageSize=1"
```

## Check it automatically

The check file has forty-six tests. Three are new.

* The forty-fourth checks that a retry with the same key creates one quote.
* The forty-fifth checks that a retry gets the same status and `Location`.
* The forty-sixth checks that posts without a key each create a quote.

The other forty-three are the checks from Caching and Conditional Requests. The checks add quotes when they need them, so they don't depend on how many quotes the server starts with.

@csharp
Run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 46`.

@python
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `46 passed`.

@javascript
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 46`.

~~~
