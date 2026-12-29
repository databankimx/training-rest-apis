# Request and Response Examples

~~~paths
@all
A schema says what shape a field has. An example shows a real value. Callers copy examples, so an example that doesn't work causes as many bugs as a wrong schema.

This step adds two examples. The read-one answer shows a real quote. The create request shows a body that the server accepts. The Swagger UI page shows both, and a caller can try the create example straight from the page.

Each example should be one the server really gives. The next step checks that they are.

The complete files for this step are in the Complete files lesson after this one.

@csharp
The filter adds an example to the read-one answer, and a request body to the create route. It does nothing for the other routes:

```csharp
concrete.Example = new JsonObject
{
    ["Id"] = "7c9e6679-7425-40de-944b-e07fc1f90ae7",
    ["Amount"] = 10000,
    ["MonthlyPayment"] = 860.66,
    ["Status"] = "Open",
};
```

* `media is OpenApiMediaType concrete` gives the class that can hold an example. The interface the filter reads through is read only.
* The filter is registered with `AddSwaggerGen(options => options.OperationFilter<ExamplesFilter>())`.
* The filter also gives the create route a request body with an example. Without it, the page shows No parameters, and Try it out sends an empty body, which the server answers with 415.
* The `ProducesResponseType` attributes on the create route list its answers, so the page shows 201, 400, 415 and 422 instead of only 200.

@python
The example goes in the route's declaration. `QUOTE_EXAMPLE` is the answer a caller gets from a read, and `CREATE_EXAMPLE` is a request body the create route accepts:

```python
QUOTE_RESPONSES = {
    200: {"description": "The quote.", "content": {"application/json": {"example": QUOTE_EXAMPLE}}},
    404: {"description": "No quote has that Id."},
}
```

```python
CREATE_EXAMPLE = {"RequestId": "lesson-1", "Amount": 10000, "AnnualRate": 0.06, "TermMonths": 12}
```

* `openapi_extra` adds the request example to the create route's description.
* `status_code` 201 tells the description the create route answers 201, not the default 200.

@javascript
The examples are written in the YAML file next to the schema they follow:

```yaml
              example:
                RequestId: lesson-1
                Amount: 10000
                AnnualRate: 0.06
                TermMonths: 12
```

* The request example sits under the `requestBody`, and the response examples sit under each status code.
* YAML indentation decides which key an example belongs to, so check the spaces when you edit.

Start the server, open the [Swagger page](http://localhost:5000/docs), and look at the create route. Its request body shows the example. Send `POST /loan-quotes` with that example to check that it works.
~~~
