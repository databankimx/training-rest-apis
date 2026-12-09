# Comparing the Two

Send the same loan terms to both designs. The payments match, and the differences are in the shape of the calls.

| | Resource design | Action design |
|---|---|---|
| Create or calculate | `POST /loan-quotes`, returns `201 Created` | `POST /calculate-payment`, returns `200 OK` |
| Read back | `GET /loan-quotes/{id}` | Not available |
| Change the terms | `PUT /loan-quotes/{id}`, returns `200 OK` | Not available |
| Result | A quote with an `Id` and `MonthlyPayment` | `MonthlyPayment` only |
| Stores anything | Yes, in memory | No |
| Response has `RequestId` | Yes, on the create response only | Yes |

Both designs give the same `MonthlyPayment` for the same terms. Put the two outputs side by side, and you can see that the amount is the same. The difference is what happens afterward: the resource design keeps the quote, and the action design lets it go.

Run both commands from this chapter and check the numbers. If they differ, the difference is in one of the designs, not in the arithmetic. Check the request body first, since a typo there is the most common cause.
