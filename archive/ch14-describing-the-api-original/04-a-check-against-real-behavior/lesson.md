# A Check Against Real Behavior

~~~paths
@all
A description can be wrong in two ways. It can document a status code the server never gives, or it can show an example the server rejects. Both mislead callers, and both are easy to create by accident when code changes.

This step adds tests that compare the description with the server. The first test sends the read-one route the two requests the description covers, a real quote and an unknown one, and checks the status codes match the documented ones. The second test checks each field in the read-one example is in the real answer. The third sends the create example and expects `201`.

The check runs when you press Test in the lesson runner. A failing check names the path or field that disagrees, so you know what to fix in the description or in the code.

The complete files for this step are in the Complete files lesson after this one.

@csharp
The check sends the two requests and compares the codes with the documented ones:

```csharp
var (seenFound, _) = await Send(HttpMethod.Get, $"/loan-quotes/{Seed}");
var (seenMissing, _) = await Send(HttpMethod.Get, "/loan-quotes/00000000-0000-4000-8000-0000000000ff");
Assert.That(seenFound, Is.EqualTo(200));
Assert.That(seenMissing, Is.EqualTo(404));
```

* `Send` returns the status code and the answer. The check reads the status code from each answer.
* The C# check isn't compiled in this course yet, so build it in Visual Studio before you rely on it.

@python
The check reads the documented codes first, then compares them with the real ones:

```python
documented = set(document["paths"][read_one_path(document)]["get"]["responses"])
seen = {send("GET", f"/loan-quotes/{SEED}")[0], send("GET", "/loan-quotes/00000000-0000-4000-8000-0000000000ff")[0]}
assert {"200", "404"} <= documented
assert seen == {200, 404}
```

* `read_one_path` finds the route by its pattern, so the check works whatever the parameter is called.
* The check fails if the description lists a code the server never gives, or the server gives one the description doesn't list.

@javascript
The example's fields must all appear in the real answer:

```javascript
const example = document.paths[readOnePath(document)].get.responses["200"].content["application/json"].example;
const { answer } = await send("GET", `/loan-quotes/${SEED}`);
for (const key of Object.keys(example)) assert.ok(key in answer, `real answer is missing ${key}`);
```

* `Object.keys` lists the example's fields. The loop fails with the name of the first field the real answer lacks.

Press Test on this step. Then edit `openapi.yaml` and change the `404` description's code from `"404"` to `"410"`, and press Test again. The check fails, because the server still answers 404. Change it back before you go on.
~~~
