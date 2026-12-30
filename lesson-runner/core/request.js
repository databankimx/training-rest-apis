// Checks the request text from the request editor before it is sent. The text is sent exactly as the learner wrote it,
// so the only job here is to say why a request can't be sent.
const MAX_LENGTH = 20000;

// Returns a message for the learner when the text can't be sent, and null when it can.
function checkRequestText(text) {
  if (typeof text !== "string") return "The request is not text.";
  if (text.length > MAX_LENGTH) return "The request is too long to send.";
  let value;
  try {
    value = JSON.parse(text);
  } catch {
    return "The request must be valid JSON.";
  }
  if (value === null || typeof value !== "object" || Array.isArray(value)) return "The request must be a JSON object.";
  return null;
}

module.exports = { checkRequestText, MAX_LENGTH };
