# Homework: Describing the API

Each item is a design question. Write your answer first, then open the spoiler.

## Item 1: Generated or written?

A team can write its description by hand, or generate it from the code. Give one reason each choice could be the wrong one.

~~~spoiler
Hand-written can drift from the code, so a route added later may never be documented. Generated can document a route with no note of what it's for, and it only knows what the code declares, so a shape the code builds by hand stays missing. Both need the check in step 4 to catch the gap.
~~~

## Item 2: An example that lies

A developer changes the create route so it answers `400` for a missing `RequestId`, and nobody updates the example. Which step's check catches it, and which check would not?

~~~spoiler
The check in step 4 that sends the create example and expects `201` still passes, because the example is valid. No check here catches a missing response code or a changed status for a bad request. The fix is to document the new answer, and a test for it, since the existing check only covers the example.
~~~

## Item 3: Why Unreleased?

Why does a changelog keep a heading called Unreleased, instead of putting new changes under the next version number?

~~~spoiler
A change that hasn't shipped can still be revised before release. Under Unreleased, a reader sees it is planned, not promised, and the heading can be renamed to a version number when the release is cut.
~~~
