const test = require('node:test');
const assert = require('node:assert/strict');
const { checkRequestText } = require('../core/request');

test('the request editor sends only text that is a JSON object', () => {
  assert.equal(checkRequestText('{"RequestId":"123ABC"}'), null);
  assert.equal(checkRequestText('{"RequestId":'), 'The request must be valid JSON.');
  assert.equal(checkRequestText('[1]'), 'The request must be a JSON object.');
  assert.equal(checkRequestText('null'), 'The request must be a JSON object.');
  assert.equal(checkRequestText(42), 'The request is not text.');
  assert.equal(checkRequestText('x'.repeat(20001)), 'The request is too long to send.');
});
