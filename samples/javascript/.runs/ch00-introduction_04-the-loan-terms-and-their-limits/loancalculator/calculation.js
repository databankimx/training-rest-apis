// The calculate-payment action (Chapter 2). It takes the request, works out the payment, and stores nothing.
import { monthlyPayment } from './payment.js';
import { validateTerms } from './validation.js';

export function calculatePayment(request) {
  const errors = validateTerms(request.amount, request.annualRate, request.termMonths);
  if (errors.length > 0) {
    return { requestId: request.requestId, success: false, errors };
  }
  const payment = monthlyPayment(request.amount, request.annualRate, request.termMonths);
  return { requestId: request.requestId, success: true, errors: [], monthlyPayment: payment };
}
