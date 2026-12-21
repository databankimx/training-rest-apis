# Complete Files for Read One Quote

Copy this file into your project, in place of the one from the earlier step. The host and the page are the ones from Serve the Page.

### `main.js`

```javascript
// Remove the status line from the default page, so only this step's controls show.
document.getElementById("status")?.remove();

// Add a button and a place to show the quote.
const button = document.createElement("button");
button.textContent = "Read the seed quote";
const answer = document.createElement("p");
document.body.append(button, answer);

const seedId = "7c9e6679-7425-40de-944b-e07fc1f90ae7";

button.addEventListener("click", async () => {
  const response = await fetch(`/loan-quotes/${seedId}`);
  if (response.status !== 200) {
    answer.textContent = `The host answered ${response.status}.`;
    return;
  }
  const quote = await response.json();
  answer.textContent = `Total paid: ${quote.TotalPaid}`;
});
```
