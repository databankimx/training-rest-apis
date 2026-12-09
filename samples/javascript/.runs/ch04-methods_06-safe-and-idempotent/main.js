import { describeMethod } from '../../loancalculator/methods.js';

for (const method of ['GET', 'POST', 'PUT', 'PATCH', 'DELETE']) {
  console.log(describeMethod(method));
}
