
# Homework: Quote Lifecycle

Each item is a design problem, and there's no automatic check for it. Write your answer first, then open the spoiler.

## Item 1: Close the race in acceptance

Two accept requests that arrive together can both get `201 Created`, because the check and the write are separate operations. Change the C# store so that only one accept can win. Then say in one sentence which operation makes the check and the write a single step.

~~~spoiler
`ConcurrentDictionary.TryAdd` adds a key only if the key isn't already there, and it does the check and the add in one call. Make `QuoteStore.Accept` return a `bool` from that call, and have the controller answer `409 Conflict` when it returns `false`:

```csharp
public static bool Accept(string quoteId, string acceptedAt)
{
    if (!acceptances.TryAdd(quoteId, acceptedAt))
    {
        return false;
    }
    quotes[quoteId] = quotes[quoteId] with { Status = "Accepted" };
    return true;
}
```

The Python store needs a `threading.Lock` around the check and the write, because the server can run its work on threads. The JavaScript server runs one piece of code at a time, so this exact race can't happen there as it's written. Once a handler waits for a database call, the fix moves into the database, as a write that succeeds only when no acceptance exists.
~~~

## Item 2: An empty update

A caller sends `PUT /loan-quotes/{id}` with only a RequestId, to a quote that's still open. Write the status code and the Errors list. Then say what a PATCH with only a RequestId would answer.

~~~spoiler
The answer is `400 Bad Request`, with these three messages:

```json
{"RequestId":"123ABC","Success":false,"Errors":["Amount is required.","AnnualRate is required.","TermMonths is required."]}
```

PUT replaces the whole quote, so every term is required, and a missing term is a shape problem. A PATCH with only a RequestId changes nothing, so it answers `200 OK` with the quote as it was.
~~~

## Item 3: Deleting an accepted quote

The current code lets a caller delete an accepted quote, and removes its acceptance with it. Write one argument for allowing that, and one against. Then say which answer you would choose for a loan the customer has already signed.

~~~spoiler
For allowing it: the caller owns the quote, and may have a good reason to want it gone. Against it: the acceptance is the record that the customer agreed to these terms, and deleting it erases that record.

For a signed loan, most designs refuse the delete with `409 Conflict`, or they keep the acceptance and mark the quote as withdrawn. Either way, the agreement stays on file. Whichever you choose, the answer should be the same across the whole API.
~~~

---
