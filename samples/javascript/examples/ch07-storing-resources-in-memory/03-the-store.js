import { QuoteStore } from '../../loancalculator/store.js';

const store = new QuoteStore();
const quote = store.create(10000, 0.06, 12);
console.log(store.get(quote.id).monthlyPayment.toFixed(2));
