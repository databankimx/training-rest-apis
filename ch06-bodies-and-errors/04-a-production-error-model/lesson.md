# A Production Error Model

The tutorial keeps `Errors` as a list of strings, because a string list is simple to read and easy to test. A production API often needs more. Each error might carry a stable code for programs, the field it's about, and a message for people. This lesson shows what that looks like, so you can judge whether your own API needs it.

## What the richer error looks like

Here's the same bad-amount error in the richer form:

```text
POST /loan-quotes
{"RequestId":"123ABC","Amount":"ten thousand","AnnualRate":0.06,"TermMonths":12}
```

```text
400 Bad Request
```

```json
{
  "RequestId": "123ABC",
  "Success": false,
  "Errors": [
    {
      "Code": "AmountNotNumber",
      "Field": "Amount",
      "Message": "Amount must be a number."
    }
  ]
}
```

Each part has a job. The `Code` is stable, so a program can branch on it without reading any text. The `Field` says which input the error is about, so a web form can highlight the right box. The `Message` is for a person, and it can change wording or language without breaking anyone's code.

## What the change costs

Changing `Errors` from strings to objects changes the shape of every error answer, so every caller that reads `Errors` has to change too. That's a breaking change, and a later chapter covers how to make such changes safely. The cheapest time to choose the richer form is at the start, before any caller depends on the strings. This tutorial chose the strings, so the richer form is shown here but not built.

The codes are also a commitment. Once `AmountNotNumber` is published, it can't be renamed, because callers branch on it. The message can be reworded whenever you like.

## The same model in each language

The richer error is a small type in each language. The three samples below define it, and the Python field names are snake_case, as the language expects. On the wire, the names stay PascalCase, as every JSON name in this tutorial does.

~~~examples readonly
Each language defines the error as a small type with the same three fields.

```csharp
public sealed record ErrorDetail(string Code, string Field, string Message);

// One error, for the bad-amount case above.
var amountNotNumber = new ErrorDetail("AmountNotNumber", "Amount", "Amount must be a number.");
```

```python
from dataclasses import dataclass

@dataclass(frozen=True)
class ErrorDetail:
    code: str
    field: str
    message: str

# One error, for the bad-amount case above.
amount_not_number = ErrorDetail("AmountNotNumber", "Amount", "Amount must be a number.")
```

```javascript
// One error, for the bad-amount case above.
const amountNotNumber = { Code: "AmountNotNumber", Field: "Amount", Message: "Amount must be a number." };
```
~~~

## Why the tutorial doesn't do this

A tutorial needs every example to be small enough to read in one sitting, and the string list is. The richer model adds a type, a code table, and a convention for naming codes, and each one would need its own lesson. The strings teach the same habits: every error in one list, the same shape every time, and a status code that says what kind of error it is.

> **Aside: how to decide.** Use the string list when the callers are your own scripts, and the messages are read by people. Use the richer model when a form, a mobile app, or a partner depends on knowing which field failed, or when the messages have to be translated.

---
