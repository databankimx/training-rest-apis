# Homework: Compare Two Sets of Terms

Each item is a design problem, and there's no automatic check for it. Write your answer first, then open the spoiler.

## Item 1: Design the action

A customer wants to see how much they'd save each month by taking a shorter term. Design an action that takes two sets of loan terms and returns the difference in monthly payment. Write the address, the method, the body, and the answer. Then say whether it should store anything.

~~~spoiler
Address and method: `POST /compare-payments`. It's an action, because the answer depends only on what was sent and nothing needs to be found again.

Body: two sets of terms, each with an Amount, AnnualRate, and TermMonths, plus a RequestId.

Answer: `200 OK` with both payments and the difference, for example `{"RequestId":"123ABC","Success":true,"Errors":[],"First":860.66,"Second":1266.71,"Difference":406.05}`. The numbers are computed by the same library function.

It stores nothing. If the customer wants to keep the comparison, that's a quote, and it belongs in a resource.
~~~

## Item 2: The bad body

The caller sends `POST /compare-payments` with one set of terms missing its TermMonths. Which status code do you answer, and what goes in the Errors list?

~~~spoiler
`400 Bad Request`, because the body doesn't have the shape the action needs. The Errors list names the missing part, for example `["Second.TermMonths is required."]`. A term that's present but out of range is a rule problem, and that's `422 Unprocessable Entity`, but a missing term is a shape problem.
~~~
