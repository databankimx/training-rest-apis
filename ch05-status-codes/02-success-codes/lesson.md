# Success Codes

The quote API uses three success codes. Each one says something specific about what happened.

## 200 OK: the request worked, and here is the result

A `200 OK` carries a body with the result. A read returns `200`, and so does a change that sends back the updated quote:

```text
PUT /loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7
{"RequestId":"123ABC","Amount":10000,"AnnualRate":0.06,"TermMonths":24}
```

```text
200 OK
```

```json
{
  "RequestId": "123ABC",
  "Success": true,
  "Errors": [],
  "Id": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  "Amount": 10000,
  "AnnualRate": 0.06,
  "TermMonths": 24,
  "MonthlyPayment": 443.21,
  "Status": "Open"
}
```

## 201 Created: a new record exists at a new address

A `201 Created` means the server made something new, and the answer says where it is. The `Location` header gives the address, and the body holds the new record:

```text
POST /loan-quotes
{"RequestId":"123ABC","Amount":250000,"AnnualRate":0.045,"TermMonths":360}
```

```text
201 Created
Location: /loan-quotes/b3d1f0a2-58e4-4c1b-9a3e-2f6d8c71e905
```

```json
{
  "RequestId": "123ABC",
  "Success": true,
  "Errors": [],
  "Id": "b3d1f0a2-58e4-4c1b-9a3e-2f6d8c71e905",
  "Amount": 250000,
  "AnnualRate": 0.045,
  "TermMonths": 360,
  "MonthlyPayment": 1266.71,
  "Status": "Open"
}
```

A caller that receives a `201` knows the record exists, and it can call the `Location` address next.

## 204 No Content: the request worked, and there is nothing to send back

A `204 No Content` means success with no body. A `DELETE` returns it, because the quote is gone and there's nothing left to show. The request carries its `RequestId` in the query string, and the answer returns it in a response header:

```text
DELETE /loan-quotes/b3d1f0a2-58e4-4c1b-9a3e-2f6d8c71e905?RequestId=123ABC
```

```text
204 No Content
RequestId: 123ABC
```

The body is empty, so a caller that tries to parse one will fail. The `RequestId` header is the only place the answer repeats it.

> **Common mistake.** Returning `200 OK` with an empty body for a delete. It works, but a caller that reads the status as "here is the data" will look for data that isn't there. `204` says exactly what happened.
