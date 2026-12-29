# Homework: Console Test Harnesses

Each item is a design question. Write your answer first, then open the spoiler.

## Item 1: A pass that proves less than it seems

The harness passes all 12 checks, but a client fails on a route the harness never calls. What is missing from the harness, and how would you find the gap?

~~~spoiler
A check proves only what it sends. The route the client uses has no check, so no failure is reported. Find the gap by listing the routes in the contract and marking the ones the harness calls. Add a check for each route that is missing.
~~~

## Item 2: One behavior per check

A check sends two requests, and reports one FAIL if either one is wrong. Why is that harder to fix than two checks, one for each request?

~~~spoiler
A FAIL that could come from either request makes the learner read the code to find which one is wrong. Separate checks name the exact request and the expected answer, so the FAIL points to the part that needs fixing.
~~~

## Item 3: A staging server

A team wants the harness to run against a staging server, not the local machine. How would you point it there, and what should stay the same in the checks?

~~~spoiler
Set BASE_URL to the staging address, and the harness needs no other change. The expected status codes and the contract checks stay the same, because the contract is the reference. The seed quote Id exists only in the local store, so a check that reads it may fail on staging, and that is a finding, not a reason to weaken the check.
~~~
