// Automatic checks for the loan quote stage. The server must already be running on port 5000.
import { test } from "node:test";
import assert from "node:assert/strict";
import { randomUUID } from "node:crypto";

const BASE = "http://localhost:5000";
const CURSOR_START = "00000000-0000-0000-0000-000000000000";

async function call(method, path, body) {
  const response = await fetch(`${BASE}${path}`, {
    method,
    headers: { "Content-Type": "application/json", "X-Client-Id": randomUUID() },
    body: body === undefined ? undefined : JSON.stringify(body),
  });
  const text = await response.text();
  return { status: response.status, answer: text ? JSON.parse(text) : null };
}

async function createQuote(amount = 10000) {
  const { status, answer } = await call("POST", "/loan-quotes", { RequestId: "123ABC", Amount: amount, AnnualRate: 0.06, TermMonths: 12 });
  assert.equal(status, 201);
  return answer.Id;
}

// Walk the whole list with the cursor, so the check doesn't depend on how many quotes exist.
async function allQuotes() {
  const quotes = [];
  let path = `/loan-quotes?after=${CURSOR_START}&pageSize=100`;
  while (path) {
    const { answer } = await call("GET", path);
    quotes.push(...answer.Quotes);
    path = answer.Next;
  }
  return quotes;
}

test("list answers with an array of quotes", async () => {
  const { status, answer } = await call("GET", "/loan-quotes");
  assert.equal(status, 200);
  assert.ok(Array.isArray(answer.Quotes));
});

test("the list holds the accepted quotes", async () => {
  const accepted = (await allQuotes()).filter((quote) => quote.Status === "Accepted");
  assert.ok(accepted.length >= 5);
});

test("an accepted quote shows Accepted in the list", async () => {
  const id = await createQuote();
  assert.equal((await call("POST", `/loan-quotes/${id}/acceptance`)).status, 200);
  const listed = (await allQuotes()).find((quote) => quote.Id === id);
  assert.equal(listed.Status, "Accepted");
});

test("a second accept answers 409", async () => {
  const id = await createQuote();
  assert.equal((await call("POST", `/loan-quotes/${id}/acceptance`)).status, 200);
  assert.equal((await call("POST", `/loan-quotes/${id}/acceptance`)).status, 409);
});

const STATUS_MESSAGE = "Status must be Open or Accepted.";
const TERM_MESSAGE = "TermMonths must be a whole number.";

async function createQuoteWithTerm(term) {
  const { status, answer } = await call("POST", "/loan-quotes", { Amount: 10000, AnnualRate: 0.06, TermMonths: term });
  assert.equal(status, 201);
  return answer.Id;
}

test("status accepted keeps only accepted quotes", async () => {
  const { status, answer } = await call("GET", "/loan-quotes?Status=Accepted&pageSize=100");
  assert.equal(status, 200);
  assert.ok(answer.Quotes.length >= 5);
  assert.ok(answer.Quotes.every((quote) => quote.Status === "Accepted"));
});

test("status open keeps only open quotes", async () => {
  const { answer } = await call("GET", "/loan-quotes?Status=Open&pageSize=100");
  assert.ok(answer.Quotes.length >= 1);
  assert.ok(answer.Quotes.every((quote) => quote.Status === "Open"));
});

test("term filter keeps quotes with that term", async () => {
  const id = await createQuoteWithTerm(37);
  const { answer } = await call("GET", "/loan-quotes?TermMonths=37&pageSize=100");
  assert.ok(answer.Quotes.some((quote) => quote.Id === id));
  assert.ok(answer.Quotes.every((quote) => quote.TermMonths === 37));
});

test("an unknown query name answers 400", async () => {
  const { status, answer } = await call("GET", "/loan-quotes?Color=red");
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, ["Color is not a query name the list takes."]);
});

test("an unknown status answers 400", async () => {
  const { status, answer } = await call("GET", "/loan-quotes?Status=Closed");
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, [STATUS_MESSAGE]);
});

test("a term that is not a number answers 400", async () => {
  const { status, answer } = await call("GET", "/loan-quotes?TermMonths=abc");
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, [TERM_MESSAGE]);
});

const AMOUNT_MIN_MESSAGE_T = "AmountMin must be a number.";
const AMOUNT_MAX_MESSAGE_T = "AmountMax must be a number.";
const RANGE_MESSAGE_T = "AmountMin can't be more than AmountMax.";

