const body = '{"RequestId":"123ABC","Amount":10000,';
try {
  JSON.parse(body);
} catch (error) {
  console.log('400 Bad Request:', error.message);
}
