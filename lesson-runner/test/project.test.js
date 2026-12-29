'use strict';

const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');

const { listProjectFiles, projectFolderFor, serverCommandFor, serverSettingsFor, waitForReady } = require('../core/project');

const STEP = path.join(__dirname, '..', '..', 'ch01-http-in-one-page', '03-ping');

test('the project folder for a language sits under the step\'s code folder', () => {
  assert.equal(projectFolderFor('/course/step', 'python'), path.join('/course/step', 'code', 'python'));
});

test('a real Ping stage lists every file of its project, with build output left out', () => {
  assert.deepEqual(listProjectFiles(projectFolderFor(STEP, 'csharp')), ['Controllers/CoreController.cs', 'Program.cs']);
  assert.deepEqual(listProjectFiles(projectFolderFor(STEP, 'python')), ['ch01_reference_server/__init__.py', 'ch01_reference_server/app.py']);
  assert.deepEqual(listProjectFiles(projectFolderFor(STEP, 'javascript')), ['server.js']);
});

test('build output and installed packages are not listed', () => {
  const root = fs.mkdtempSync(path.join(os.tmpdir(), 'project-'));
  for (const name of ['main.cs', 'bin/Debug/main.dll', 'obj/x.cs', 'node_modules/a/index.js', 'src/util.cs']) {
    fs.mkdirSync(path.dirname(path.join(root, name)), { recursive: true });
    fs.writeFileSync(path.join(root, name), '');
  }
  assert.deepEqual(listProjectFiles(root), ['main.cs', 'src/util.cs']);
  fs.rmSync(root, { recursive: true, force: true });
});

test('a missing project folder lists no files', () => {
  assert.deepEqual(listProjectFiles(path.join(os.tmpdir(), 'no-such-project-folder')), []);
});

test('server settings come from the lesson, and a lesson without them has none', () => {
  const settings = serverSettingsFor({ server: { entry: { python: 'ch01_reference_server.app' }, ready: 'http://localhost:5000/ping' } });
  assert.equal(settings.ready, 'http://localhost:5000/ping');
  assert.equal(settings.entry.python, 'ch01_reference_server.app');
  assert.equal(serverSettingsFor({}), null);
  assert.equal(serverSettingsFor({ server: { entry: {} } }), null);
});

test('each language starts its server with its own command', () => {
  const environment = { python: '/course/.venv/Scripts/python.exe' };
  assert.deepEqual(serverCommandFor('csharp', null, environment), { command: 'dotnet', args: ['run', '--project', 'run.csproj', '--verbosity', 'quiet'] });
  assert.deepEqual(serverCommandFor('python', 'ch01_reference_server.app', environment), { command: environment.python, args: ['-m', 'ch01_reference_server.app'] });
  assert.deepEqual(serverCommandFor('javascript', 'server.js', environment), { command: 'node', args: ['server.js'] });
});

test('a server with no entry, or an unknown language, is refused', () => {
  assert.throws(() => serverCommandFor('python', null, {}), /no Python entry/);
  assert.throws(() => serverCommandFor('javascript', undefined, {}), /no JavaScript entry/);
  assert.throws(() => serverCommandFor('rust', 'x', {}), /cannot start a server for rust/);
});

test('the wait returns true once the address answers, even with an error status', async () => {
  let calls = 0;
  const fetchImpl = async () => {
    calls += 1;
    if (calls < 3) throw new Error('connection refused');
    return { status: 404 };
  };
  let clock = 0;
  const ready = await waitForReady('http://localhost:5000/ping', {
    fetchImpl, now: () => clock, sleep: async (ms) => { clock += ms; }, timeoutMs: 5000, intervalMs: 100,
  });
  assert.equal(ready, true);
  assert.equal(calls, 3);
});

test('the wait gives up at the deadline when nothing answers', async () => {
  let clock = 0;
  const ready = await waitForReady('http://localhost:5000/ping', {
    fetchImpl: async () => { throw new Error('connection refused'); },
    now: () => clock, sleep: async (ms) => { clock += ms; }, timeoutMs: 1000, intervalMs: 300,
  });
  assert.equal(ready, false);
});

const { csharpProjectText } = require('../core/run');

test('a server project uses the web SDK, which has the ASP.NET Core types', () => {
  assert.match(csharpProjectText('/x/LoanCalculator.csproj', { web: true }), /Sdk="Microsoft\.NET\.Sdk\.Web"/);
  assert.match(csharpProjectText('/x/LoanCalculator.csproj', {}), /Sdk="Microsoft\.NET\.Sdk"/);
});

const { isLogLine } = require('../core/project');

test('server log lines are told apart from real errors', () => {
  assert.equal(isLogLine('INFO:     Started server process [46660]\n'), true);
  assert.equal(isLogLine('info: Microsoft.Hosting.Lifetime[14]\n'), true);
  assert.equal(isLogLine('Traceback (most recent call last):\n'), false);
  assert.equal(isLogLine('Unhandled exception. System.InvalidOperationException\n'), false);
  assert.equal(isLogLine('fail: Microsoft.AspNetCore.Server.Kestrel[13]\n'), false);
  assert.equal(isLogLine(' * Serving Flask app \'app\'\n'), true);
  assert.equal(isLogLine(' * Running on http://127.0.0.1:5000\n'), true);
  assert.equal(isLogLine('Press CTRL+C to quit\n'), true);
  assert.equal(isLogLine('127.0.0.1 - - [29/Dec/2026 13:31:39] "GET /ping HTTP/1.1" 200 -\n'), true);
  assert.equal(isLogLine('127.0.0.1 - - [29/Dec/2026 13:31:39] "POST /test HTTP/1.1" 400 -\n'), true);
  assert.equal(isLogLine('127.0.0.1 - - [29/Dec/2026 13:31:39] "GET /boom HTTP/1.1" 500 -\n'), false);
});

test('a request in the server settings is read, and an incomplete one is ignored', () => {
  const settings = serverSettingsFor({ server: { ready: 'http://localhost:5000/ping', request: { path: '/test', field: 'RequestId' } } });
  assert.deepEqual(settings.request, { method: 'POST', path: '/test', body: { RequestId: '' } });
  assert.deepEqual(serverSettingsFor({ server: { ready: 'http://localhost:5000/ping', request: { path: '/calc', body: { Amount: 10000 } } } }).request, { method: 'POST', path: '/calc', body: { Amount: 10000 } });
  assert.deepEqual(serverSettingsFor({ server: { ready: 'http://localhost:5000/ping', request: { method: 'GET', path: '/loan-quotes/42' } } }).request, { method: 'GET', path: '/loan-quotes/42' });
  assert.equal(serverSettingsFor({ server: { ready: 'http://localhost:5000/ping', request: { method: 'GET' } } }).request, null);
});
