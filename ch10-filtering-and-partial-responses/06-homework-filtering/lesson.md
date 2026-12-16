# Homework: Filtering and Partial Responses

Each item is a design problem, and there's no automatic check for it. Write your answer first, then open the spoiler.

## Item 1: Two problems in one request

A caller sends `Status=Accepted&minAmount=abc&Color=red`. What status does the server answer, and what goes in the Errors list? Is that the answer you'd want?

~~~spoiler
`400 Bad Request`, with only `["Unknown query parameter: Color."]` in the Errors list. The server checks the query names first, and it stops there, so the `minAmount` problem isn't reported yet. The caller fixes `Color`, sends again, and then hears about `minAmount`.

That's a trade-off. Reporting every problem in one answer saves a round trip, but the names check is cheap and its message is clear. Argue for either design. Whichever you choose, the server should be consistent about it.
~~~

## Item 2: Filter before paging

Someone suggests paging the list first, then filtering each page. Give one reason that's wrong.

~~~spoiler
Each page would be filtered on its own, so a page could come back short or empty even though more matching quotes sit on the next page. `TotalCount` would also describe the unfiltered list, so the caller's page count wouldn't match what it asked for. Filtering first gives one complete, filtered list, and paging then cuts it into pages.
~~~

## Item 3: Should the server always send Id?

A caller asks for `fields=Amount` and gets back amounts with no Ids. Someone argues the server should send only exactly the fields asked for, with no extra `Id`. Give one argument for that, and one against.

~~~spoiler
For it: the caller asked for one field, and the answer should contain only that field.

Against it: without `Id`, the caller can't tell which quote each amount belongs to, so the answer is hard to use. Adding `Id` costs one short field, and it means every partial answer can be linked back to a quote.
~~~
