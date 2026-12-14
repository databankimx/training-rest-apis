// Automatic check for the Ping stage. The server must already be running on port 5000.
import { test } from 'node:test';
import assert from 'node:assert/strict';

const BASE = 'http://localhost:5000';

test('Ping answers 200 with the online line', async () => {
  const response = await fetch(`${BASE}/ping`);
  assert.equal(response.status, 200);
  assert.match(await response.text(), /Loan Calculator is online/);
});
