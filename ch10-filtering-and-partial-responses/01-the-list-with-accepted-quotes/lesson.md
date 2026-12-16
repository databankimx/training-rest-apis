# The List with Accepted Quotes

~~~paths
@all
Before the list can be filtered, it needs something to filter. This step changes the starting data, and the list route stays as it was in Chapter 9.

Four of the generated quotes start as `Accepted`: quotes 5, 10, 15 and 20. Each one also has an acceptance on file, so a second accept on it answers `409 Conflict`, just as it would for a quote accepted through the API.

The Chapter 7 quote is still `Open`, and it stays at the end of the list.

The complete files for this step are in the Complete files lesson after this one.

@csharp
The store records the accepted quotes with their status, and their acceptances are set up at the same time:

```csharp
new KeyValuePair<string, Quote>("00000000-0000-4000-8000-000000000005", new Quote("00000000-0000-4000-8000-000000000005", 15000m, 0.05m, 60, 283.07m, "Accepted")),
...
private static readonly ConcurrentDictionary<string, string> acceptances = new(new[]
{
    new KeyValuePair<string, string>("00000000-0000-4000-8000-000000000005", "2026-11-30T15:00:00Z"),
    ...
});
```

* The `"Accepted"` at the end of each quote row is the status the list will filter on.
* The acceptances dictionary holds the time each quote was accepted, so the server knows the quote can't be accepted again.

@python
The store sets the status and the acceptance records:

```python
"00000000-0000-4000-8000-000000000005": {"Id": "00000000-0000-4000-8000-000000000005", ..., "Status": "Accepted"},
...
_acceptances: dict[str, str] = {
    "00000000-0000-4000-8000-000000000005": "2026-11-30T15:00:00Z",
    ...
}
```

* The status is `Accepted` on each of the four quotes.
* The acceptances dictionary holds the time each one was accepted.

@javascript
The store sets the status and the acceptance records:

```javascript
["00000000-0000-4000-8000-000000000005", { Id: "00000000-0000-4000-8000-000000000005", ..., Status: "Accepted" }],
...
const acceptances = new Map([
  ["00000000-0000-4000-8000-000000000005", "2026-11-30T15:00:00Z"],
  ...
]);
```

* The status is `Accepted` on each of the four quotes.
* The map holds the time each one was accepted.

Send `GET /loan-quotes?pageSize=100`. You should see 25 quotes, and four of them are `Accepted`. Then restart the server, so the seed is back, and send a second accept for quote 5 to check that it answers `409 Conflict`.
~~~
