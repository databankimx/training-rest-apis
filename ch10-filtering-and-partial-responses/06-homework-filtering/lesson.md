# Homework: Filtering and Partial Responses

This homework has no automatic check. Write your answer first, then open the spoiler.

## Item 1: Count the pages

On a server that has just started, the seed holds 25 quotes, and 5 of them are accepted. A caller sends `Status=Accepted&pageSize=2`. What does `TotalCount` say, how many pages are there, and what does `Next` say on the last page?

~~~spoiler
`TotalCount` is 5, because it counts the quotes that match the filter, not the whole list. There are three pages: two hold two quotes each, and the last holds one. The last page's `Next` is `null`.

The `Next` on the first page is `/loan-quotes?Status=Accepted&page=2&pageSize=2`. It keeps the filter, so the caller never has to send `Status` again.
~~~

## Item 2: Why filter before paging

Someone suggests the server could page the quotes first and filter the page afterwards, so it only has to look at one page's worth of quotes. Give one reason this would be wrong for a caller.

~~~spoiler
A page could come back short, or empty, even though more matching quotes exist on later pages. Suppose the first ten quotes hold no accepted quotes: a caller asking for accepted quotes would see an empty page and might stop there. And `TotalCount` would count only the quotes on the page, so it would no longer say how many matches there are.

Filtering first means every page holds only matches, and `TotalCount` tells the truth about the whole list.
~~~

## Item 3: A minimum above the maximum

A caller sends `AmountMin=300000&AmountMax=100000`. The server could answer with an empty list, since no quote can be both above 300,000 and below 100,000. It refuses with `400 Bad Request` instead. Give one reason the refusal is better for the caller.

~~~spoiler
An empty list would look the same as a real search that found nothing. The caller couldn't tell whether the store has no quotes in that range, or whether the caller swapped the two numbers. The 400 names the mistake, so the caller fixes the request instead of trusting an empty answer.
~~~

## Item 4: Why Id always comes back

A caller asks for `fields=Amount` only. Why does the server still include `Id` in each quote, and what would the caller be unable to do without it?

~~~spoiler
Without `Id`, the caller has a list of amounts and no way to point at one quote. It can't fetch that quote by its address, change it, or accept it, because each of those routes takes the Id in the address. The cursor for the next page also depends on the Id of the last quote the caller saw.

Including `Id` costs a few bytes on each quote, and it keeps every quote in the list something the caller can act on.
~~~
