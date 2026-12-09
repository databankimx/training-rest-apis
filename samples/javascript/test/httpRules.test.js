import { test } from 'node:test';
import assert from 'node:assert/strict';
import { describeMethod } from '../loancalculator/methods.js';
import { describeStatus, statusFamily } from '../loancalculator/statuses.js';

test('GET is safe and idempotent', () => {
  assert.equal(describeMethod('GET'), 'GET: safe, idempotent');
});

test('DELETE is idempotent but not safe', () => {
  assert.equal(describeMethod('DELETE'), 'DELETE: idempotent');
});

test('POST is neither', () => {
  assert.equal(describeMethod('POST'), 'POST: neither safe nor idempotent');
});

test('the first digit gives the family', () => {
  assert.equal(statusFamily(304), 'redirect');
  assert.equal(statusFamily(404), 'client error');
});

test('describeStatus gives the code, name, and family', () => {
  assert.equal(describeStatus(404), '404 Not Found: client error');
  assert.equal(describeStatus(200), '200 OK: success');
});
