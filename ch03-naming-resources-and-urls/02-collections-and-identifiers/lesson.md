# Collections and Identifiers

A resource design usually has two kinds of address. The collection is the group, and an identifier picks out one member:

* `/loan-quotes` is the collection of quotes. `GET` lists them, and `POST` adds one.
* `/loan-quotes/{id}` is one quote. `GET` reads it, and `PUT` and `DELETE` change and remove it.

The `{id}` part is a placeholder. The caller replaces it with the identifier of the quote they want, such as `7c9e6679-7425-40de-944b-e07fc1f90ae7`.

## Plural names for collections

Use the plural for a collection, always. The collection is `/loan-quotes`, and a single quote is still `/loan-quotes/42`, not `/loan-quote/42`. Callers should be able to guess the address of one item once they know the collection, and a plural that switches to singular for one item breaks that guess.

Listing the collection returns the quotes the server holds. The answer uses the same envelope as every other response, and the quotes sit under a `Quotes` key. Here's the list with two quotes in it:

```text
GET /loan-quotes
```

```json
{
  "RequestId": null,
  "Success": true,
  "Errors": [],
  "Quotes": [
    {
      "Id": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
      "Amount": 10000,
      "AnnualRate": 0.06,
      "TermMonths": 12,
      "MonthlyPayment": 860.66
    },
    {
      "Id": "b3d1f0a2-58e4-4c1b-9a3e-2f6d8c71e905",
      "Amount": 250000,
      "AnnualRate": 0.045,
      "TermMonths": 360,
      "MonthlyPayment": 1266.71
    }
  ]
}
```

The collection gets its own named key, instead of being returned as a bare array, for two reasons. Every response has the same outer shape, so a caller reads `Success` and `Errors` the same way whatever it asked for. And the server can add fields beside `Quotes` later, such as paging details in Chapter 9, without breaking callers who read `Quotes`.

Reading one of them by its identifier gives that quote alone:

```text
GET /loan-quotes/b3d1f0a2-58e4-4c1b-9a3e-2f6d8c71e905
```

```json
{
  "Id": "b3d1f0a2-58e4-4c1b-9a3e-2f6d8c71e905",
  "Amount": 250000,
  "AnnualRate": 0.045,
  "TermMonths": 360,
  "MonthlyPayment": 1266.71
}
```

If the identifier doesn't match a quote, the answer is `404 Not Found`:

```text
GET /loan-quotes/does-not-exist
```

## The server assigns the identifier

In this design, the server gives each quote its `Id` when the quote is created. The caller never picks one. The `Location` header from the create step tells the caller where the new quote lives, so the caller doesn't have to build the address from an ID it made up.

The identifier is a GUID, which is a long random string, rather than a counter that goes 1, 2, 3. A counter tells anyone who sees the URL how many quotes exist, and it makes the next quote's address easy to guess. A GUID does neither. It doesn't make a quote private, because this tutorial has no sign-in, but it keeps the numbers to yourself.

> **Aside: why the identifier is a string.** The JSON in these examples shows `"Id"` as a string, even though the value looks like a number to some eyes. Keep it a string in every language. A GUID with leading zeros or dashes won't survive a conversion to a number, and it stops being the same identifier.

## Lowercase, kebab-case paths

Write paths in lowercase, with hyphens between words. `/loan-quotes` is the form to use. These are all the same design, and all of them are wrong:

* `/loanQuotes`, which mixes case in a way the URL doesn't require
* `/LoanQuotes`, which some frameworks treat as a different address from `/loan-quotes`
* `/loan_quotes`, with an underscore where a hyphen belongs

The lesson on URLs to avoid covers why mixed case causes trouble.

---
