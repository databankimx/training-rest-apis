// core/project.js
//
// A multi-file step: the files of a whole project, a server that keeps running, and the wait for it to answer.
// Pure functions only. main.js starts the process and the renderer shows the files.
//
// A step with a server has its project under its own folder: code/<language>/ holds every file of the project as it stands
// at the end of that step. The lesson's server settings, in lesson.json, say how to start it and where it answers:
//   "server": { "entry": { "python": "ch01_reference_server.app", "javascript": "server.js" },
//               "ready": "http://localhost:5000/ping" }
// C# has no entry: its run goes through the project file the runner writes, as it does for other C# steps.

'use strict';

const fs = require('node:fs');
const path = require('node:path');

// Folders that are build output or installed packages, which a project listing leaves out.
const SKIP_FOLDERS = new Set(['bin', 'obj', 'node_modules', '__pycache__', '.venv', '.runs']);

function projectFolderFor(stepDir, language) {
  return path.join(stepDir, 'code', language);
}

// The files of a project, as forward-slash paths relative to its folder, in a stable order. Build output is skipped.
function listProjectFiles(folder) {
  const found = [];
  const walk = (current, prefix) => {
    for (const entry of fs.readdirSync(current, { withFileTypes: true })) {
      if (entry.isDirectory()) {
        if (!SKIP_FOLDERS.has(entry.name)) walk(path.join(current, entry.name), `${prefix}${entry.name}/`);
      } else if (entry.isFile()) {
        found.push(`${prefix}${entry.name}`);
      }
    }
  };
  if (fs.existsSync(folder)) walk(folder, '');
  return found.sort((a, b) => a.localeCompare(b));
}

// The server settings a lesson declares, or null for a step without a server. The ready address is where the runner
// waits for the server to answer.
// The body the request editor starts with. A lesson gives the whole body, or, in the older form, the one field it sends.
function requestBodyFor(req) {
  if (req.body && typeof req.body === 'object' && !Array.isArray(req.body)) return req.body;
  if (req.field) return { [req.field]: '' };
  return null;
}

function serverSettingsFor(meta) {
  const server = meta && typeof meta.server === 'object' ? meta.server : null;
  if (!server || typeof server.ready !== 'string' || server.ready === '') return null;
  const req = server.request && typeof server.request === 'object' ? server.request : null;
  const body = req ? requestBodyFor(req) : null;
  // A request with no body, such as a GET or a DELETE, is kept without a body field.
  // Headers are optional. A lesson can name request headers, such as If-None-Match, and the runner sends them as written.
  const headers = req?.headers && typeof req.headers === 'object' && !Array.isArray(req.headers) ? { headers: req.headers } : {};
  const request = req?.path ? { method: req.method ?? 'POST', path: req.path, ...(body ? { body } : {}), ...headers } : null;
  return { entry: server.entry && typeof server.entry === 'object' ? server.entry : {}, ready: server.ready, request };
}

// A line a server writes to its error stream that is only a log message, such as uvicorn's "INFO:" or the .NET "info:" lines.
// Flask's startup lines and its request log (with a 1xx to 4xx status) are also normal output. A 5xx request is a real
// server error and stays red, as does any other error-stream line.
const LOG_LINE = /^\s*(INFO|DEBUG|TRACE|info|dbug|trce):|^\s*\* (Serving |Debug mode|Running on)|^Press CTRL\+C|^\s*\S+ - - \[[^\]]*\] "[^"]*" [1-4]\d\d\b/;
function isLogLine(line) {
  return LOG_LINE.test(line);
}

// The command that starts a server for one language. The run folder already holds the project, and the environment is the
// one run.js builds (it carries the Python interpreter from the course's environment).
function serverCommandFor(language, entry, environment) {
  switch (language) {
    case 'csharp':
      return { command: 'dotnet', args: ['run', '--project', 'run.csproj', '--verbosity', 'quiet'] };
    case 'python':
      if (!entry) throw new Error('This step has no Python entry module for its server.');
      return { command: environment.python, args: ['-m', entry] };
    case 'javascript':
      if (!entry) throw new Error('This step has no JavaScript entry file for its server.');
      return { command: 'node', args: [entry] };
    default:
      throw new Error(`The runner cannot start a server for ${language}.`);
  }
}

// Waits until the address answers with any HTTP response, so a server that is still starting is not reported as failed.
// The clock and the fetch are passed in, so the wait can be tested without a real server or real time.
async function waitForReady(url, options = {}) {
  const timeoutMs = options.timeoutMs ?? 20000;
  const intervalMs = options.intervalMs ?? 250;
  const fetchImpl = options.fetchImpl ?? fetch;
  const now = options.now ?? Date.now;
  const sleep = options.sleep ?? ((ms) => new Promise((resolve) => setTimeout(resolve, ms)));
  const deadline = now() + timeoutMs;
  for (;;) {
    try {
      await fetchImpl(url);
      return true;
    } catch {
      // Not listening yet. Try again until the deadline.
    }
    if (now() >= deadline) return false;
    await sleep(intervalMs);
  }
}

module.exports = {
  SKIP_FOLDERS,
  isLogLine,
  listProjectFiles,
  projectFolderFor,
  serverCommandFor,
  serverSettingsFor,
  waitForReady,
};