async function createQuoteWithAmount(amount) {
  const { status, answer } = await call("POST", "/loan-quotes", { Amount: amount, AnnualRate: 0.06, TermMonths: 12 });
  assert.equal(status, 201);
  return answer.Id;
}

test("a range keeps quotes between the two amounts", async () => {
  const id = await createQuoteWithAmount(77777);
  const { answer } = await call("GET", "/loan-quotes?AmountMin=77000&AmountMax=78000&pageSize=100");
  assert.ok(answer.Quotes.some((quote) => quote.Id === id));
  assert.ok(answer.Quotes.every((quote) => quote.Amount >= 77000 && quote.Amount <= 78000));
});

test("the range includes both ends", async () => {
  const id = await createQuoteWithAmount(77778);
  const { answer } = await call("GET", "/loan-quotes?AmountMin=77778&AmountMax=77778&pageSize=100");
  assert.ok(answer.Quotes.some((quote) => quote.Id === id));
});

test("AmountMin alone keeps quotes at or above it", async () => {
  const { answer } = await call("GET", "/loan-quotes?AmountMin=290000&pageSize=100");
  assert.ok(answer.Quotes.length >= 1);
  assert.ok(answer.Quotes.every((quote) => quote.Amount >= 290000));
});

test("AmountMax alone keeps quotes at or below it", async () => {
  const { answer } = await call("GET", "/loan-quotes?AmountMax=6000&pageSize=100");
  assert.ok(answer.Quotes.length >= 1);
  assert.ok(answer.Quotes.every((quote) => quote.Amount <= 6000));
});

test("a minimum above the maximum answers 400", async () => {
  const { status, answer } = await call("GET", "/loan-quotes?AmountMin=250000&AmountMax=100000");
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, [RANGE_MESSAGE_T]);
});

test("an amount that is not a number answers 400", async () => {
  const { status, answer } = await call("GET", "/loan-quotes?AmountMin=abc");
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, [AMOUNT_MIN_MESSAGE_T]);
});

// Follow Next from the first address until it ends, and return every quote seen and the TotalCount.
async function walkAll(path) {
  const quotes = [];
  let total = null;
  while (path) {
    const { answer } = await call("GET", path);
    if (total === null) total = answer.TotalCount;
    quotes.push(...answer.Quotes);
    path = answer.Next;
  }
  return { quotes, total };
}

test("next keeps the filter", async () => {
  const { answer } = await call("GET", "/loan-quotes?Status=Accepted&pageSize=2");
  assert.equal(answer.Next, "/loan-quotes?Status=Accepted&page=2&pageSize=2");
});

test("following next with a filter visits only matches", async () => {
  const { quotes, total } = await walkAll("/loan-quotes?Status=Accepted&pageSize=2");
  assert.ok(quotes.every((quote) => quote.Status === "Accepted"));
  assert.equal(quotes.length, total);
  assert.equal(new Set(quotes.map((quote) => quote.Id)).size, total);
});

test("a page holds only matching quotes", async () => {
  const { answer } = await call("GET", "/loan-quotes?Status=Open&pageSize=3");
  assert.equal(answer.Quotes.length, 3);
  assert.ok(answer.Quotes.every((quote) => quote.Status === "Open"));
});

test("filter, sort, and paging work together", async () => {
  const { answer } = await call("GET", "/loan-quotes?Status=Open&sort=-Amount&pageSize=2");
  const amounts = answer.Quotes.map((quote) => quote.Amount);
  assert.ok(answer.Quotes.every((quote) => quote.Status === "Open"));
  assert.deepEqual(amounts, [...amounts].sort((a, b) => b - a));
  assert.equal(answer.Next, "/loan-quotes?Status=Open&sort=-Amount&page=2&pageSize=2");
});

test("a cursor keeps the filter", async () => {
  const { answer } = await call("GET", `/loan-quotes?after=${CURSOR_START}&Status=Accepted&pageSize=2`);
  assert.ok(answer.Quotes.every((quote) => quote.Status === "Accepted"));
  assert.ok(answer.Next.startsWith("/loan-quotes?Status=Accepted&after="));
});

test("every filter must match", async () => {
  const { answer } = await call("GET", "/loan-quotes?Status=Accepted&TermMonths=12&pageSize=100");
  assert.ok(answer.Quotes.every((quote) => quote.Status === "Accepted" && quote.TermMonths === 12));
});

test("fields keeps only the named fields and id", async () => {
  const { answer } = await call("GET", "/loan-quotes?fields=Amount,Status&pageSize=5");
  assert.ok(answer.Quotes.length > 0);
  for (const quote of answer.Quotes) assert.deepEqual(Object.keys(quote).sort((a, b) => a.localeCompare(b)), ["Amount", "Id", "Status"]);
});

