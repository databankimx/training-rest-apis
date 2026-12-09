# Checking the Body

The calculator checks a request in a fixed order, and each check stops the work on the first kind of failure. The order matters, because each check depends on the one before it.

1. **The Content-Type.** If it isn't `application/json`, the server answers `415 Unsupported Media Type`. The server can't read a body it doesn't recognize, so it doesn't try.
2. **The JSON.** If the body is missing, or isn't valid JSON, the server answers `400 Bad Request`. Here is a body that stops partway through:

```
{"RequestId":"123ABC","Amount":10000,
```

The server can't read a `RequestId` from text it can't parse, so this response has no `RequestId`. Only a request object the server could read gets one back. That's the rule from Chapter 0, applied to a body that never became an object.

3. **The RequestId.** If it's missing or empty, the server answers `400`.
4. **The loan terms.** Each term is checked against its limit from Chapter 0. A term outside its limit gets a `400`, and the message names it.

Each check that fails adds its message to `Errors`. The checks in step 4 don't stop at the first failure, so one request can report all three terms at once. The next step covers that array.

## Try it

Parse the body that stops partway through. Each language rejects it, with its own message. The status code, `400`, is the part that has to match.

~~~examples readonly
```csharp
using System.Text.Json;
using LoanCalculator;

var body = "{\"RequestId\":\"123ABC\",\"Amount\":10000,";
try
{
    JsonSerializer.Deserialize<LoanRequest>(body);
}
catch (JsonException error)
{
    Console.WriteLine("400 Bad Request: " + error.Message);
}
```
```python
import json

body = '{"RequestId":"123ABC","Amount":10000,'
try:
    json.loads(body)
except json.JSONDecodeError as error:
    print("400 Bad Request:", error.msg)
```
```javascript
const body = '{"RequestId":"123ABC","Amount":10000,';
try {
  JSON.parse(body);
} catch (error) {
  console.log('400 Bad Request:', error.message);
}
```
~~~
