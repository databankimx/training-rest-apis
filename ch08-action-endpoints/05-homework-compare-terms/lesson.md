# Homework: Compare Terms

This homework has no grade. Its answer keys are in spoilers, so check your work after you try each part.

## Part 1: Compare three terms

Use the calculation to find the monthly payment for a loan of 10000 at 6 percent, for each of three terms: 12 months, 24 months, and 36 months. Then multiply each payment by its number of months to find the total the customer pays.

Here's the request for 24 months. Change `TermMonths` for the other two terms:

```pwsh
curl.exe -i -X POST http://localhost:5000/calculate-payment -H "Content-Type: application/json" -d '{"Amount":10000,"AnnualRate":0.06,"TermMonths":24}'
```

~~~spoiler
* 12 months: payment 860.66, total 10327.92
* 24 months: payment 443.21, total 10637.04
* 36 months: payment 304.22, total 10951.92

A longer term lowers the payment and raises the total the customer pays.
~~~

## Part 2: Predict before you run

Before you send the 36-month request, predict two things. Is its payment above or below the 24-month payment? Is its total above or below the 24-month total? Explain each answer in one sentence.

~~~spoiler
The payment is below the 24-month payment, and the total is above it. Each extra month spreads the loan over more payments, so each payment is smaller. Interest keeps building for longer, so the total grows.
~~~

## Part 3: Argue the design

Should comparing terms be an action, which answers and keeps nothing, or a resource, where the server saves an option for each term? Argue for one choice. Say what the server keeps under each design.

~~~spoiler
An action fits the comparison. Comparing terms asks a question and gets an answer, and the customer doesn't need the server to keep every option. A saved quote fits once the customer chooses an option to accept, as the lesson Acceptance as a Resource shows. Any answer that uses the questions from the lesson When an Action Fits, and admits what the other design would cost, is a good one.
~~~
