# Complete Files for Create a Quote

Copy this file into your project, in place of the one from the earlier step. The host and the page are the ones from Serve the Page.

### `main.js`

```javascript
// Remove the status line from the default page, so only this step's controls show.
document.getElementById("status")?.remove();

// A small form for the loan, and a place to show the answer.
const form = document.createElement("form");
form.innerHTML = `
  <label>Amount <input name="amount" type="number" value="10000"></label>
  <label>Annual rate <input name="rate" type="number" step="0.001" value="0.06"></label>
  <label>Term in months <input name="term" type="number" value="12"></label>
  <button type="submit">Create the quote</button>
`;
const answer = document.createElement("p");
document.body.append(form, answer);

// Shows the status and makes the Location a link to the new quote.
function showCreated(answer, response) {
  const location = response.headers.get("Location");
  answer.replaceChildren(`The host answered ${response.status}. Location: `);
  const link = document.createElement("a");
  link.href = location;
  link.textContent = location;
  answer.append(link);
}

form.addEventListener("submit", async (event) => {
  event.preventDefault();
  const body = {
    RequestId: crypto.randomUUID(),
    Amount: Number(form.amount.value),
    AnnualRate: Number(form.rate.value),
    TermMonths: Number(form.term.value),
  };
  const response = await fetch("/loan-quotes", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body),
  });
  showCreated(answer, response);
});
```
