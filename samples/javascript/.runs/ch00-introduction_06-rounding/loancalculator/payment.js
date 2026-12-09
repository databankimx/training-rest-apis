// Monthly payment and payment schedule. Every amount is rounded to cents, half away from zero (Chapter 0, step 6).
import Decimal from 'decimal.js';

const D = Decimal.clone({ precision: 40, rounding: Decimal.ROUND_HALF_UP });
const MONTHS_PER_YEAR = 12;

export function roundToCents(value) {
  return D(value).toDecimalPlaces(2, Decimal.ROUND_HALF_UP);
}

export function monthlyPayment(amount, annualRate, termMonths) {
  const principal = D(amount);
  const rate = D(annualRate);
  const months = Number(termMonths);
  if (rate.isZero()) return roundToCents(principal.div(months));
  const monthlyRate = rate.div(MONTHS_PER_YEAR);
  const factor = D(1).minus(D(1).plus(monthlyRate).pow(-months));
  return roundToCents(principal.times(monthlyRate).div(factor));
}

export function paymentSchedule(amount, annualRate, termMonths) {
  const months = Number(termMonths);
  const rate = D(annualRate);
  const payment = monthlyPayment(amount, annualRate, months);
  const monthlyRate = rate.isZero() ? D(0) : rate.div(MONTHS_PER_YEAR);
  let balance = D(amount);
  const rows = [];
  for (let number = 1; number <= months; number += 1) {
    const interest = roundToCents(balance.times(monthlyRate));
    let principalPart;
    let pay;
    if (number < months) {
      principalPart = payment.minus(interest);
      pay = payment;
    } else {
      principalPart = balance;
      pay = principalPart.plus(interest);
    }
    balance = balance.minus(principalPart);
    rows.push({
      PaymentNumber: number,
      Payment: pay,
      Interest: interest,
      Principal: principalPart,
      RemainingBalance: balance,
    });
  }
  return rows;
}
