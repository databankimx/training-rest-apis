# ETags on the List

~~~paths
@all
A list has the same problem as a single quote. A client that reads the first page every minute gets the whole page every time, even when nothing has changed.

The list gets an ETag of its own. It's a fingerprint of the whole answer, not of one quote. Any change to the answer changes it: a new quote, a different count, or a status change on a quote shown on the page. The rule is the same as before. A matching `If-None-Match` gets `304 Not Modified`, and anything else gets the full answer.

Each server builds the list's text its own way, so a list's ETag isn't guaranteed to match across servers. That's fine. A client only compares an ETag with the server that gave it.

The complete files for this lesson are in the Complete files lesson after this one.

@csharp
Both list branches return through one helper. The helper turns the answer into text, fingerprints the text, and decides between 304 and 200:

```csharp
string text = System.Text.Json.JsonSerializer.Serialize(payload);
string tag = "\"" + hash[..16].ToLowerInvariant() + "\"";
if (Request.Headers["If-None-Match"].ToString() == tag)
{
    return StatusCode(304);
}
return StatusCode(200, payload);
```

* The fingerprint covers the whole answer, so a change to the count or to any quote on the page changes it.
* The cursor branch and the offset branch both return `CachedAnswer(answer)`, so both get an ETag.

@python
The helper takes the answer as a dictionary and returns a response:

```python
body = json.dumps(payload, separators=(",", ":")).encode("utf-8")
tag = '"' + hashlib.sha256(body).hexdigest()[:16] + '"'
if request.headers.get("if-none-match") == tag:
    return Response(status_code=304, headers=headers)
```

* The helper writes the body itself, so the text it fingerprints is exactly the text it sends.
* The list route returns `cached_answer(request, ...)` from both of its branches.

@javascript
The helper does the same job for Express:

```javascript
const text = JSON.stringify(payload);
const tag = `"${createHash("sha256").update(text).digest("hex").slice(0, 16)}"`;
if (req.get("If-None-Match") === tag) return res.status(304).end();
return res.type("application/json").send(text);
```

* The helper sends the same text it fingerprints, so the ETag always matches the body.

~~~

~~~paths
@all
## Try it

Start the server from the runner for this lesson. If a server was already running from an earlier lesson, stop it first, so the server that answers is running this lesson's code.

Ask for the first five quotes and look for the `ETag` header. Its value can differ from server to server, so the one you see may not match the examples:

```pwsh
curl.exe -i "http://localhost:5000/loan-quotes?pageSize=5"
```

Now send that ETag back. Copy the 16 characters between the quotation marks in the ETag, and paste them in place of `PASTE-HERE`. The list hasn't changed, so the server answers `304 Not Modified` with no body:

```pwsh
curl.exe -i -H 'If-None-Match: "PASTE-HERE"' "http://localhost:5000/loan-quotes?pageSize=5"
```

## Check it automatically

The check file has thirty-nine tests. Three are new.

* The thirty-seventh checks that a list has an ETag in the right shape.
* The thirty-eighth checks that a matching list ETag gets `304` with no body.
* The thirty-ninth checks that the list's ETag changes when the list changes.

The other thirty-six are the checks from Not Modified Responses. The checks add quotes when they need them, so they don't depend on how many quotes the server starts with.

@csharp
Run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 39`.

@python
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `39 passed`.

@javascript
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 39`.

~~~

---
