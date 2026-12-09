from loancalculator.methods import describe_method

for method in ["GET", "POST", "PUT", "PATCH", "DELETE"]:
    print(describe_method(method))
