# Serverless: AWS Lambda Behind API Gateway

Chapters 16 to 20 ran the loan calculator as a server that stays running. A serverless platform works differently. Each request runs one function, the function returns an answer, and nothing stays in memory for the next request.

This chapter moves the calculation action from The Calculation as an Action into an AWS Lambda function. A Lambda function is called an invocation for each request, and API Gateway is the front door that turns an HTTP request into the function's input.

The chapter teaches three things:

* Why the stateful resource design from Storing Resources in Memory doesn't fit a function that starts and stops.
* What a Lambda invocation receives and what it returns.
* How to test a handler with a saved event, without an AWS account.

You won't need an AWS account, and no sample calls AWS. Each sample calls the handler directly with a saved API Gateway event, the same kind of event that API Gateway would send, and prints the response the handler returns.

The saved events live in `samples\events` at the top of the course. The handler in each step copies the event's content into its own file, so the runner can run the step on its own.

Scope: this chapter covers only the calculation action from The Calculation as an Action. The quote store, with its create, read and accept steps, needs state that a function can't keep between calls. That design could be covered in a later chapter, for example with a database service, but this chapter doesn't do it.

The C# samples target .NET 10. The Python and JavaScript samples need no package beyond the shared loan library.
