# Kebab-Case URLs

Every URL segment in this tutorial is lowercase, and words are separated by hyphens. This style is called kebab-case, because the hyphens look like the skewers through a kebab.

* Correct: `/loan-quotes`, `/calculate-payment`
* Not used: `/LoanQuotes`, `/loan_quotes`, `/loanQuotes`, `/loan-quotes.json`

There are three reasons for this choice.

First, the URL standard leaves path case to the server, and most servers treat `/Loan-Quotes` and `/loan-quotes` as different addresses. Lowercase means there's one spelling to remember.

Second, hyphens read well in a URL. An underscore is easy to lose under an underlined link, and capital letters in the middle of a word look like a mistake.

Third, the rule is the same on every platform. Each framework routes a path to a function, and the path has the same spelling in C#, Python, and JavaScript.

The rule applies to URLs only. The code in each language follows its own naming standard, and the JSON on the wire uses PascalCase, as Chapter 0 shows. A Python function named `calculate_payment` is still `/calculate-payment` in the URL.

Leave out file extensions. `/loan-quotes.json` tells the server what the body looks like, but the `Content-Type` header already does that job. Chapter 1 covered the header.
