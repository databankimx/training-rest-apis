// The reference server for the loan calculator in JavaScript, built on Express.
// Start it from the ch01-http-in-one-page/samples/javascript folder with `node ch01-reference-server/server.js`.
// It listens on http://localhost:5000, the address the lessons use. Its responses match the C# reference server.
import express from 'express';

const app = express();

// Read every body as text, so the checks below run in the order the specification gives.
app.use(express.text({ type: () => true, limit: '1mb' }));

function isJson(req) {
  return (req.headers['content-type'] ?? '').toLowerCase().startsWith('application/json');
}

function rejected(res, status, requestId, errors) {
  const body = {};
  if (requestId !== null) body.RequestId = requestId;
  body.Success = false;
  body.Errors = errors;
  res.status(status).json(body);
}

app.get('/', (req, res) => {
  res.type('text/plain').send('Loan Calculator reference server. Try GET /ping.');
});

app.get('/ping', (req, res) => {
  const stamp = new Date().toISOString().replace(/\.\d{3}Z$/, 'Z');
  res.type('text/plain').send(`${stamp} - Loan Calculator is online`);
});

app.post('/test', (req, res) => {
  if (!isJson(req)) {
    return rejected(res, 415, null, ['The Content-Type must be application/json.']);
  }
  let body;
  try {
    body = JSON.parse(req.body ?? '');
  } catch {
    return rejected(res, 400, null, ['The body must be valid JSON.']);
  }
  if (body === null || typeof body !== 'object' || Array.isArray(body)) {
    return rejected(res, 400, null, ['The body must be a JSON object.']);
  }
  const requestId = body.RequestId;
  if (typeof requestId !== 'string' || requestId.trim() === '') {
    return rejected(res, 400, null, ['RequestId is required.']);
  }
  res.json({ RequestId: requestId, Success: true, Errors: [] });
});

app.listen(5000, 'localhost', () => {
  console.log('Now listening on http://localhost:5000');
});