test("fields always includes id", async () => {
  const { answer } = await call("GET", "/loan-quotes?fields=Status&pageSize=5");
  for (const quote of answer.Quotes) assert.deepEqual(Object.keys(quote).sort((a, b) => a.localeCompare(b)), ["Id", "Status"]);
});

test("without fields every field shows", async () => {
  const { answer } = await call("GET", "/loan-quotes?pageSize=5");
  for (const quote of answer.Quotes) {
    assert.deepEqual(Object.keys(quote).sort((a, b) => a.localeCompare(b)), ["Amount", "AnnualRate", "Id", "MonthlyPayment", "Status", "TermMonths", "TotalPaid"]);
  }
});

test("next keeps the fields", async () => {
  const { answer } = await call("GET", "/loan-quotes?fields=Amount&pageSize=2");
  assert.equal(answer.Next, "/loan-quotes?fields=Amount&page=2&pageSize=2");
});

test("an unknown field answers 400", async () => {
  const { status, answer } = await call("GET", "/loan-quotes?fields=Nickname");
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, ["Nickname is not a field a quote has."]);
});

test("a blank fields answers 400", async () => {
  const { status, answer } = await call("GET", "/loan-quotes?fields=");
  assert.equal(status, 400);
  assert.deepEqual(answer.Errors, ["fields must name at least one field."]);
});

// Send one request and return the status, the headers, and the body text.
async function raw(method, path, headers = {}) {
  const response = await fetch(`${BASE}${path}`, { method, headers });
  return { status: response.status, headers: response.headers, text: await response.text() };
}

async function makeQuote(amount = 10000) {
  const { answer } = await call("POST", "/loan-quotes", { Amount: amount, AnnualRate: 0.06, TermMonths: 12 });
  return answer.Id;
}

test("a quote answer says how long to keep it", async () => {
  const response = await raw("GET", `/loan-quotes/${await makeQuote()}`);
  assert.equal(response.status, 200);
  assert.equal(response.headers.get("Cache-Control"), "max-age=60");
});

test("a list answer says how long to keep it", async () => {
  const response = await raw("GET", "/loan-quotes?pageSize=5");
  assert.equal(response.status, 200);
  assert.equal(response.headers.get("Cache-Control"), "max-age=60");
});

test("a quote has an etag in quotation marks", async () => {
  const response = await raw("GET", `/loan-quotes/${await makeQuote()}`);
  assert.match(response.headers.get("ETag"), /^"[0-9a-f]{16}"$/);
});

test("the same quote gives the same etag twice", async () => {
  const id = await makeQuote();
  const first = await raw("GET", `/loan-quotes/${id}`);
  const second = await raw("GET", `/loan-quotes/${id}`);
  assert.equal(first.headers.get("ETag"), second.headers.get("ETag"));
});

test("an etag changes when the quote changes", async () => {
  const id = await makeQuote();
  const before = await raw("GET", `/loan-quotes/${id}`);
  await call("PUT", `/loan-quotes/${id}`, { Amount: 20000, AnnualRate: 0.06, TermMonths: 12 });
  const after = await raw("GET", `/loan-quotes/${id}`);
  assert.notEqual(before.headers.get("ETag"), after.headers.get("ETag"));
});

test("a matching etag gets 304 with no body", async () => {
  const id = await makeQuote();
  const first = await raw("GET", `/loan-quotes/${id}`);
  const response = await raw("GET", `/loan-quotes/${id}`, { "If-None-Match": first.headers.get("ETag") });
  assert.equal(response.status, 304);
  assert.equal(response.text, "");
});

test("an old etag after a change gets the whole quote", async () => {
  const id = await makeQuote();
  const before = await raw("GET", `/loan-quotes/${id}`);
  await call("PUT", `/loan-quotes/${id}`, { Amount: 20000, AnnualRate: 0.06, TermMonths: 12 });
  const response = await raw("GET", `/loan-quotes/${id}`, { "If-None-Match": before.headers.get("ETag") });
  assert.equal(response.status, 200);
  assert.equal(JSON.parse(response.text).Id, id);
});

test("no If-None-Match gets the whole quote", async () => {
  const id = await makeQuote();
  const response = await raw("GET", `/loan-quotes/${id}`);
  assert.equal(response.status, 200);
  assert.equal(JSON.parse(response.text).Id, id);
});

