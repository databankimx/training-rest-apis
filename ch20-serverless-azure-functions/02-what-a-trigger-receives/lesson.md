# What a Trigger Receives

An HTTP trigger hands the function a request object. The object holds the method, the URL, the headers, and the body. The body is raw bytes in Python and a string in JavaScript, so the function has to read it and parse it.

This step builds that request object in code. Nothing is sent over the network. The step builds the request the way the trigger would, then reads each part.

* The method is `POST`, because the calculation action takes its terms in a body.
* The URL ends in `/api/calculate-payment`, which is the route the function answers on.
* The `Content-Type` header says the body is JSON.
* The body holds the same terms as the Chapter 19 event: a request id, an amount, an annual rate and a term.

Run the step to see each part printed. The Python version builds a request with `func.HttpRequest`. The JavaScript version builds an object with the same parts and the same reading methods, `text()` and `json()`.

The C# sample starts from the body text. The isolated worker's request object needs the host's context, which a sample can't build, so the C# version reads the body the trigger would hand over.

The complete files are in the "Complete files" sub-lesson below.
