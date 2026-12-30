# Copy the Shared Library

~~~paths
@all
The loan calculator's math and its validation rules live in one library, and every server in this course uses it. Your server doesn't call the library yet. The endpoints in this chapter only check requests. The calculations start in the chapter Two Designs, One Calculation.

You'll copy the library into your project now, so the code in later chapters matches the course's samples. Copy the files; don't edit them. Your project gets its own copy, and the course's copy stays as the reference.

@csharp
Copy the three files from `samples\csharp\LoanCalculator\`: `Payment.cs`, `Validation.cs`, and `Shapes.cs`. Put them in a new folder named `LoanCalculator` inside your `ReferenceServer` project folder, so you have `ReferenceServer\LoanCalculator\Payment.cs` and the other two.

Don't copy `LoanCalculator.csproj`, `bin`, or `obj`. Your project already has its own project file, and the build folders appear on your machine when you build.

Each file starts with `namespace LoanCalculator;`. The controllers in the lessons that follow use that namespace, so the files need no changes. A new C# project compiles every `.cs` file in its folder, so there's nothing to add by hand. Build the solution again, and expect `Build succeeded`.

@python
Copy the `loancalculator` folder from `samples\python\loancalculator` into the root of your project folder, beside `ch01_reference_server`. Skip `__pycache__`, which Python makes on its own.

Check the copy from the project folder with a short calculation. The answer should be `860.66`, the same value as the worked example in The Payment Formula:

```pwsh
python -c "from loancalculator.payment import monthly_payment; print(monthly_payment(10000, 0.06, 12))"
```

@javascript
Copy the `loancalculator` folder from `samples\javascript\loancalculator` into your project folder, so you have `loancalculator\payment.js` and `loancalculator\validation.js` beside `package.json`. The library calculates with decimal.js, so install that package too:

```pwsh
npm install decimal.js@10.6.0
```

Check the copy from the project folder with a short calculation. The answer should be `860.66`, the same value as the worked example in The Payment Formula:

```pwsh
node --input-type=module -e "import { monthlyPayment } from './loancalculator/payment.js'; console.log(monthlyPayment(10000, 0.06, 12).toString())"
```

@all
## Summary

Your project now has the shared library, copied from the course, and it calculates the same results. The next lesson, The Start-Up Code, creates the server that the endpoints run on.
~~~
