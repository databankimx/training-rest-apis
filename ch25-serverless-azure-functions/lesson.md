# Serverless: Azure Functions with HTTP Triggers

The AWS Lambda chapter ran the calculation action as an AWS Lambda function behind API Gateway. Azure Functions follows the same rule: each request runs one function, the function returns an answer, and nothing stays in memory for the next request.

This chapter builds the same calculation action as an Azure function with an HTTP trigger. The trigger is the part that turns an HTTP request into the function's input, and it turns the function's return value back into an HTTP response.

The chapter teaches four things:

* How an Azure function with an HTTP trigger compares with the Lambda design from the AWS Lambda chapter.
* What the trigger hands the function, and what the function hands back.
* How to write the function and check it in process, with requests built in code.
* What a real deployment adds that the in-process checks can't show.

You won't need an Azure account, and no sample calls Azure. Each sample builds a request object in code, calls the function directly, and prints the response.

Scope: this chapter covers only the calculation action from Chapter 8, the same as the AWS Lambda chapter. The quote store needs state that a function can't keep between calls, so it isn't covered here.

The Python samples use the `azure-functions` package, which is already listed in the course's root `requirements.txt`. The JavaScript samples use `@azure/functions` version 4.17.1, which is listed in `samples/javascript/package.json`. The C# samples use the isolated worker: `Microsoft.Azure.Functions.Worker` 2.52.0 and `Microsoft.Azure.Functions.Worker.Extensions.Http` 3.3.0.
