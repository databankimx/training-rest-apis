# What the Server Keeps

The URL names a quote. What's behind the URL is a record, and the record is the part the server has to keep between calls. This lesson lists the record, one field at a time, and explains who sets each field.

| Field | Set by | Type | Example |
|---|---|---|---|
| `Id` | The server, when the quote is created | string (GUID) | `7c9e6679-7425-40de-944b-e07fc1f90ae7` |
| `Amount` | The caller | decimal | `10000` |
| `AnnualRate` | The caller | decimal | `0.06` |
| `TermMonths` | The caller | whole number | `12` |
| `MonthlyPayment` | The server, calculated | decimal | `860.66` |

The caller sends the first three fields and the server fills in the other two. The `Id` is the key the server uses to find the record, so a lookup by `Id` is the natural, cheap path through the store. Looking up quotes by amount is a different question, and filtering gets its own lesson later in this tutorial.

The specification adds a `Status` field to the record later, in the chapter Status Codes. The examples in this lesson leave it out, because the naming rules don't depend on it.

## Why the payment is stored

`MonthlyPayment` can be worked out from the other fields, so it might seem odd to store it. The stored value means a read doesn't do any arithmetic, and the payment in a later read matches the payment the caller got when the quote was created. The price is that the server has to recalculate it every time the terms change.

The rule is simple. The caller can't set `MonthlyPayment`. The server works it out from the terms, and it does so again whenever `Amount`, `AnnualRate`, or `TermMonths` changes.

> **Aside: stored and derived.** A value that's worked out from other values is called derived. Derived values are safe to store if there's one place that updates them. The rule above is that one place. If two places could change the payment, the stored value would drift away from the terms, and nothing would tell you.

## What the store holds

After two quotes are created, the server holds two records:

| Id | Amount | AnnualRate | TermMonths | MonthlyPayment |
|---|---|---|---|---|
| `7c9e6679-7425-40de-944b-e07fc1f90ae7` | 10000 | 0.06 | 12 | 860.66 |
| `b3d1f0a2-58e4-4c1b-9a3e-2f6d8c71e905` | 250000 | 0.045 | 360 | 1266.71 |

The server keeps the quotes. It doesn't keep the requests that created them, so the second record has no trace of the caller's request beyond the values in it.

## What an update does to the record

Changing a quote is a `PUT` to its address. The methods get a closer look later in this tutorial. The point here is what the record looks like afterward. Suppose the first quote's term is changed from 12 months to 24, and the rate and amount stay the same.

Before the change, the record holds these values:

| Field | Value |
|---|---|
| `Amount` | 10000 |
| `AnnualRate` | 0.06 |
| `TermMonths` | 12 |
| `MonthlyPayment` | 860.66 |

After the change, the record holds these values:

| Field | Value |
|---|---|
| `Amount` | 10000 |
| `AnnualRate` | 0.06 |
| `TermMonths` | 24 |
| `MonthlyPayment` | 443.21 |

The payment is worked out again from the new terms. The old payment of 860.66 doesn't carry over, and the caller can't set the new one.

## How long the store lasts

In this tutorial, the store is a dictionary in memory. It's lost when the program stops, so every quote disappears with the server. That's a teaching choice. The store gets a closer look later in this tutorial, including how a real one keeps records between restarts.
