import { monthlyPayment } from '../../loancalculator/payment.js';

console.log(monthlyPayment(10000, '0.06', 12).toFixed(2));
console.log(monthlyPayment(10000, '0', 12).toFixed(2));
console.log(monthlyPayment(250000, '0.045', 360).toFixed(2));
