from loancalculator.payment import monthly_payment

print(monthly_payment(10000, "0.06", 12))
print(monthly_payment(10000, "0", 12))
print(monthly_payment(250000, "0.045", 360))
