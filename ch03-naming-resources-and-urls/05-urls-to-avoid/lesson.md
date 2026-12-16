# URLs to Avoid

Most bad URLs look fine on their own. The trouble starts when a second URL for the same thing appears, or when two frameworks treat the same URL differently. Each of these examples is a real pattern, and each one gives the caller something they didn't ask for.

## A verb in the path

`POST /loan-quotes/42/delete` is an action at the end of a URL, and the method already says delete:

```text
POST /loan-quotes/42/delete
```

Its answer matches a plain `DELETE /loan-quotes/42`, which means the server now has two ways to remove a quote. Callers have to learn both, and the docs have to explain both.

## A file extension

`GET /loan-quotes.json` looks like a harmless way to say "give me the list as JSON". It adds a second address for the same list:

```text
GET /loan-quotes.json
```

Both `/loan-quotes` and `/loan-quotes.json` answer with the same list. The format belongs in the request's `Accept` header, which Chapter 6 covers. The URL names the thing, and the header picks the format.

## A trailing slash

`GET /loan-quotes/` and `GET /loan-quotes` look like the same address, and frameworks don't always agree. Some redirect one to the other, and some treat them as two different addresses.

In Chapter 1, you turned off the redirect in the Python server, so `GET /test/` answers `404 Not Found` instead of sending the caller to `/test`. Pick one form, and treat the other as a different address on purpose.

## Identity in the query string

`GET /loan-quotes?id=42` looks like a way to read one quote. Here's what the caller gets back:

```text
GET /loan-quotes?id=42
```

```json
{
  "RequestId": null,
  "Success": true,
  "Errors": [],
  "Quotes": [
    {
      "Id": "42",
      "Amount": 10000,
      "AnnualRate": 0.06,
      "TermMonths": 12,
      "MonthlyPayment": 860.66
    }
  ]
}
```

The answer is the usual envelope, with one quote under `Quotes`. The caller asked for one quote and got a collection, so they can't tell from the URL whether they'll get a collection or a single item. Use `/loan-quotes/42` for one quote, and save the query string for filters on the list, which Chapter 10 covers.

## Mixed case and underscores

`/Loan-Quotes` and `/loan_quotes` both look like the collection, but they're different strings. Frameworks disagree about whether they match:

```text
GET /Loan-Quotes
```

ASP.NET Core routing ignores case by default, so this answers the same as `GET /loan-quotes`. Starlette, the router under FastAPI, treats the path as case-sensitive, so the same request answers `404 Not Found` in a Python server. A URL that works on one host and fails on another is the kind of surprise that costs a team a day.

## Singular and plural mixed

`GET /loan-quote/42` is a common slip. The collection is `/loan-quotes`, so a single quote is `/loan-quotes/42`:

```text
GET /loan-quote/42
```

The answer is `404 Not Found`, because no route is named `/loan-quote/{id}`. The caller who guessed the singular form gets nothing, even though the quote exists.

---
