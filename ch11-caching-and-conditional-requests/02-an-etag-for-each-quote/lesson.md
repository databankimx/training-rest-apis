# An ETag for Each Quote

~~~paths
@all
An ETag is a short label for one version of a quote. When the quote changes, its label changes. Two answers with the same ETag hold the same quote, so a client can tell whether its copy is still current.

The label is a fingerprint of the quote's fields. The server joins the fields into one line of text, with `|` between them. It hashes that text with SHA-256, and keeps the first 16 hexadecimal characters. Each server writes the numbers with a fixed number of decimal places, so the text is the same on all three servers. That's why the seed quote has the same ETag everywhere: `"2a1eaf35788b6d36"`.

Nothing is stored about old versions. The server works out the fingerprint from the quote's current fields every time it answers.

The complete files for this lesson are in the Complete files lesson after this one.

@csharp
The fingerprint comes from one method. It joins the fields, hashes the text, and adds the quotation marks:

```csharp
string text = string.Join("|", quote.Id, quote.Amount.ToString("F2", culture), ...);
string hash = System.Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text)));
return "\"" + hash[..16].ToLowerInvariant() + "\"";
```

* `ToString("F2", culture)` writes 10000 as `10000.00`, with a dot as the decimal point on any computer.
* HTTP requires ETags to sit inside quotation marks, so the method adds them.

The quote route sends the ETag as a header:

```csharp
Response.Headers["ETag"] = QuoteEtag(quote);
```

@python
The fingerprint comes from one function. It joins the fields, hashes the text, and adds the quotation marks:

```python
text = "|".join([quote["Id"], f"{quote['Amount']:.2f}", ...])
return '"' + hashlib.sha256(text.encode("utf-8")).hexdigest()[:16] + '"'
```

* `:.2f` writes a number with two decimal places, so 10000 becomes `10000.00`.
* `hashlib.sha256` turns the text into a fingerprint of fixed length.

The quote route puts the ETag in the headers with the Cache-Control header:

```python
headers = {**CACHE_HEADERS, "ETag": quote_etag(quote)}
return JSONResponse(envelope(request_id, **quote), headers=headers)
```

@javascript
The fingerprint comes from one function. It joins the fields, hashes the text, and adds the quotation marks:

```javascript
const text = [quote.Id, quote.Amount.toFixed(2), ...].join("|");
return `"${createHash("sha256").update(text).digest("hex").slice(0, 16)}"`;
```

* `toFixed(2)` does the same job as `:.2f` in Python.
* Express adds an ETag of its own unless told not to. This server turns that off with `app.set("etag", false);`, so the ETag from this function is the only one.

The quote route sets the ETag with the Cache-Control header:

```javascript
res.set({ ...CACHE_HEADERS, ETag: tag });
```

~~~

~~~paths
@all
## Try it

Start the server from the runner for this lesson. If a server was already running from an earlier lesson, stop it first, so the server that answers is running this lesson's code.

Ask for the seed quote and look for its `ETag` header. It reads `"2a1eaf35788b6d36"`, the same value on all three servers:

```pwsh
curl.exe -i "http://localhost:5000/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7"
```

The body is the same quote as before. Only the headers are new.

## Check it automatically

The check file has thirty-three tests. Three are new.

* The thirty-first checks that a quote's ETag has the right shape: 16 hexadecimal characters inside quotation marks.
* The thirty-second checks that the same quote gives the same ETag twice.
* The thirty-third checks that an ETag changes when the quote changes.

The other thirty are the checks from Telling Clients How Long to Keep a Copy. The checks add quotes when they need them, so they don't depend on how many quotes the server starts with.

@csharp
Run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 33`.

@python
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `33 passed`.

@javascript
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 33`.

~~~

---
