# Deployment Review: Azure Functions

The checks in this chapter call the function directly. A deployed function app adds several parts that the checks don't touch.

## What a deployment adds

* A function app, which holds the function and its settings.
* A host file, which sets the runtime version and the default settings for every function in the app.
* A route for the HTTP trigger, which the platform matches to the function.
* Application settings, which hold values such as connection strings. The code reads them from the environment.
* A package, which carries the function and the shared library to the platform.

## What the in-process checks leave out

* The host. The checks don't start the Azure Functions runtime, so they don't test the trigger that turns HTTP into a request object.
* The route and the method. A check that calls the function directly doesn't test whether `calculate-payment` answers at its URL.
* The settings. The checks don't read application settings, so a missing setting shows up only after a deployment.
* The limits. Timeouts, memory and cold starts appear only when the platform runs the function.

## What to check after a deployment

* Send one valid request and one invalid request to the deployed URL, and check the status codes.
* Read the function's logs for the request.
* Check that the function app is on a supported runtime version.

A saved-style check tests the function's code. A deployment test tests the platform.
