// The in-memory quote store for the resource design (Chapter 7). Quotes are lost when the program stops.
// JavaScript runs one piece of code at a time, so this store needs no lock. Chapter 7 explains when that stops being true.
import { randomUUID } from 'node:crypto';
import { monthlyPayment, paymentSchedule } from './payment.js';

export class QuoteStore {
  #quotes = new Map();

  create(amount, annualRate, termMonths) {
    const quote = {
      id: randomUUID(),
      amount,
      annualRate,
      termMonths,
      monthlyPayment: monthlyPayment(amount, annualRate, termMonths),
    };
    this.#quotes.set(quote.id, quote);
    return quote;
  }

  get(quoteId) {
    return this.#quotes.get(quoteId) ?? null;
  }

  update(quoteId, amount, annualRate, termMonths) {
    if (!this.#quotes.has(quoteId)) return null;
    const quote = {
      id: quoteId,
      amount,
      annualRate,
      termMonths,
      monthlyPayment: monthlyPayment(amount, annualRate, termMonths),
    };
    this.#quotes.set(quoteId, quote);
    return quote;
  }

  listAll() {
    return [...this.#quotes.values()];
  }

  delete(quoteId) {
    return this.#quotes.delete(quoteId);
  }

  schedule(quoteId) {
    const quote = this.get(quoteId);
    if (quote === null) return null;
    return paymentSchedule(quote.amount, quote.annualRate, quote.termMonths);
  }
}
