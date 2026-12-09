import { calculatePayment } from '../../loancalculator/calculation.js';
import { toJson } from '../../loancalculator/shapes.js';

const request = { requestId: '123ABC', amount: 10000, annualRate: 0.06, termMonths: 12 };
console.log(toJson(calculatePayment(request)));
