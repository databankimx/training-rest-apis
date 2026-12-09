namespace LoanCalculator;

// The calculate-payment action (Chapter 2). It takes the request, works out the payment, and stores nothing.
public static class Calculation
{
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
}
