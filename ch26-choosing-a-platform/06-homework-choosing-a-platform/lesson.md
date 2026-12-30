# Homework: Choosing a Platform

Each item is a choice question. Write your answer first, then open the spoiler.

## Item 1: A quote store and a function

A team wants to host the calculator as an AWS Lambda function. It also needs the quote store from Storing Resources in Memory, which keeps quotes in memory between calls. Is Lambda a good fit for this service as it stands?

~~~spoiler
Not as it stands. A function keeps no state between calls, so the quotes in memory would be lost or split across copies. The team would need a separate service to hold the quotes, such as a database, and the function would then depend on it. Lambda fits the stateless calculation well, but not the quote store.
~~~

## Item 2: The description

A team must publish a description of its API, and its callers want a page they can read. The team has chosen FastAPI, and then Azure Functions. Which host gives the team a description and a page with the least extra work, and why?

~~~spoiler
FastAPI gives the description and its docs page with the least extra work, because the framework builds them in. Azure Functions does not build a page, so the team would need to write the description and host the page itself. The OpenAPI file for the Lambda host is also published without a page, for the same reason: a single function has no page of its own.
~~~

## Item 3: The same contract

A team moves its API from Express to ASP.NET Core Minimal API. A caller then reports that a loan that failed before now returns a different status code. What should the team check first?

~~~spoiler
The team should check the status codes and the error handling on both hosts, using the same requests. The contract sets the codes, so a change in the code means one host returns a different answer for the same input. Status Codes sets the codes, and the team should compare the two hosts against it.
~~~
