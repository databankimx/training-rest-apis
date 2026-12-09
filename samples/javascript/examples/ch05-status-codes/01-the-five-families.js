import { describeStatus } from '../../loancalculator/statuses.js';

for (const code of [200, 201, 304, 400, 404, 500]) {
  console.log(describeStatus(code));
}