test("a list has an etag of its own", async () => {
  const response = await raw("GET", "/loan-quotes?pageSize=5");
  assert.equal(response.status, 200);
  assert.match(response.headers.get("ETag"), /^"[0-9a-f]{16}"$/);
});

test("a matching list etag gets 304 with no body", async () => {
  const first = await raw("GET", "/loan-quotes?pageSize=5");
  const response = await raw("GET", "/loan-quotes?pageSize=5", { "If-None-Match": first.headers.get("ETag") });
  assert.equal(response.status, 304);
  assert.equal(response.text, "");
});

test("a list etag changes when the list changes", async () => {
  const before = await raw("GET", "/loan-quotes?pageSize=5");
  await makeQuote();
  const after = await raw("GET", "/loan-quotes?pageSize=5");
  assert.notEqual(before.headers.get("ETag"), after.headers.get("ETag"));
});

test("an accept with the current etag succeeds", async () => {
  const id = await makeQuote();
  const before = await raw("GET", `/loan-quotes/${id}`);
  const response = await raw("POST", `/loan-quotes/${id}/acceptance`, { "If-Match": before.headers.get("ETag") });
  assert.equal(response.status, 200);
});

test("a stale etag gets 412, not 409", async () => {
  const id = await makeQuote();
  const before = await raw("GET", `/loan-quotes/${id}`);
  await raw("POST", `/loan-quotes/${id}/acceptance`);
  const response = await raw("POST", `/loan-quotes/${id}/acceptance`, { "If-Match": before.headers.get("ETag") });
  assert.equal(response.status, 412);
  assert.deepEqual(JSON.parse(response.text).Errors, ["The quote has changed since you last read it."]);
});

test("a second accept without an etag still gets 409", async () => {
  const id = await makeQuote();
  await raw("POST", `/loan-quotes/${id}/acceptance`);
  const response = await raw("POST", `/loan-quotes/${id}/acceptance`);
  assert.equal(response.status, 409);
});

test("an accept answer says no-cache", async () => {
  const id = await makeQuote();
  const response = await raw("POST", `/loan-quotes/${id}/acceptance`);
  assert.equal(response.status, 200);
  assert.equal(response.headers.get("Cache-Control"), "no-cache");
});

// POST a quote, with an Idempotency-Key when one is given. Returns the status, the headers, and the answer.
async function postQuote(body, key, client = randomUUID()) {
  const headers = { "Content-Type": "application/json", "X-Client-Id": client };
  if (key !== undefined) headers["Idempotency-Key"] = key;
  const response = await fetch(`${BASE}/loan-quotes`, { method: "POST", headers, body: JSON.stringify(body) });
  return { status: response.status, headers: response.headers, answer: JSON.parse(await response.text()) };
}

async function countQuotes() {
  const { answer } = await call("GET", "/loan-quotes?pageSize=1");
  return answer.TotalCount;
}

const TERMS = { Amount: 10000, AnnualRate: 0.06, TermMonths: 12 };

test("a retry with the same key creates one quote", async () => {
  const before = await countQuotes();
  const key = randomUUID();
  const first = await postQuote(TERMS, key);
  const second = await postQuote(TERMS, key);
  assert.equal(second.answer.Id, first.answer.Id);
  assert.equal(await countQuotes(), before + 1);
});

test("a retry gets the same status and location", async () => {
  const key = randomUUID();
  const first = await postQuote(TERMS, key);
  const second = await postQuote(TERMS, key);
  assert.equal(first.status, 201);
  assert.equal(second.status, 201);
  assert.equal(second.headers.get("Location"), first.headers.get("Location"));
});

test("posts without a key each create a quote", async () => {
  const before = await countQuotes();
  const first = await postQuote(TERMS);
  const second = await postQuote(TERMS);
  assert.notEqual(first.answer.Id, second.answer.Id);
  assert.equal(await countQuotes(), before + 2);
});

test("a reused key with a different body answers 422", async () => {
  const key = randomUUID();
  const first = await postQuote(TERMS, key);
  const second = await postQuote({ ...TERMS, Amount: 20000 }, key);
  assert.equal(first.status, 201);
  assert.equal(second.status, 422);
});

test("the 422 creates no quote", async () => {
  const key = randomUUID();
  await postQuote(TERMS, key);
  const before = await countQuotes();
  await postQuote({ ...TERMS, Amount: 20000 }, key);
  assert.equal(await countQuotes(), before);
});

