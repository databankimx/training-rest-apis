import { test } from 'node:test';
import assert from 'node:assert/strict';
import { QuoteStore } from '../loancalculator/store.js';
import { monthlyPayment } from '../loancalculator/payment.js';

test('a created quote can be read back', () => {
  const store = new QuoteStore();
  const quote = store.create(10000, 0.06, 12);
  assert.equal(store.get(quote.id), quote);
  assert.equal(quote.monthlyPayment.toFixed(2), '860.66');
});

test('each quote gets its own id', () => {
  const store = new QuoteStore();
  const first = store.create(10000, 0.06, 12);
  const second = store.create(10000, 0.06, 12);
  assert.notEqual(first.id, second.id);
  assert.equal(store.listAll().length, 2);
});

test('update keeps the id and recalculates the payment', () => {
  const store = new QuoteStore();
  const quote = store.create(10000, 0.06, 12);
  const updated = store.update(quote.id, 12000, 0.05, 24);
  assert.equal(updated.id, quote.id);
  assert.equal(updated.monthlyPayment.toFixed(2), monthlyPayment(12000, 0.05, 24).toFixed(2));
  assert.equal(store.get(quote.id).termMonths, 24);
});

test('update of an unknown id returns null', () => {
  assert.equal(new QuoteStore().update('missing', 1000, 0.05, 12), null);
});

test('delete removes the quote once', () => {
  const store = new QuoteStore();
  const quote = store.create(10000, 0.06, 12);
  assert.equal(store.delete(quote.id), true);
  assert.equal(store.get(quote.id), null);
  assert.equal(store.delete(quote.id), false);
});

test('schedule ends at zero with the adjusted final payment', () => {
  const store = new QuoteStore();
  const quote = store.create(10000, 0.06, 12);
  const rows = store.schedule(quote.id);
  assert.equal(rows.length, 12);
  assert.equal(rows[11].Payment.toFixed(2), '860.70');
  assert.equal(rows[11].RemainingBalance.toFixed(2), '0.00');
});

test('schedule of an unknown id is null', () => {
  assert.equal(new QuoteStore().schedule('missing'), null);
});
