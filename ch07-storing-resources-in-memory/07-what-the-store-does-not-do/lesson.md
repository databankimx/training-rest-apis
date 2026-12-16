
# What the Store Does Not Do

The store works, and it has limits you need to know about before you rely on it. You'll meet each of these again later in the course. Knowing them now keeps the design honest.

## It forgets everything when the server stops

Quotes live in the server's memory, and nothing is written to disk. Stop the server, start it again, and ask for the list:

```pwsh
curl.exe http://localhost:5000/loan-quotes
```

```json
{"RequestId":null,"Success":true,"Errors":[],"Quotes":[{"Id":"7c9e6679-7425-40de-944b-e07fc1f90ae7","Amount":10000,"AnnualRate":0.06,"TermMonths":12,"MonthlyPayment":860.66,"Status":"Open"}]}
```

After the restart, the list holds only the starting quote, `7c9e6679-7425-40de-944b-e07fc1f90ae7`. Every quote created before the restart is gone, along with its acceptances. A caller who saved the Id of one of those quotes gets `404 Not Found` for it. That's an honest answer, but it's a poor experience for the customer.

## Each copy of the server has its own store

Run two copies of the server, and each one has its own dictionary. A quote created on one copy doesn't exist on the other. Suppose the first copy is on port 5000 and the second is on port 5001. A caller that created a quote on 5000 and asks 5001 for it gets:

```pwsh
curl.exe -i http://localhost:5001/loan-quotes/6b1f0c2e-8a4d-4e7b-9c3a-2d5e8f1a7b90
```

```text
HTTP/1.1 404 Not Found

{"Success":false,"Errors":["No quote has that Id."]}
```

Behind a load balancer, the same caller would find its quote one time and get a 404 the next. Fixing that needs storage that every copy of the server shares, and that's outside this chapter.

## Two accepts can race

The accept route checks for an existing acceptance and then writes one. Here is how two requests that arrive together can both pass the check:

| Time | First request | Second request |
| --- | --- | --- |
| 1 | Reads: no acceptance yet | |
| 2 | | Reads: no acceptance yet |
| 3 | Writes the acceptance, answers 201 | |
| 4 | | Writes the acceptance, answers 201 |

Both callers get `201 Created`, and the second write replaces the first time. The store can't stop this, because the check and the write are two separate operations.

Whether the race can happen depends on the language. The C# server runs requests on separate threads, so the race is real there. The Python and JavaScript routes run the check and the write with no `await` between them, so one process can't interleave them. That's an accident of how those routes are written, not a guarantee, and it stops being true the moment a route waits for a database. The homework asks you to close the gap.

## It never gives memory back

Every create adds to the dictionary, and only a delete removes from it. The list returns every quote in one answer, with no paging. A handful of quotes is fine. A large store needs paging, which the course covers in a later chapter.

---
