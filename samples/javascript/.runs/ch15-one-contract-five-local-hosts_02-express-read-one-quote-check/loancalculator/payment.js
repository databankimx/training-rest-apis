/** Monthly payment and payment schedule. */
import Decimal from "decimal.js";

// Decimal.js configuration for high-precision calculations and rounding mode.
const D = Decimal.clone({ precision: 40, rounding: Decimal.ROUND_HALF_UP });

// Number of months per year.
const MONTHS_PER_YEAR = 12;

/**
 * Rounds the specified value to the nearest cent (two decimal places), using half-away-from-zero rounding.
 * @param {number} value - The value to round to cents.
 * @returns {Decimal} The value rounded to cents.
 */
export function roundToCents(value) {
  return D(value).toDecimalPlaces(2, Decimal.ROUND_HALF_UP);
}

/**
 * Calculates the monthly payment for a loan based on the amount, annual interest rate, and term in months.
 * @param {number} amount - The amount of the loan
 * @param {number} annualRate - The annual interest rate
 * @param {number} termMonths - Number of months in the loan term
 * @returns {Decimal} The monthly payment rounded to cents.
 */
export function monthlyPayment(amount, annualRate, termMonths) {
  const principal = D(amount);
  const rate = D(annualRate);
  const months = Number(termMonths);
  if (rate.isZero()) return roundToCents(principal.div(months));
  const monthlyRate = rate.div(MONTHS_PER_YEAR);
  const factor = D(1).minus(D(1).plus(monthlyRate).pow(-months));
  return roundToCents(principal.times(monthlyRate).div(factor));
}

/**
 * Generates the payment schedule for a loan, including payment number, payment amount, interest, principal, and remaining balance.
 * @param {number} amount - The amount of the loan
 * @param {number} annualRate - The annual interest rate
 * @param {number} termMonths - Number of months in the loan term
 * @returns {Array} The payment schedule as an array of objects with payment details.
 */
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
