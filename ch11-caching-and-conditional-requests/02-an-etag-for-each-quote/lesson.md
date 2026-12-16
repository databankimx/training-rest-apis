# An ETag for Each Quote

~~~paths
@all
An ETag is a short label for one version of a quote. If the quote changes, the label changes. Two answers with the same ETag hold the same quote, so a client can tell whether its copy is still current.

The label is a fingerprint of the quote's fields. Each server joins the fields with `|`, hashes the text with SHA-256, and keeps the first 16 hexadecimal characters. Each language writes the numbers with a fixed number of decimal places, so the text is the same in all three servers. That's why the seed quote has the same ETag everywhere: `"2a1eaf35788b6d36"`.

Nothing is stored about old versions. The fingerprint is worked out from the quote's current fields on each request.

The complete files for this step are in the Complete files lesson after this one.

@csharp
The fingerprint is built from the quote's fields:

```csharp
private static string QuoteEtag(Quote quote)
{
    string text = string.Join("|", quote.Id, quote.Amount.ToString("F2", CultureInfo.InvariantCulture), quote.AnnualRate.ToString("F4", CultureInfo.InvariantCulture), quote.TermMonths.ToString(CultureInfo.InvariantCulture), quote.MonthlyPayment.ToString("F2", CultureInfo.InvariantCulture), quote.Status);
    return "\"" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..16].ToLowerInvariant() + "\"";
}
```

* `ToString("F2", CultureInfo.InvariantCulture)` writes `10000` as `10000.00`, with a dot as the decimal point on any computer.
* HTTP requires the ETag to be in quotation marks, so the method adds them.

The quote route then sends the ETag as a header:

```csharp
Response.Headers["ETag"] = QuoteEtag(quote);
```

@python
The fingerprint is built from the quote's fields:

```python
def quote_etag(quote: dict) -> str:
    text = "|".join([quote["Id"], f"{quote['Amount']:.2f}", f"{quote['AnnualRate']:.4f}", str(quote["TermMonths"]), f"{quote['MonthlyPayment']:.2f}", quote["Status"]])
    return '"' + hashlib.sha256(text.encode("utf-8")).hexdigest()[:16] + '"'
```

* `:.2f` writes a number with two decimal places, so `10000` becomes `10000.00`.
* `hashlib.sha256` turns the text into a fingerprint of fixed length.
* The quote route sends the result as the `ETag` header.

@javascript
The fingerprint is built from the quote's fields:

```javascript
function quoteEtag(quote) {
  const text = [quote.Id, quote.Amount.toFixed(2), quote.AnnualRate.toFixed(4), String(quote.TermMonths), quote.MonthlyPayment.toFixed(2), quote.Status].join("|");
  return `"${createHash("sha256").update(text).digest("hex").slice(0, 16)}"`;
}
```

* `toFixed(2)` does the same job as `:.2f`.
* Express adds its own ETag to every answer unless you tell it not to. This server turns that off with `app.set("etag", false);`, so the ETag from this function is the only one.

Send `GET /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7`. The dialog shows `etag: "2a1eaf35788b6d36"`. All three servers agree on that value, which is what lets the next steps use it.
~~~
