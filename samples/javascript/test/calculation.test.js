import { test } from 'node:test';
import assert from 'node:assert/strict';
import { calculatePayment } from '../loancalculator/calculation.js';
import { toJson } from '../loancalculator/shapes.js';

const goodRequest = { requestId: '123ABC', amount: 10000, annualRate: 0.06, termMonths: 12 };

test('a valid request returns the payment', () => {
  const response = calculatePayment(goodRequest);
  assert.equal(response.success, true);
  assert.deepEqual(response.errors, []);
  assert.equal(response.monthlyPayment.toFixed(2), '860.66');
});

test('bad terms return errors and no payment', () => {
  const response = calculatePayment({ requestId: '123ABC', amount: 0, annualRate: 7, termMonths: 0 });
  assert.equal(response.success, false);
  assert.equal(response.errors.length, 3);
  assert.equal(response.monthlyPayment, undefined);
});

test('the request serializes with PascalCase names', () => {
  assert.equal(toJson(goodRequest), '{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":12}');
});

test('the response serializes with PascalCase names', () => {
  assert.equal(toJson(calculatePayment(goodRequest)), '{"RequestId":"123ABC","Success":true,"Errors":[],"MonthlyPayment":860.66}');
});
