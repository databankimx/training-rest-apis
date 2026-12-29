// Remove the status line from the default page, so only this step's controls show.
document.getElementById("status")?.remove();

// The page was opened from a file, so its address starts with file:. A relative address such as /loan-quotes would
// point at the computer's files, so the calls below use the host's full address.
const host = "http://localhost:5000";

const note = document.createElement("p");
note.textContent = `This page was opened from ${location.protocol}, and it calls the host at ${host}.`;
document.body.append(note);

// A small form for the loan, and a place to show the answer or the errors.
const form = document.createElement("form");
form.innerHTML = `
  <label>Amount <input name="amount" type="number" value="10000"></label>
  <label>Annual rate <input name="rate" type="number" step="0.001" value="0.06"></label>
  <label>Term in months <input name="term" type="number" value="12"></label>
  <button type="submit">Create the quote</button>
`;
const answer = document.createElement("div");
document.body.append(form, answer);

form.addEventListener("submit", async (event) => {
  event.preventDefault();
  const body = {
    RequestId: crypto.randomUUID(),
    Amount: Number(form.amount.value),
    AnnualRate: Number(form.rate.value),
    TermMonths: Number(form.term.value),
  };
  const response = await fetch(`${host}/loan-quotes`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body),
  });
  const text = await response.text();
  answer.replaceChildren();
  if (response.status === 201) {
    // The link opens the quote in the learner's browser, because this page's window stays on its own files.
    const location = new URL(response.headers.get("Location"), host).href;
    answer.textContent = `The host answered ${response.status}. Location: `;
    const link = document.createElement("a");
    link.href = location;
    link.textContent = location;
    answer.append(link);
    return;
  }
  let errors = [`The host answered ${response.status}.`];
  try {
    const parsed = JSON.parse(text);
    if (Array.isArray(parsed.Errors) && parsed.Errors.length > 0) errors = parsed.Errors;
  } catch {
    // The answer was not JSON, so the status line above is all there is to show.
  }
  const list = document.createElement("ul");
  for (const message of errors) {
    const item = document.createElement("li");
    item.textContent = message;
    list.append(item);
  }
  answer.append(list);
});
