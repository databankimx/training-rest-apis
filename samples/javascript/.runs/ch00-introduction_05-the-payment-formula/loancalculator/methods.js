// The HTTP methods and their safe and idempotent rules (Chapter 4).
const SAFE_AND_IDEMPOTENT = {
  GET: [true, true],
  POST: [false, false],
  PUT: [false, true],
  PATCH: [false, false],
  DELETE: [false, true],
};

export function describeMethod(method) {
  const [safe, idempotent] = SAFE_AND_IDEMPOTENT[method];
  const properties = [];
  if (safe) properties.push('safe');
  if (idempotent) properties.push('idempotent');
  return `${method}: ${properties.length > 0 ? properties.join(', ') : 'neither safe nor idempotent'}`;
}
