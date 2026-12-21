// Remove the status line from the default page, so only this step's controls show.
document.getElementById("status")?.remove();

// Add a button and a place to show the answer.
const button = document.createElement("button");
button.textContent = "Ping";
const answer = document.createElement("p");
document.body.append(button, answer);

// When the button is pressed, ask the host for its ping and show the reply.
button.addEventListener("click", async () => {
  const response = await fetch("/ping");
  answer.textContent = await response.text();
});
