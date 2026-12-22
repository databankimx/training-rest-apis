# Testing with a Built Request

This step runs five checks on the function. Each check builds a request in code, calls the function, and compares the result with what it should be.

* A valid request returns 200.
* A valid request returns the monthly payment, 860.66.
* The request id is echoed in the answer.
* A negative amount returns 422.
* A body that isn't JSON returns 400.

Each check prints `PASS` or `FAIL`, and the step ends with a count. The checks call the function directly, so they test the function's code and the shared library. They don't test the host, the route, or the settings of a deployed function app. Chapter 20's deployment review covers those.

The C# checks call the answer logic with the body text. They don't build a request object, for the same reason as in step 02. The Python and JavaScript checks call the function itself.

The step has the same function as step 04, so you can run it on its own.

The complete files are in the "Complete files" sub-lesson below.
