import { QuoteStore } from '../../loancalculator/store.js';

const store = new QuoteStore();
const quote = store.create(10000, 0.06, 12);
const rows = store.schedule(quote.id);
console.log(rows[0].Payment.toFixed(2), rows[11].Payment.toFixed(2), rows[11].RemainingBalance.toFixed(2));
