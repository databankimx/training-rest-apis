# Filtering and Partial Responses

A caller that wants the accepted quotes shouldn't have to page through all 25 quotes and throw most of them away. Chapter 9 gave the list paging and sorting. This chapter lets the caller narrow the list to the quotes it wants, and shape each quote so the answer carries only the fields it needs.

Filters come first. A filter is a query value such as `Status=Accepted`, and it keeps only the quotes that match. Range filters keep the quotes between two numbers. Both are checked against a short list of allowed names, so a typo answers `400 Bad Request` rather than quietly returning everything.

Partial responses come last. The `fields` parameter names the fields to return for each quote. The server always keeps `Id`, so a caller can still tell which quote an answer is about.

Chapter 10 starts the store with some accepted quotes, so there's something to filter. Every fifth generated quote is accepted, with its acceptance on file, and the Chapter 7 quote stays open.

The steps run in order, and each one changes the same list route. The homework and the summary come last.
