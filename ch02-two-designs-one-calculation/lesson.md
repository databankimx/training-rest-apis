# Two Designs, One Calculation

Imagine a customer on your bank's website. They type in an amount, a rate, and a term, and the page shows a monthly payment. Does the server need to keep anything after it answers? In this chapter, no. The server works out a number and hands it back. That's an action, and it's the first of the two designs you'll compare.

The second design starts with a different question. What if the customer wants to save that quote, come back to it tomorrow, compare it with another one, or change the term and see what happens? Now the server has to keep something, and that something deserves a name and an address of its own. That's a resource. In this course, the resource is a loan quote.

Both designs can give the same payment. The math doesn't care how you ask for it. What changes is what the server remembers, how a caller finds something again, and which methods and status codes fit. Choosing between them is a design decision, and you'll make that choice again every time you add an endpoint.

In this chapter you build the action. You'll start with a fixed answer, then read the terms from the request, check them, and handle the zero-interest case. The last three steps put the two designs side by side, give you a simple rule for choosing between them, and check that it stuck. The resource design gets its own chapters once you've learned how resources are named.
