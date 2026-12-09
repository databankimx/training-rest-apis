from loancalculator.validation import validate_terms

for error in validate_terms(0, 7, 0):
    print(error)
