import { test } from 'node:test';
import assert from 'node:assert/strict';
import { monthlyPayment, paymentSchedule, roundToCents } from '../loancalculator/payment.js';

test('the worked examples match Chapter 0', () => {
  assert.equal(monthlyPayment(10000, '0.06', 12).toFixed(2), '860.66');
  assert.equal(monthlyPayment(10000, '0', 12).toFixed(2), '833.33');
  assert.equal(monthlyPayment(250000, '0.045', 360).toFixed(2), '1266.71');
});

test('halves round away from zero', () => {
  assert.equal(roundToCents('0.125').toFixed(2), '0.13');
  assert.equal(roundToCents('0.135').toFixed(2), '0.14');
});

test('the schedule ends at zero with an adjusted final payment', () => {
  const rows = paymentSchedule(10000, '0.06', 12);
  assert.equal(rows.length, 12);
  assert.equal(rows[0].Interest.toFixed(2), '50.00');
  assert.equal(rows[0].RemainingBalance.toFixed(2), '9189.34');
  assert.equal(rows[10].RemainingBalance.toFixed(2), '856.42');
  assert.equal(rows[11].Payment.toFixed(2), '860.70');
  assert.equal(rows[11].RemainingBalance.toFixed(2), '0.00');
});

test('the principal adds up to the amount', () => {
  const rows = paymentSchedule(10000, '0.06', 12);
  const total = rows.reduce((sum, row) => sum.plus(row.Principal), rows[0].Principal.minus(rows[0].Principal));
  assert.equal(total.toFixed(2), '10000.00');
});

test('a zero-rate schedule has no interest', () => {
  const rows = paymentSchedule(10000, '0', 12);
  assert.ok(rows.every((row) => row.Interest.toFixed(2) === '0.00'));
  assert.equal(rows[11].RemainingBalance.toFixed(2), '0.00');
});
