import { roundToCents } from '../../loancalculator/payment.js';

console.log(roundToCents('0.125').toFixed(2));      // 0.13: half away from zero
console.log(roundToCents('1.005').toFixed(2));      // 1.01: decimal.js keeps 1.005 exact
