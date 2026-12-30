// The in-memory store for loan quotes. It lives as long as the server process does.
import { randomUUID } from "node:crypto";

// The quote that is here when the server starts. The lessons use its Id, so each request has a quote to work on.
const SEED_ID = "7c9e6679-7425-40de-944b-e07fc1f90ae7";
const quotes = new Map([
  [SEED_ID, { Id: SEED_ID, Amount: 10000, AnnualRate: 0.06, TermMonths: 12, MonthlyPayment: 860.66, Status: "Open" }],
]);
const acceptances = new Map();

export function allQuotes() {
  return [...quotes.values()];
}

export function findQuote(quoteId) {
  return quotes.get(quoteId) ?? null;
}

export function addQuote(amount, annualRate, termMonths, payment) {
  const quote = {
    Id: randomUUID(),
    Amount: amount,
    AnnualRate: annualRate,
    TermMonths: termMonths,
    MonthlyPayment: payment,
    Status: "Open",
  };
  quotes.set(quote.Id, quote);
  return quote;
}

export function replaceQuote(quoteId, amount, annualRate, termMonths, payment) {
  const existing = quotes.get(quoteId);
  if (existing === undefined) return null;
  const updated = { ...existing, Amount: amount, AnnualRate: annualRate, TermMonths: termMonths, MonthlyPayment: payment };
  quotes.set(quoteId, updated);
  return updated;
}

export function removeQuote(quoteId) {
  acceptances.delete(quoteId);
  return quotes.delete(quoteId);
}

export function acceptQuote(quoteId, stamp) {
  quotes.set(quoteId, { ...quotes.get(quoteId), Status: "Accepted" });
  acceptances.set(quoteId, stamp);
}

export function acceptedAt(quoteId) {
  return acceptances.get(quoteId) ?? null;
}
