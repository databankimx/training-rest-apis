# What a Trigger Receives

An HTTP trigger hands the function a request object. The object holds the method, the URL, the headers, and the body. The body is raw bytes in Python and a string in JavaScript, so the function has to read it and parse it.

This step builds that request object in code. Nothing is sent over the network. The step builds the request the way the trigger would, then reads each part.

* The method is `POST`, because the calculation action takes its terms in a body.
* The URL ends in `/api/calculate-payment`, which is the route the function answers on.
* The `Content-Type` header says the body is JSON.
* The body holds the same terms as the saved event in the AWS Lambda chapter: a request id, an amount, an annual rate and a term.

Run the step to see each part printed. The Python version builds a request with `func.HttpRequest`. The JavaScript version builds an object with the same parts and the same reading methods, `text()` and `json()`.

The C# sample starts from the body text. The isolated worker's request object needs the host's context, which a sample can't build, so the C# version reads the body the trigger would hand over.

## Try it

Choose Python in the lesson runner, then click **Run**. The step prints the method, the URL, the content type, and the names of the fields in the body.

If you prefer a terminal, open PowerShell 7 in this step's folder and run:

```pwsh
python main.py
```

## Check it automatically

This step only prints what the request holds, so it has no automatic check. The step named Testing with a Built Request runs the checks.

The complete files are on the Complete files page at the end of this step.
