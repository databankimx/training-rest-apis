import { calculatePayment } from '../../loancalculator/calculation.js';
import { toJson } from '../../loancalculator/shapes.js';

const request = { requestId: '123ABC', amount: 0, annualRate: 7, termMonths: 0 };
console.log(toJson(calculatePayment(request)));
