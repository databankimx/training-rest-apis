// test/page.test.js
//
// Checks how a page step's lesson.json is read: the path, the ready address and the list of hosts.

'use strict';

const test = require('node:test');
const assert = require('node:assert/strict');

const { pageFor } = require('../core/catalog');

const good = {
  path: '/',
  ready: 'http://localhost:5000/ping',
  hosts: [
    { key: 'express', label: 'Express', language: 'javascript', entry: 'server.js' },
    { key: 'flask', language: 'python', entry: 'ch15_reference_server.app' },
  ],
};

test('a step without a page block has no page', () => {
  assert.equal(pageFor({ title: 'Plain' }), null);
});

test('a page block gives its path, ready address and hosts', () => {
  const page = pageFor({ page: good });
  assert.equal(page.path, '/');
  assert.equal(page.ready, 'http://localhost:5000/ping');
  assert.deepEqual(page.hosts[0], { key: 'express', label: 'Express', language: 'javascript', entry: 'server.js' });
  assert.equal(page.hosts[1].label, 'flask', 'a host without a label uses its key');
});

test('a path must start with a slash', () => {
  assert.throws(() => pageFor({ page: { ...good, path: 'index.html' } }), /must start with \//);
});

test('a page needs a ready address', () => {
  assert.throws(() => pageFor({ page: { ...good, ready: '' } }), /ready address/);
});

test('a page needs at least one host', () => {
  assert.throws(() => pageFor({ page: { ...good, hosts: [] } }), /at least one host/);
});

test('a host key must be lowercase letters', () => {
  assert.throws(() => pageFor({ page: { ...good, hosts: [{ key: 'Express 5', language: 'javascript', entry: 'server.js' }] } }), /lowercase letters/);
});

test('a host language must be one the runner knows', () => {
  assert.throws(() => pageFor({ page: { ...good, hosts: [{ key: 'ruby', language: 'ruby', entry: 'app.rb' }] } }), /unknown language/);
});

test('hostsFrom takes the hosts and their folder from the named step', () => {
  const { loadCatalog, flatten } = require('../core/catalog');
  const fs2 = require('node:fs');
  const os2 = require('node:os');
  const path2 = require('node:path');
  const root = fs2.mkdtempSync(path2.join(os2.tmpdir(), 'page-shared-'));
  const write = (file, value) => {
    fs2.mkdirSync(path2.dirname(file), { recursive: true });
    fs2.writeFileSync(file, typeof value === 'string' ? value : JSON.stringify(value), 'utf8');
  };
  write(path2.join(root, 'ch01-pages', 'lesson.md'), '# Pages\n');
  write(path2.join(root, 'ch01-pages', '01-shared', 'lesson.json'), { title: 'Shared', runtime: 'none', languages: ['javascript'], page: good });
  write(path2.join(root, 'ch01-pages', '01-shared', 'main.js'), '');
  write(path2.join(root, 'ch01-pages', '02-later', 'lesson.json'), { title: 'Later', runtime: 'none', languages: ['javascript'], page: { path: '/', ready: good.ready, hostsFrom: 'ch01-pages/01-shared' } });
  write(path2.join(root, 'ch01-pages', '02-later', 'main.js'), '');
  const later = flatten(loadCatalog(root)).find((item) => item.title === 'Later');
  assert.equal(later.page.hosts.length, 2);
  assert.equal(later.page.codeDir, path2.join(root, 'ch01-pages', '01-shared'));
});

test('openFrom is host by default and file when asked', () => {
  assert.equal(pageFor({ page: good }).openFrom, 'host');
  assert.equal(pageFor({ page: { ...good, openFrom: 'file' } }).openFrom, 'file');
  assert.throws(() => pageFor({ page: { ...good, openFrom: 'disk' } }), /openFrom must be host or file/);
});
