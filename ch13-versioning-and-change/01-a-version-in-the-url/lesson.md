# A Version in the URL

~~~paths
@all
A version in the URL puts the version in the path. So `/v1/loan-quotes` and `/v2/loan-quotes` are different addresses, and a caller chooses its version by the address it calls.

This step adds `/v1/` to the three routes a caller needs first: the list, create, and read one quote. The unversioned paths still work, so the earlier lessons still run. A real API would retire them with a date, and the summary covers that.

Each request in this chapter is a GET or a POST to the quote API. The lesson's request reads the seed quote through the new path, so the quote's `Id` is the same as in the earlier chapters: `7c9e6679-7425-40de-944b-e07fc1f90ae7`.

The complete files for this step are in the Complete files lesson after this one.

@csharp
The list route answers on both paths. Each `HttpGet` attribute adds one route for the same method:

```csharp
[HttpGet("v1/loan-quotes")]
[HttpGet("loan-quotes")]
public IActionResult ListQuotes()
```

* The method body doesn't change, so both paths give the same answer.
* The create and read routes get the same extra line.

@python
The list route answers on both paths. Two decorators on one function add two routes:

```python
@app.get("/v1/loan-quotes")
@app.get("/loan-quotes")
def list_quotes(request: Request):
```

* The function is the same, so both paths give the same answer.
* The create and read routes get the same extra line.

@javascript
Express takes a list of paths for one handler:

```javascript
app.get(["/loan-quotes", "/v1/loan-quotes"], (req, res) => {
```

* The handler doesn't change. The create and read routes use the same list form.

Send `GET /v1/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7`. The answer is the seed quote, the same as `GET /loan-quotes/...` gives. Then send `GET /v1/loan-quotes/00000000-0000-4000-8000-0000000000ff`. The answer is `404 Not Found`, because no quote has that Id.
~~~
