// Checks the loan terms against their limits (Chapter 0, step 4). Each failed check adds one message.
import Decimal from 'decimal.js';

const MAX_AMOUNT = new Decimal('10000000');
const MAX_TERM_MONTHS = 600;

function toDecimal(value) {
  if (typeof value === 'boolean') return null;
  try {
    const number = new Decimal(String(value));
    return number.isFinite() ? number : null;
  } catch {
    return null;
  }
}

export function validateTerms(amount, annualRate, termMonths) {
  const errors = [];
  const amountValue = toDecimal(amount);
  if (amountValue === null) {
    errors.push('Amount must be a number.');
  } else {
    if (amountValue.lte(0)) errors.push('Amount must be greater than 0.');
    if (amountValue.gt(MAX_AMOUNT)) errors.push('Amount must be at most 10,000,000.');
  }
  const rate = toDecimal(annualRate);
  if (rate === null || rate.lt(0) || rate.gt(1)) errors.push('AnnualRate must be between 0 and 1.');
  const term = toDecimal(termMonths);
  if (term === null || !term.equals(term.toDecimalPlaces(0)) || term.lt(1) || term.gt(MAX_TERM_MONTHS)) {
    errors.push('TermMonths must be between 1 and 600.');
  }
  return errors;
}
