import { test } from 'node:test';
import assert from 'node:assert/strict';
import { validateTerms } from '../loancalculator/validation.js';

test('valid terms have no errors', () => {
  assert.deepEqual(validateTerms(10000, 0.06, 12), []);
});

test('a zero rate is allowed', () => {
  assert.deepEqual(validateTerms(10000, 0, 12), []);
});

test('every bad term gets its message', () => {
  assert.deepEqual(validateTerms(0, 7, 0), [
    'Amount must be greater than 0.',
    'AnnualRate must be between 0 and 1.',
    'TermMonths must be between 1 and 600.',
  ]);
});

test('an amount above the maximum is rejected', () => {
  assert.deepEqual(validateTerms(10000001, 0.06, 12), ['Amount must be at most 10,000,000.']);
});

test('a fractional term is rejected', () => {
  assert.deepEqual(validateTerms(10000, 0.06, 12.5), ['TermMonths must be between 1 and 600.']);
});
