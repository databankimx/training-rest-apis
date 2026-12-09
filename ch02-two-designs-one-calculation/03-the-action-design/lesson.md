# The Action Design

The action design doesn't keep anything. You call one action, `calculate-payment`, with the loan terms. The API answers with the payment and stores nothing.

## Calculating a payment

Send the same request you sent to the resource design, to `POST /calculate-payment`:

```json
{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":12}
```

The response has the response base and the result. It has no `Id`, because nothing was created:

```json
{"RequestId":"123ABC","Success":true,"Errors":[],"MonthlyPayment":860.66}
```

In PowerShell:

```pwsh
$body = @{ RequestId = "123ABC"; Amount = 10000; AnnualRate = 0.06; TermMonths = 12 } | ConvertTo-Json
Invoke-RestMethod -Uri http://localhost:5000/calculate-payment -Method Post -Body $body -ContentType "application/json"
```

## What the action design doesn't do

Ask the API for the same payment again, and it works the whole calculation out again. Nothing is remembered between calls. If you want to find a result later, the action design can't help you. That's the trade the design makes, and Chapters 16 and 17 depend on it.

## Try it

Call the action with a good request, and print the response it returns. The function takes the request and returns the response, with no server and no storage in between.

~~~examples readonly
```csharp
using System.Text.Json;
using LoanCalculator;

var request = new LoanRequest { RequestId = "123ABC", Amount = 10000m, AnnualRate = 0.06m, TermMonths = 12 };
Console.WriteLine(JsonSerializer.Serialize(Calculation.CalculatePayment(request)));
```
```python
from decimal import Decimal
from loancalculator.calculation import calculate_payment
from loancalculator.shapes import LoanRequest, to_json

request = LoanRequest(request_id="123ABC", amount=Decimal("10000"), annual_rate=Decimal("0.06"), term_months=12)
print(to_json(calculate_payment(request)))
```
```javascript
import { calculatePayment } from './loancalculator/calculation.js';
import { toJson } from './loancalculator/shapes.js';

const request = { requestId: '123ABC', amount: 10000, annualRate: 0.06, termMonths: 12 };
console.log(toJson(calculatePayment(request)));
```
~~~

## The library code behind these calls

The examples above call the library. Here is the code that runs inside those calls, in each language.

~~~examples readonly
```csharp
// From samples/csharp/LoanCalculator/Calculation.cs
    public static PaymentResponse CalculatePayment(LoanRequest request)
    {
        var errors = Validation.ValidateTerms(request.Amount, request.AnnualRate, request.TermMonths);
        if (errors.Count > 0)
        {
            return new PaymentResponse { RequestId = request.RequestId, Success = false, Errors = errors };
        }

        decimal payment = Payment.MonthlyPaymentFor(request.Amount, request.AnnualRate, request.TermMonths);
        return new PaymentResponse { RequestId = request.RequestId, Success = true, MonthlyPayment = payment };
    }
```
```python
# From samples/python/loancalculator/calculation.py
def calculate_payment(request: LoanRequest) -> PaymentResponse:
    errors = validate_terms(request.amount, request.annual_rate, request.term_months)
    if errors:
        return PaymentResponse(request_id=request.request_id, success=False, errors=errors)
    payment = monthly_payment(request.amount, request.annual_rate, request.term_months)
    return PaymentResponse(request_id=request.request_id, success=True, monthly_payment=payment)
```
```javascript
// From samples/javascript/loancalculator/calculation.js
export function calculatePayment(request) {
  const errors = validateTerms(request.amount, request.annualRate, request.termMonths);
  if (errors.length > 0) {
    return { requestId: request.requestId, success: false, errors };
  }
  const payment = monthlyPayment(request.amount, request.annualRate, request.termMonths);
  return { requestId: request.requestId, success: true, errors: [], monthlyPayment: payment };
}
```
~~~
