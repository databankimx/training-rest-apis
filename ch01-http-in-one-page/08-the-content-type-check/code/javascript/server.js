// The reference server for the loan calculator in JavaScript, built on Express.
// Start it from your project folder with `node server.js`.
import express from "express";

const app = express();
app.disable("x-powered-by");

// Read every body as text. JSON.parse turns the text into an object when we need it.
app.use(express.text({ type: () => true, limit: "1mb" }));

app.get("/", (req, res) => {
  res.type("text/plain").send("Loan Calculator reference server. Try GET /ping.");
});

app.get("/ping", (req, res) => {
  const stamp = new Date().toISOString().replace(/\.\d{3}Z$/, "Z");
  res.type("text/plain").send(`${stamp} - Loan Calculator is online`);
});

// POST /test checks the header, then the body, then RequestId before it uses them.
app.post("/test", (req, res) => {
  if (!req.is("application/json")) {
    return res.status(415).json({ Success: false, Errors: ["The Content-Type must be application/json."] });
  }
  let body;
  try {
    body = JSON.parse(req.body);
  } catch {
    return res.status(400).json({ Success: false, Errors: ["The body must be valid JSON."] });
  }
  if (body === null || typeof body !== "object" || Array.isArray(body)) {
    return res.status(400).json({ Success: false, Errors: ["The body must be a JSON object."] });
  }
  const requestId = body.RequestId;
  if (typeof requestId !== "string" || requestId.trim() === "") {
    return res.status(400).json({ Success: false, Errors: ["RequestId is required."] });
  }
  res.json({ RequestId: requestId, Success: true, Errors: [] });
});

app.listen(5000, "localhost", () => {
  console.log("Now listening on http://localhost:5000");
});
