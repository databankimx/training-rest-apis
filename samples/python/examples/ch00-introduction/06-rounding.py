from decimal import Decimal
from loancalculator.payment import round_to_cents

print(round_to_cents(Decimal("0.125")))             # 0.13: half away from zero
print(round_to_cents(Decimal("1.005")))             # 1.01: Decimal keeps 1.005 exact
