// The reference server for the loan calculator in JavaScript, built on Express.
// Start it from your project folder with `node server.js`.
import express from "express";

const app = express();
app.disable("x-powered-by");

// GET / answers with a short hint, so a browser has something to show.
app.get("/", (req, res) => {
  res.type("text/plain").send("Loan Calculator reference server. Try GET /ping.");
});

// GET /ping answers with the current time and the words "online".
app.get("/ping", (req, res) => {
  const stamp = new Date().toISOString().replace(/\.\d{3}Z$/, "Z");
  res.type("text/plain").send(`${stamp} - Loan Calculator is online`);
});

app.listen(5000, "localhost", () => {
  console.log("Now listening on http://localhost:5000");
});