test("the original request still replays after a 422", async () => {
  const key = randomUUID();
  const first = await postQuote(TERMS, key);
  await postQuote({ ...TERMS, Amount: 20000 }, key);
  const again = await postQuote(TERMS, key);
  assert.equal(again.status, 201);
  assert.equal(again.answer.Id, first.answer.Id);
});

test("a client over the limit gets 429 with Retry-After", async () => {
  const client = randomUUID();
  const results = [];
  for (let i = 0; i < 21; i++) results.push(await postQuote(TERMS, undefined, client));
  const last = results[20];
  assert.equal(last.status, 429);
  assert.ok(Number(last.headers.get("Retry-After")) >= 1);
});

test("another client is not held back by the first", async () => {
  const client = randomUUID();
  for (let i = 0; i < 21; i++) await postQuote(TERMS, undefined, client);
  const other = await postQuote(TERMS, undefined, randomUUID());
  assert.equal(other.status, 201);
});

test("a replayed create does not use up the limit", async () => {
  const client = randomUUID();
  const key = randomUUID();
  const first = await postQuote(TERMS, key, client);
  for (let i = 0; i < 19; i++) await postQuote(TERMS, undefined, client);
  const again = await postQuote(TERMS, key, client);
  assert.equal(again.status, 201);
  assert.equal(again.answer.Id, first.answer.Id);
});

// POST an accept with optional Idempotency-Key and If-Match headers. Returns the status, the headers, and the answer.
async function acceptWith(quoteId, key, ifMatch) {
  const headers = { "X-Client-Id": randomUUID() };
  if (key !== undefined) headers["Idempotency-Key"] = key;
  if (ifMatch !== undefined) headers["If-Match"] = ifMatch;
  const response = await fetch(`${BASE}/loan-quotes/${quoteId}/acceptance`, { method: "POST", headers });
  return { status: response.status, headers: response.headers, answer: JSON.parse(await response.text()) };
}

async function etagOf(quoteId) {
  const response = await fetch(`${BASE}/loan-quotes/${quoteId}`);
  return response.headers.get("ETag");
}

test("a retry of an accept gets the original 200", async () => {
  const quoteId = await makeQuote();
  const key = randomUUID();
  const first = await acceptWith(quoteId, key);
  const second = await acceptWith(quoteId, key);
  assert.equal(first.status, 200);
  assert.equal(second.status, 200);
  assert.deepEqual(second.answer, first.answer);
  assert.equal(second.headers.get("Cache-Control"), "no-cache");
});

test("a plain accept after a keyed accept still answers 409", async () => {
  const quoteId = await makeQuote();
  const key = randomUUID();
  await acceptWith(quoteId, key);
  const plain = await acceptWith(quoteId);
  const retry = await acceptWith(quoteId, key);
  assert.equal(plain.status, 409);
  assert.equal(retry.status, 200);
});

test("a retry with a stale etag still gets the original 200", async () => {
  const quoteId = await makeQuote();
  const oldTag = await etagOf(quoteId);
  const key = randomUUID();
  const first = await acceptWith(quoteId, key, oldTag);
  const retry = await acceptWith(quoteId, key, oldTag);
  assert.equal(first.status, 200);
  assert.equal(retry.status, 200);
});

test("the version one list answers the quotes", async () => {
  const { status, answer } = await call("GET", "/v1/loan-quotes?pageSize=1");
  assert.equal(status, 200);
  assert.ok(Array.isArray(answer.Quotes));
});

test("a quote made under version two is read under version one", async () => {
  const created = await call("POST", "/v2/loan-quotes", { Amount: 10000, AnnualRate: 0.06, TermMonths: 12 });
  assert.equal(created.status, 201);
  const read = await call("GET", `/v1/loan-quotes/${created.answer.Id}`);
  assert.equal(read.status, 200);
  assert.equal(read.answer.Id, created.answer.Id);
});

test("both doors give the same quote", async () => {
  const quoteId = await makeQuote();
  const throughV1 = await call("GET", `/v1/loan-quotes/${quoteId}`);
  const plain = await call("GET", `/loan-quotes/${quoteId}`);
  assert.deepEqual(throughV1.answer, plain.answer);
});

// GET a path with extra headers. Returns the status, the headers, and the answer.
async function getWithHeaders(path, headers) {
  const response = await fetch(`${BASE}${path}`, { headers });
  return { status: response.status, headers: response.headers, answer: JSON.parse(await response.text()) };
}

