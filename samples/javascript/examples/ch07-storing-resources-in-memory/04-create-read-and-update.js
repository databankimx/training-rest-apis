import { QuoteStore } from '../../loancalculator/store.js';

const store = new QuoteStore();
const quote = store.create(10000, 0.06, 12);
console.log(store.get(quote.id).monthlyPayment.toFixed(2));
const updated = store.update(quote.id, 12000, 0.05, 24);
console.log(updated.termMonths, updated.monthlyPayment.toFixed(2));
