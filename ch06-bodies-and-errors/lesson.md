# 6. Bodies and Errors

A request body carries the data, and the response body carries the answer. This chapter covers what goes in each body, how the calculator checks a body before it does any work, and how it reports problems. Most of the errors you'll see while building an API come from this part of the exchange.

The spec in Chapter 0 already fixes the rules. This chapter explains the order the checks run in, and why the errors are written the way they are.

**Libraries.** This chapter uses no packages.
