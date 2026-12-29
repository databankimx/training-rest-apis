# Changelog

All changes to the loan quote API. Each entry says whether a caller must change anything.

## Unreleased

### Added

* `TotalPaid` on every quote answer: the monthly payment times the number of months. Callers that don't read it need no change.
* The `Api-Version` header. It accepts `1` or `2`.
* Version 2 of the quote routes, under `/v2/`, or with `Api-Version: 2`. Its quote answers call `MonthlyPayment` `Payment`.

### Notes for callers

* Version 1 keeps working, and its answers are unchanged apart from `TotalPaid`.
* To move to version 2, rename `MonthlyPayment` to `Payment` in your code.
* A request that names a version the server doesn't have gets `400 Bad Request`.
* A URL version and an `Api-Version` header that disagree get `400 Bad Request`.

## 1.0

### Added

* The quote routes: list, create, read one, change, delete, and accept.
