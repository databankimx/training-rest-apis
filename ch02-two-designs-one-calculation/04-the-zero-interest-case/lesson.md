# The Zero-Interest Case

~~~paths
@all
A loan at 0 percent has no interest, so the payment is the amount spread evenly over the months. The payment formula can't handle a rate of 0, because it divides by zero. The library checks for that case before it runs the formula.

This step doesn't change the server. The server from the last step already handles the case, and this step checks it. Here is the part of the library that does the work.

The complete files for this step are in the Complete files lesson after this one. Copy them from there, since the snippets above are only the parts that change.

@csharp
The `if` at the top of the method catches the zero rate. The other lines run only when there is interest:

```csharp
    public static decimal MonthlyPaymentFor(decimal amount, decimal annualRate, int termMonths)
    {
        if (annualRate == 0m)
        {
            return RoundToCents(amount / termMonths);
        }

        decimal monthlyRate = annualRate / MonthsPerYear;
        decimal factor = 1m - 1m / Power(1m + monthlyRate, termMonths);
        return RoundToCents(amount * monthlyRate / factor);
    }
```

* The `if` compares the rate with zero, and returns early when it is zero.
* With a rate of 0, `amount / termMonths` gives the payment, and `RoundToCents` rounds it to cents.
* With interest, `monthlyRate` is the annual rate divided by 12, and the last two lines apply the payment formula.

@python
The `if` catches the zero rate. The lines after it run only when there is interest:

```python
    principal = _decimal(amount)
    rate = _decimal(annual_rate)
    months = int(term_months)
    if rate == 0:
        return round_to_cents(principal / months)
    monthly_rate = rate / MONTHS_PER_YEAR
    return round_to_cents(principal * monthly_rate / (1 - (1 + monthly_rate) ** -months))
```

* `_decimal` turns each input into a `Decimal`, so the arithmetic is exact.
* `if rate == 0:` returns early, with the amount divided by the months, rounded to cents.
* With interest, `monthly_rate` is the annual rate divided by 12, and the last line applies the payment formula.

@javascript
The first `if` catches the zero rate. The lines after it run only when there is interest:

```javascript
export function monthlyPayment(amount, annualRate, termMonths) {
  const principal = D(amount);
  const rate = D(annualRate);
  const months = Number(termMonths);
  if (rate.isZero()) return roundToCents(principal.div(months));
  const monthlyRate = rate.div(MONTHS_PER_YEAR);
  const factor = D(1).minus(D(1).plus(monthlyRate).pow(-months));
  return roundToCents(principal.times(monthlyRate).div(factor));
}
```

* `D(...)` turns each input into a decimal.js value, so the arithmetic is exact.
* `if (rate.isZero())` returns early, with the amount divided by the months, rounded to cents.
* With interest, `monthlyRate` is the annual rate divided by 12, and the last two lines apply the payment formula.

@all
## Try it

Start the server with the command from your language's tab above, and wait for its listening message.

Send a request with an annual rate of 0:

```pwsh
curl.exe -i -X POST http://localhost:5000/calculate-payment -H "Content-Type: application/json" -d '{"RequestId":"123ABC","Amount":10000,"AnnualRate":0,"TermMonths":12}'
```

The answer is `200 OK`, and the payment is `833.33`, which is 10000 divided by 12, rounded to cents:

```json
{"RequestId":"123ABC","Success":true,"Errors":[],"MonthlyPayment":833.33}
```

## Check it automatically

The check sends a loan at 0 percent and passes when the answer is `200 OK` and the payment is `833.33`. Keep the server running in one terminal, and run the check from a second terminal.

@csharp
Replace the contents of `ReferenceServer.Tests\CalculatorTests.cs` with this test. It's the same shape as the earlier checks, with a rate of 0:

```csharp
    public async Task Zero_interest_divides_the_amount_evenly()
    {
        var content = new StringContent("""{"RequestId":"123ABC","Amount":10000,"AnnualRate":0,"TermMonths":12}""", Encoding.UTF8, "application/json");
        var response = await Client.PostAsync("/calculate-payment", content);
        Assert.That((int)response.StatusCode, Is.EqualTo(200));
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.That(document.RootElement.GetProperty("MonthlyPayment").GetDecimal(), Is.EqualTo(833.33m));
    }
```

Start the server with `dotnet run` in the `ReferenceServer` folder, and keep it running. From the solution folder, in a second PowerShell 7 window, run:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 1`.

@python
Replace the contents of `tests\test.py` with this check:

```python
def test_zero_interest_divides_the_amount_evenly():
    body = json.dumps({"RequestId": "123ABC", "Amount": 10000, "AnnualRate": 0, "TermMonths": 12}).encode("utf-8")
    request = urllib.request.Request(f"{BASE}/calculate-payment", data=body, headers={"Content-Type": "application/json"}, method="POST")
    with urllib.request.urlopen(request, timeout=5) as response:
        assert response.status == 200
        answer = json.loads(response.read().decode("utf-8"))
    assert answer["MonthlyPayment"] == 833.33
```

With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `1 passed`.

@javascript
Replace the contents of `tests\test.js` with this check:

```javascript
test("zero interest divides the amount evenly", async () => {
  const response = await fetch(`${BASE}/calculate-payment`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ RequestId: "123ABC", Amount: 10000, AnnualRate: 0, TermMonths: 12 }),
  });
  assert.equal(response.status, 200);
  const answer = await response.json();
  assert.equal(answer.MonthlyPayment, 833.33);
});
```

With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 1`.

~~~

