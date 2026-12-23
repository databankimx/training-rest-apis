/** Checks the loan terms against their limits. Each failed check adds one message. */
import Decimal from "decimal.js";

// Maximum allowed loan amount
const MAX_AMOUNT = new Decimal("10000000");

// The limit with thousands separators, built from MAX_AMOUNT so the message always matches it
const MAX_AMOUNT_TEXT = new Intl.NumberFormat("en-US").format(MAX_AMOUNT.toNumber());

// Maximum allowed loan term in months
const MAX_TERM_MONTHS = 600;

/**
 * Converts the given value to a Decimal instance if valid.
 * @param {number} value - The value to convert to Decimal
 * @returns {Decimal|null} The Decimal representation of the value, or null if invalid.
 */
function toDecimal(value) {
  if (typeof value === "boolean") return null;
  try {
    const number = new Decimal(String(value));
    return number.isFinite() ? number : null;
  } catch {
    return null;
  }
}

/**
 * Validates the loan terms against their limits. Each failed check adds one message to the returned array.
 * @param {number} amount - The total loan amount
 * @param {number} annualRate - The annual interest rate
 * @param {*} termMonths - The number of months in the loan term
 * @returns {string[]} An array of error messages for each failed validation.
 */
export function validateTerms(amount, annualRate, termMonths) {
  const errors = [];
  const amountValue = toDecimal(amount);
  if (amountValue === null) {
    errors.push("Amount must be a number.");
  } else {
    if (amountValue.lte(0)) errors.push("Amount must be greater than 0.");
    if (amountValue.gt(MAX_AMOUNT)) errors.push(`Amount must be at most ${MAX_AMOUNT_TEXT}.`);
  }
  const rate = toDecimal(annualRate);
  if (rate === null || rate.lt(0) || rate.gt(1)) errors.push("AnnualRate must be between 0 and 1.");
  const term = toDecimal(termMonths);
  if (term === null || !term.equals(term.toDecimalPlaces(0)) || term.lt(1) || term.gt(MAX_TERM_MONTHS)) {
    errors.push(`TermMonths must be between 1 and ${MAX_TERM_MONTHS}.`);
  }
  return errors;
}
