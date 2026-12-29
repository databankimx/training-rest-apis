# Homework: AWS Lambda

Each item is a design question. Write your answer first, then open the spoiler.

## Item 1: Where the saved events stop

A team runs the handler's saved-event tests, and they all pass. The function fails in AWS with an error about the body. What could be wrong that the saved events didn't check?

~~~spoiler
The saved event is a copy of what the team expected API Gateway to send. If API Gateway sends the body in a different form, such as base64 with `isBase64Encoded` set to true, the handler reads the wrong text. The saved events would still pass, because they were written with the form the team assumed.
~~~

## Item 2: Why the library goes with the function

The runner makes the shared loan library importable, so the handler imports it from the samples folder. Why does a real deployment also package the library with the function, and what would change if the function imported it from a shared server instead?

~~~spoiler
A deployed function runs on a copy of its own package, with no access to the course folder. It must carry the library with it. A shared server would be another network call, with its own timeouts and failures, and the function would no longer work on its own.
~~~

## Item 3: Where the quotes would live

The quote store from Storing Resources in Memory can't be a dictionary inside a Lambda function. Name two places where the quotes could live so that every invocation sees the same quote, and say what each one costs.

~~~spoiler
A database service, such as a table, keeps the quotes outside the function, so each invocation reads and writes the same data. It costs a network call and a monthly charge. A cache inside the function would be per copy, so it would not show the same quote to every caller. A shared file on disk also fails, because each copy of the function gets its own disk.
~~~