test("a header picks version two for a quote read", async () => {
  const quoteId = await makeQuote();
  const result = await getWithHeaders(`/loan-quotes/${quoteId}`, { "API-Version": "2" });
  assert.equal(result.status, 200);
  assert.equal(result.answer.Id, quoteId);
});

test("the answer says it depends on the header", async () => {
  const quoteId = await makeQuote();
  const result = await getWithHeaders(`/loan-quotes/${quoteId}`, { "API-Version": "2" });
  assert.equal(result.headers.get("Vary"), "API-Version");
});

test("a version in the address wins over the header", async () => {
  const quoteId = await makeQuote();
  const result = await getWithHeaders(`/v1/loan-quotes/${quoteId}`, { "API-Version": "2" });
  assert.equal(result.status, 200);
  assert.equal(result.answer.Id, quoteId);
});

test("every quote has a total paid", async () => {
  const quoteId = await makeQuote();
  const { answer } = await call("GET", `/loan-quotes/${quoteId}`);
  assert.ok("TotalPaid" in answer);
});

test("total paid is the payment times the months", async () => {
  const quoteId = await makeQuote();
  const { answer } = await call("GET", `/loan-quotes/${quoteId}`);
  assert.equal(answer.TotalPaid, Number((answer.MonthlyPayment * answer.TermMonths).toFixed(2)));
});

test("fields can name total paid", async () => {
  const { status, answer } = await call("GET", "/loan-quotes?fields=TotalPaid&pageSize=1");
  assert.equal(status, 200);
  assert.deepEqual(Object.keys(answer.Quotes[0]).sort((a, b) => a.localeCompare(b)), ["Id", "TotalPaid"]);
});

test("version two names the payment PaymentAmount", async () => {
  const quoteId = await makeQuote();
  const { answer } = await call("GET", `/v2/loan-quotes/${quoteId}`);
  assert.ok("PaymentAmount" in answer);
  assert.ok(!("MonthlyPayment" in answer));
});

test("version one keeps the payment name", async () => {
  const quoteId = await makeQuote();
  const { answer } = await call("GET", `/v1/loan-quotes/${quoteId}`);
  assert.ok("MonthlyPayment" in answer);
  assert.ok(!("PaymentAmount" in answer));
});

test("version two fields use its own names", async () => {
  const named = await call("GET", "/v2/loan-quotes?fields=PaymentAmount&pageSize=1");
  assert.equal(named.status, 200);
  assert.deepEqual(Object.keys(named.answer.Quotes[0]).sort((a, b) => a.localeCompare(b)), ["Id", "PaymentAmount"]);
  const old = await call("GET", "/v2/loan-quotes?fields=MonthlyPayment&pageSize=1");
  assert.equal(old.status, 400);
});

test("the two versions have different etags for one quote", async () => {
  const quoteId = await makeQuote();
  const one = await getWithHeaders(`/v1/loan-quotes/${quoteId}`, {});
  const two = await getWithHeaders(`/v2/loan-quotes/${quoteId}`, {});
  assert.notEqual(one.headers.get("ETag"), two.headers.get("ETag"));
});

test("an unknown version in the address answers 404 and names the versions", async () => {
  const { status, answer } = await call("GET", "/v3/loan-quotes");
  assert.equal(status, 404);
  assert.ok(answer.Errors[0].includes("v1") && answer.Errors[0].includes("v2"));
});

test("an unknown header value answers 400", async () => {
  const result = await getWithHeaders("/loan-quotes", { "API-Version": "9" });
  assert.equal(result.status, 400);
  assert.deepEqual(result.answer.Errors, ["API-Version must be 1 or 2."]);
});

test("a version in the address wins over a bad header", async () => {
  const quoteId = await makeQuote();
  const result = await getWithHeaders(`/v1/loan-quotes/${quoteId}`, { "API-Version": "9" });
  assert.equal(result.status, 200);
  assert.equal(result.answer.Id, quoteId);
});

test("patch changes only the terms it names", async () => {
  const quoteId = await makeQuote();
  const { status, answer } = await call("PATCH", `/loan-quotes/${quoteId}`, { Amount: 5000 });
  assert.equal(status, 200);
  assert.equal(answer.Amount, 5000);
  assert.equal(answer.TermMonths, 12);
});

test("patch on an accepted quote answers 409", async () => {
  const quoteId = await makeQuote();
  await call("POST", `/loan-quotes/${quoteId}/acceptance`);
  const { status } = await call("PATCH", `/loan-quotes/${quoteId}`, { Amount: 5000 });
  assert.equal(status, 409);
});

