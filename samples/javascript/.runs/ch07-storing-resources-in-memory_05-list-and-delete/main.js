import { QuoteStore } from '../../loancalculator/store.js';

const store = new QuoteStore();
const first = store.create(10000, 0.06, 12);
store.create(12000, 0.05, 24);
console.log(store.listAll().length);
store.delete(first.id);
console.log(store.get(first.id) === null, store.listAll().length);
