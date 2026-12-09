# The Errors Array

Errors are written as plain sentences, one per problem, in the `Errors` array of the response. A request with three bad terms gets three sentences back:

```json
{
    "RequestId": "123ABC",
    "Success": false,
    "Errors": [
        "Amount must be greater than 0.",
        "AnnualRate must be between 0 and 1.",
        "TermMonths must be between 1 and 600."
    ]
}
```

## Why sentences and not codes

The calculator uses sentences because a person reads them, and a sentence tells the caller what to fix in plain words. A machine-readable code would need a table in the documentation to be understood. The status code already tells a program the family of the problem, and the sentence tells a person the detail.

## Why every problem is reported

A caller who fixes one problem and resubmits, only to get the next one, will spend more time than one who sees all of them at once. The checks don't stop at the first failure, so the caller gets the whole list in one answer.

## Why the array is never null

`Errors` is an empty array when nothing is wrong, and it's never `null`. Chapter 3 explained this, and the reason is the same here. A caller can read `Errors` the same way on every response, with no check first.

## Try it

Send three bad terms through the action, and print the response. Each failed check adds its own sentence to `Errors`.

~~~examples readonly
```csharp
using System.Text.Json;
using LoanCalculator;

var request = new LoanRequest { RequestId = "123ABC", Amount = 0m, AnnualRate = 7m, TermMonths = 0 };
Console.WriteLine(JsonSerializer.Serialize(Calculation.CalculatePayment(request)));
```
```python
from decimal import Decimal
from loancalculator.calculation import calculate_payment
from loancalculator.shapes import LoanRequest, to_json

request = LoanRequest(request_id="123ABC", amount=Decimal("0"), annual_rate=Decimal("7"), term_months=0)
print(to_json(calculate_payment(request)))
```
```javascript
import { calculatePayment } from './loancalculator/calculation.js';
import { toJson } from './loancalculator/shapes.js';

const request = { requestId: '123ABC', amount: 0, annualRate: 7, termMonths: 0 };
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