test("the acceptance read is 404 until the quote is accepted", async () => {
  const quoteId = await makeQuote();
  assert.equal((await call("GET", `/loan-quotes/${quoteId}/acceptance`)).status, 404);
  await call("POST", `/loan-quotes/${quoteId}/acceptance`);
  const { status, answer } = await call("GET", `/loan-quotes/${quoteId}/acceptance`);
  assert.equal(status, 200);
  assert.equal(answer.QuoteId, quoteId);
  assert.ok(answer.AcceptedAt.endsWith("Z"));
});

test("the description is served at openapi.json", async () => {
  const { status, answer } = await openapi();
  assert.equal(status, 200);
  assert.ok("/v1/loan-quotes/{quoteId}" in answer.paths);
});

test("the read-one route is described with its two codes", async () => {
  const { answer } = await openapi();
  const codes = Object.keys(answer.paths["/v1/loan-quotes/{quoteId}"].get.responses);
  assert.ok(codes.includes("200") && codes.includes("404"));
});

test("the docs page is html with swagger ui", async () => {
  const response = await fetch(`${BASE}/docs`);
  assert.equal(response.status, 200);
  assert.ok((await response.text()).toLowerCase().includes("swagger"));
});

test("the docs page answers with a trailing slash", async () => {
  const response = await fetch(`${BASE}/docs/`);
  assert.equal(response.status, 200);
});

const SEED_QUOTE = "7c9e6679-7425-40de-944b-e07fc1f90ae7";

test("the read-one answer has an example", async () => {
  const { answer } = await openapi();
  assert.ok("example" in answer.paths["/v1/loan-quotes/{quoteId}"].get.responses["200"].content["application/json"]);
});

test("the create route has a request example", async () => {
  const { answer } = await openapi();
  assert.equal(answer.paths["/v1/loan-quotes"].post.requestBody.content["application/json"].example.Amount, 10000);
});

test("the read-one example fields are in the real answer", async () => {
  const { answer: document } = await openapi();
  const example = document.paths["/v1/loan-quotes/{quoteId}"].get.responses["200"].content["application/json"].example;
  const { answer } = await call("GET", `/loan-quotes/${SEED_QUOTE}`);
  for (const key of Object.keys(example)) assert.ok(key in answer, key);
});

test("the create example gets 201", async () => {
  const { answer: document } = await openapi();
  const example = document.paths["/v1/loan-quotes"].post.requestBody.content["application/json"].example;
  const { status } = await call("POST", "/loan-quotes", example);
  assert.equal(status, 201);
});

test("documented read-one codes match the real answers", async () => {
  const { answer: document } = await openapi();
  const documented = Object.keys(document.paths["/v1/loan-quotes/{quoteId}"].get.responses);
  const seen = new Set([
    String((await call("GET", `/loan-quotes/${SEED_QUOTE}`)).status),
    String((await call("GET", "/loan-quotes/00000000-0000-4000-8000-0000000000ff")).status),
  ]);
  assert.deepEqual([...seen].sort((a, b) => a.localeCompare(b)), ["200", "404"]);
  for (const code of seen) assert.ok(documented.includes(code));
});

test("documented create codes match the real answers", async () => {
  const { answer: document } = await openapi();
  const documented = Object.keys(document.paths["/v1/loan-quotes"].post.responses);
  const { status } = await call("POST", "/loan-quotes", { RequestId: "check" });
  assert.equal(status, 400);
  assert.ok(documented.includes("201") && documented.includes("400"));
});

test("the core routes are in the description", async () => {
  const { answer } = await openapi();
  for (const path of ["/", "/ping", "/test", "/test/{requestId}", "/calculate-payment"]) {
    assert.ok(path in answer.paths, path);
  }
});

test("a test request without a RequestId is 400", async () => {
  const { status } = await call("POST", "/test", { Amount: 1 });
  assert.equal(status, 400);
});

test("a plain text body is 415", async () => {
  const response = await fetch(`${BASE}/test`, { method: "POST", headers: { "Content-Type": "text/plain" }, body: "hello" });
  assert.equal(response.status, 415);
});

test("the calculate example gives the documented payment", async () => {
  const { answer: document } = await openapi();
  const example = document.paths["/calculate-payment"].post.requestBody.content["application/json"].example;
  const { status, answer } = await call("POST", "/calculate-payment", example);
  assert.equal(status, 200);
  assert.equal(answer.MonthlyPayment, 860.66);
});

