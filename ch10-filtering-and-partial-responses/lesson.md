# Filtering and Partial Responses

A caller that wants the accepted quotes shouldn't have to page through every quote and throw most of them away. Chapter 9 gave the list paging and sorting. This chapter lets the caller narrow the list to the quotes it wants, and shape each quote so the answer carries only the fields it needs.

Filters come first. A filter is a query value such as `Status=Accepted`, and it keeps only the quotes that match. Range filters keep the quotes between two amounts. Each query name is checked against a short list of allowed names, so a typo answers `400 Bad Request` rather than quietly returning everything.

Partial responses come after that. The `fields` parameter names the fields to return for each quote in the list. The server always keeps `Id`, so a caller can still tell which quote an answer is about.

The store starts with 25 quotes from the seed file, and every fifth one is accepted, so there are five accepted quotes to filter for. Every lesson in this chapter changes the same list route, and each lesson builds on the one before it. The last two lessons are a homework problem and a summary.
