# Deployment Review: AWS Lambda

This step doesn't deploy anything. It describes what a real deployment would add to the handler you tested. The saved-event tests ran the handler directly, so they skipped the parts that AWS provides.

* **The API Gateway route.** A route such as `POST /calculate-payment` sends matching requests to the function. The route, its method, and its stage decide which requests reach the handler. The `path` in your event is only a copy of what API Gateway set.
* **The function's settings.** The function needs a handler name, a runtime (for example Python 3.12 or .NET 10), a memory size, and a timeout. A slow calculation with a small timeout fails before it returns.
* **The package.** Python and JavaScript upload the source with its library. C# uses a published build, which contains the library and the Amazon packages.
* **The role.** The function runs with an IAM role. The role says which AWS services the function may use. A calculation that uses no other service needs only the basic logging permission.
* **Cold starts.** A new copy of the function takes longer to start. The first request after a quiet period can be slower than the rest.
* **Limits.** The platform caps the size of a request and a response. A calculation of a few numbers is far below the limit.

What the saved-event tests leave out:

* They don't check how API Gateway parses the request, so a header or a stage name can still be wrong.
* They don't measure the timeout or the memory.
* They don't test the role. A function that calls a service it isn't allowed to call fails only in AWS.

A real team would also test the deployed route once it's live, with the same requests the saved events hold.