async function request(method, path, body, headers = {}) {
  const init = { method, headers: { "X-Client-Id": randomUUID(), ...headers } };
  if (body !== undefined) {
    init.headers["Content-Type"] = "application/json";
    init.body = JSON.stringify(body);
  }
  const response = await fetch(`${BASE}${path}`, init);
  const text = await response.text();
  return { status: response.status, headers: response.headers, answer: text ? JSON.parse(text) : null };
}

test("the quote routes are described for both versions", async () => {
  const { answer } = await openapi();
  for (const path of ["/v1/loan-quotes", "/v2/loan-quotes", "/v1/loan-quotes/{quoteId}", "/v2/loan-quotes/{quoteId}/acceptance"]) {
    assert.ok(path in answer.paths, path);
  }
});

test("the unversioned quote paths are not described", async () => {
  const { answer } = await openapi();
  assert.ok(!("/loan-quotes" in answer.paths));
});

test("version two examples use PaymentAmount", async () => {
  const { answer } = await openapi();
  const example = answer.paths["/v2/loan-quotes/{quoteId}"].get.responses["200"].content["application/json"].example;
  assert.ok("PaymentAmount" in example);
  assert.ok(!("MonthlyPayment" in example));
});

test("version one examples keep MonthlyPayment", async () => {
  const { answer } = await openapi();
  const example = answer.paths["/v1/loan-quotes/{quoteId}"].get.responses["200"].content["application/json"].example;
  assert.ok("MonthlyPayment" in example);
});

test("the read answer documents its headers", async () => {
  const { answer } = await openapi();
  const headers = answer.paths["/v1/loan-quotes/{quoteId}"].get.responses["200"].headers;
  for (const name of ["ETag", "Cache-Control", "Vary"]) assert.ok(name in headers, name);
  const quoteId = await makeQuote();
  const real = await request("GET", `/loan-quotes/${quoteId}`);
  for (const name of ["ETag", "Cache-Control", "Vary"]) assert.ok(real.headers.get(name), name);
});

test("the documented 304 is real", async () => {
  const quoteId = await makeQuote();
  const first = await request("GET", `/loan-quotes/${quoteId}`);
  const again = await request("GET", `/loan-quotes/${quoteId}`, undefined, { "If-None-Match": first.headers.get("ETag") });
  assert.equal(again.status, 304);
});

test("the documented 409 is real", async () => {
  const quoteId = await makeQuote();
  await call("POST", `/loan-quotes/${quoteId}/acceptance`);
  const { status } = await call("PUT", `/loan-quotes/${quoteId}`, { RequestId: "t", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 });
  assert.equal(status, 409);
});

test("the documented 412 is real", async () => {
  const quoteId = await makeQuote();
  const { status } = await request("POST", `/loan-quotes/${quoteId}/acceptance`, { RequestId: "t" }, { "If-Match": '"0000000000000000"' });
  assert.equal(status, 412);
});

test("the documented 422 is real", async () => {
  const key = randomUUID();
  const first = { RequestId: "t", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 };
  assert.equal((await request("POST", "/loan-quotes", first, { "Idempotency-Key": key })).status, 201);
  const { status } = await request("POST", "/loan-quotes", { ...first, Amount: 5000 }, { "Idempotency-Key": key });
  assert.equal(status, 422);
});

test("the documented 429 is real", async () => {
  const client = { "X-Client-Id": randomUUID() };
  const body = { RequestId: "t", Amount: 10000, AnnualRate: 0.06, TermMonths: 12 };
  const statuses = [];
  for (let i = 0; i < 25; i++) statuses.push((await request("POST", "/loan-quotes", body, client)).status);
  assert.ok(statuses.includes(429));
});

test("the documented 204 is real", async () => {
  const quoteId = await makeQuote();
  const { status } = await request("DELETE", `/loan-quotes/${quoteId}`);
  assert.equal(status, 204);
});

// The description has $ref pointers to shared parts. The tests read the resolved description, as a tool that draws the page would.
function resolveRefs(node, root) {
  if (Array.isArray(node)) return node.map((item) => resolveRefs(item, root));
  if (node === null || typeof node !== "object") return node;
  if (typeof node.$ref === "string") {
    const target = node.$ref.replace(/^#\//, "").split("/").reduce((obj, key) => obj[key], root);
    return resolveRefs(target, root);
  }
  return Object.fromEntries(Object.entries(node).map(([key, value]) => [key, resolveRefs(value, root)]));
}

async function openapi() {
  const result = await call("GET", "/openapi.json");
  return { status: result.status, answer: resolveRefs(result.answer, result.answer) };
}
