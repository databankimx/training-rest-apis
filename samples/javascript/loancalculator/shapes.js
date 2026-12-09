// The request and response shapes from Chapter 0, step 3.
// JavaScript names are camelCase. The JSON on the wire is PascalCase, so toWire() maps each name.
// A field that is undefined or null is left out of the JSON, which is how a GET response has no RequestId.
import Decimal from 'decimal.js';

export function toWire(object) {
  const wire = {};
  for (const [name, value] of Object.entries(object)) {
    if (value === undefined || value === null) continue;
    const wireName = name.charAt(0).toUpperCase() + name.slice(1);
    wire[wireName] = Decimal.isDecimal(value) ? value.toNumber() : value;
  }
  return wire;
}

export function toJson(object) {
  return JSON.stringify(toWire(object));
}
