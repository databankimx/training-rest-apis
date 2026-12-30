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

// POST /test reads the body and echoes the RequestId back. This version trusts the body completely.
app.post("/test", (req, res) => {
  const body = JSON.parse(req.body);
  res.json({ RequestId: body.RequestId, Success: true, Errors: [] });
});

app.listen(5000, "localhost", () => {
  console.log("Now listening on http://localhost:5000");
});
