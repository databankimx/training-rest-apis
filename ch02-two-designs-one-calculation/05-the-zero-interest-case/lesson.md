~~~paths
@all
# The Zero-Interest Case

Some loans charge no interest at all. At a rate of 0, the payment is simply the amount divided evenly across the months. The payment formula can't handle that case. With a rate of 0, its top and bottom both become zero, so the formula divides zero by zero. The library checks for a zero rate before it runs the formula.

This step doesn't change the server. The endpoint already calls the library, and the library now handles the zero rate. This step shows that part of the library and checks the result.

@csharp
The check is the first thing in `MonthlyPaymentFor`:

```csharp
if (annualRate == 0m)
{
    return RoundToCents(amount / termMonths);
}
```

* The `if` compares the rate with zero.
* When the rate is zero, the method divides the amount by the number of months, and rounds the result to cents.

The rest of the method runs only when there's interest. It works out the monthly rate and applies the formula, the same as before.

@python
The check is the `if` in `monthly_payment`, after the terms are turned into `Decimal` values:

```python
if rate == 0:
    return round_to_cents(principal / months)
```

* `if rate == 0` checks for the zero rate.
* When the rate is zero, the function divides the amount by the number of months, and rounds the result to cents.

The lines after the `if` run only when there's interest. They work out the monthly rate and apply the formula, the same as before.

@javascript
The check is the first `if` in `monthlyPayment`, after the terms are turned into decimal values:

```javascript
if (rate.isZero()) return roundToCents(principal.div(months));
```

* `rate.isZero()` checks for the zero rate.
* When the rate is zero, the function divides the amount by the number of months, and rounds the result to cents.

The lines after the `if` run only when there's interest. They work out the monthly rate and apply the formula, the same as before.

@all
## Run it

Start the server with the command for your language, and wait for its listening line.

@csharp
Click **Start server** in the lesson runner, or run `dotnet run` in the `ReferenceServer` folder in PowerShell 7.

@python
Click **Start server** in the lesson runner, or run `python -m ch01_reference_server.app` in your project folder in PowerShell 7.

@javascript
Click **Start server** in the lesson runner, or run `node server.js` in your project folder in PowerShell 7.

@all
From a second PowerShell 7 window, send a loan at 0 percent:

```pwsh
curl.exe -i -X POST http://localhost:5000/calculate-payment -H "Content-Type: application/json" -d '{"RequestId":"123ABC","Amount":10000,"AnnualRate":0,"TermMonths":12}'
```

The first line should be `HTTP/1.1 200 OK`. The body should show a payment of `833.33`, which is 10000 divided by 12, rounded to cents:

```json
{"RequestId":"123ABC","Success":true,"Errors":[],"MonthlyPayment":833.33}
```

Stop the server with Ctrl+C before you move on.

## Check it automatically

The check sends the same loan at 0 percent. It passes when the answer is `200 OK` and the payment is `833.33`. Keep the server running in one window, and run the check from a second one.

@csharp
Replace the contents of `ReferenceServer.Tests\CalculatorTests.cs` with the check below. The complete file is in the Complete files sub-lesson:

```csharp
[Test]
public async Task Zero_interest_divides_the_amount_evenly()
{
    var content = new StringContent("""{"RequestId":"123ABC","Amount":10000,"AnnualRate":0,"TermMonths":12}""", Encoding.UTF8, "application/json");
    var response = await Client.PostAsync("/calculate-payment", content);
    Assert.That((int)response.StatusCode, Is.EqualTo(200));
    using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    Assert.That(document.RootElement.GetProperty("MonthlyPayment").GetDecimal(), Is.EqualTo(833.33m));
}
```

From the solution folder, in a second PowerShell 7 window, run:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 1`.

@python
Replace the contents of `tests\test.py` with the check below. The complete file is in the Complete files sub-lesson. The `post` helper sends the request and returns the status and the answer:

```python
def test_zero_interest_divides_the_amount_evenly():
    status, answer = post({"RequestId": "123ABC", "Amount": 10000, "AnnualRate": 0, "TermMonths": 12})
    assert status == 200
    assert answer["MonthlyPayment"] == 833.33
```

With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `1 passed`.

@javascript
Replace the contents of `tests\test.js` with the check below. The complete file is in the Complete files sub-lesson:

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
