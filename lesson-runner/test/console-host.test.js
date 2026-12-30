// test/console-host.test.js
//
// Checks that a console step's "host" names a server step, and that the catalog gives the console step that host's
// folder and server settings.

'use strict';

const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');

const { loadCatalog, flatten } = require('../core/catalog');

function writeJson(file, value) {
  fs.mkdirSync(path.dirname(file), { recursive: true });
  fs.writeFileSync(file, JSON.stringify(value), 'utf8');
}

function course(consoleHost) {
  const root = fs.mkdtempSync(path.join(os.tmpdir(), 'console-host-test-'));
  fs.mkdirSync(path.join(root, 'ch01-hosts'), { recursive: true });
  fs.writeFileSync(path.join(root, 'ch01-hosts', 'lesson.md'), '# Hosts\n', 'utf8');
  writeJson(path.join(root, 'ch01-hosts', '01-host', 'lesson.json'), {
    title: 'Host',
    server: { entry: { javascript: 'server.js' }, ready: 'http://localhost:5000/ping', request: { method: 'GET', path: '/ping' } },
  });
  fs.mkdirSync(path.join(root, 'ch01-hosts', '01-host', 'code', 'javascript'), { recursive: true });
  fs.writeFileSync(path.join(root, 'ch01-hosts', '01-host', 'code', 'javascript', 'server.js'), '', 'utf8');

  fs.mkdirSync(path.join(root, 'ch02-consoles', '01-console'), { recursive: true });
  fs.writeFileSync(path.join(root, 'ch02-consoles', 'lesson.md'), '# Consoles\n', 'utf8');
  writeJson(path.join(root, 'ch02-consoles', '01-console', 'lesson.json'), {
    title: 'Console',
    runtime: 'none',
    languages: ['javascript'],
    host: consoleHost,
  });
  return root;
}

function consoleStep(root) {
  return flatten(loadCatalog(root)).find((item) => item.kind === 'step' && item.title === 'Console');
}

test('a console step gets its host folder and server settings', () => {
  const root = course('ch01-hosts/01-host');
  const step = consoleStep(root);
  assert.equal(step.host.dir, path.join(root, 'ch01-hosts', '01-host'));
  assert.equal(step.host.server.ready, 'http://localhost:5000/ping');
  assert.equal(step.server, null);
});

test('a step without a host has no host', () => {
  const root = course('ch01-hosts/01-host');
  writeJson(path.join(root, 'ch02-consoles', '01-console', 'lesson.json'), { title: 'Console', runtime: 'none' });
  assert.equal(consoleStep(root).host, null);
});

test('a host that names something other than a chapter and a step is refused', () => {
  const root = course('../outside');
  assert.throws(() => loadCatalog(root), /must name a chapter and a step/);
});

test('a host step without a server is refused', () => {
  const root = course('ch01-hosts/01-host');
  writeJson(path.join(root, 'ch01-hosts', '01-host', 'lesson.json'), { title: 'Host' });
  assert.throws(() => loadCatalog(root), /has no server/);
});
