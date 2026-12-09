from loancalculator.statuses import describe_status

for code in [200, 201, 304, 400, 404, 500]:
    print(describe_status(code))
