// An HTTP trigger returns a response object. The function sets its status, and its body is a string.
function calculatePaymentAnswer() {
  const answer = { RequestId: "lesson-1", Success: true, Errors: [], MonthlyPayment: 860.66 };
  return {
    status: 200,
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(answer),
  };
}

const response = calculatePaymentAnswer();
console.log("Status:", response.status);
console.log("Content type:", response.headers["Content-Type"]);
console.log("Body:", response.body);
