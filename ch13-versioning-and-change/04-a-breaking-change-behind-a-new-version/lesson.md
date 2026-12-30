# A Breaking Change Behind a New Version

~~~paths
@all
Some changes can't be made safely in place. Renaming a field is one of them. A caller that reads `MonthlyPayment` finds nothing when the field is gone, and it breaks without warning. The rule for a breaking change is that old callers keep the old shape, and the new shape goes behind a new version.

Version 2 renames `MonthlyPayment` to `PaymentAmount`. Version 1 keeps `MonthlyPayment`, so its answers are the same as before the rename. Callers that want the new name move to the version two door when they're ready.

The two versions show one quote in two shapes. A cache, or a client that holds a copy, could mix them up. So each version gets its own ETag for the same quote. A caller that sends a version one ETag to the version two door gets a full answer, not a `304 Not Modified` that would keep its copy of the old shape.

The sort names don't change in this lesson. Sorting by `MonthlyPayment` still works in both versions, because sorting isn't part of the shape of an answer. `fields` does follow the shape, so it uses the names of the version it's asked through.

@csharp
The quote's values are built for the version the request asked for:

```csharp
[version == "2" ? "PaymentAmount" : "MonthlyPayment"] = quote.MonthlyPayment,
```

* The stored quote still has one field, `MonthlyPayment`. Only the answer changes its name.
* `ApiVersion` reads the version the middleware saved for this request.

@python
The view renames the field for version two, and the ETag gets a prefix for that version:

```python
if version == "2":
    shown["PaymentAmount"] = shown.pop("MonthlyPayment")
```

```python
if version != "1":
    text = f"v{version}|" + text
```

* `shown` is a copy, so the stored quote keeps `MonthlyPayment`.
* Version 1 has no prefix, so its tags are the same as before this lesson.

@javascript
The view renames the field for version two, and the ETag gets a prefix for that version:

```javascript
if (version === "2") {
  shown.PaymentAmount = shown.MonthlyPayment;
  delete shown.MonthlyPayment;
}
```

```javascript
if (version !== "1") text = `v${version}|${text}`;
```

* `shown` is a copy, so the stored quote keeps `MonthlyPayment`.
* Version 1 has no prefix, so its tags are the same as before this lesson.

~~~

~~~paths
@all
## Try it

Start the server from the runner for this lesson. Read the seed quote through the version one door. The answer has `MonthlyPayment`:

```pwsh
curl.exe -s http://localhost:5000/v1/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7
```

Read it through the version two door. The answer has `PaymentAmount` instead:

```pwsh
curl.exe -s http://localhost:5000/v2/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7
```

Send the version one ETag to the version two door. The answer is `HTTP/1.1 200 OK` with the whole quote, not `304 Not Modified`, because the two versions have different tags:

```pwsh
curl.exe -i http://localhost:5000/v2/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7 -H 'If-None-Match: "2a1eaf35788b6d36"'
```

## Check it automatically

The check file has sixty-eight tests. Four are new.

* The sixty-fifth checks that version two names the payment `PaymentAmount`.
* The sixty-sixth checks that version one keeps the name `MonthlyPayment`.
* The sixty-seventh checks that `fields` on version two uses its own names, and that the old name is refused.
* The sixty-eighth checks that the two versions give one quote different ETags.

The other sixty-four are the checks from An Additive Change and the chapters before it. The checks add quotes when they need them, so they don't depend on how many quotes the server starts with.

@csharp
Run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 68`.

@python
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `68 passed`.

@javascript
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 68`.

~~~
