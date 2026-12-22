namespace LoanCalculator.Ch15.Minimal;

// The terms and the RequestId a create body carries. The constructor's parameter names match the names in the JSON.
public sealed record CreateBody(string RequestId, decimal Amount, decimal AnnualRate, int TermMonths);
