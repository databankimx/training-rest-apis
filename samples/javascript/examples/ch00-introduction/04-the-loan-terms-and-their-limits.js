import { validateTerms } from '../../loancalculator/validation.js';

for (const error of validateTerms(0, 7, 0)) {
  console.log(error);
}
