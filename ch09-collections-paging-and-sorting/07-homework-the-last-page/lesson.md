# Homework: The Last Page

Each item is a design problem, and there's no automatic check for it. Write your answer first, then open the spoiler.

## Item 1: Count the pages

A list holds 23 quotes, and the page size is 10. How many pages are there, how many quotes are on the last page, and what does the last page's `Next` say?

~~~spoiler
There are three pages. Pages 1 and 2 hold ten quotes each, and page 3 holds the last three. The last page's `Next` is `null`, because there's no page 4.

The arithmetic is the total divided by the page size, rounded up: 23 divided by 10 is 2.3, which rounds up to 3.
~~~

## Item 2: Why not an empty page

Someone suggests the server should always send a `Next` link, even from the last page, so the caller never has to check for `null`. Give one argument for that, and one against.

~~~spoiler
For it: the caller's code is simpler, because it always follows `Next`.

Against it: the caller asks for a page that can't have anything on it, and gets an empty answer. It spends a request to learn what the total count already told it. A `null` on the last page says that the list has ended, and that's the fact the caller needs.
~~~

## Item 3: The list changes between pages

A caller reads page 2 with offset paging. Then one quote is removed from the front of the list. What happens to the caller's next request for page 3, and which paging style would avoid the problem?

~~~spoiler
Every quote moves forward one place. The first quote of what was page 3 is now the last quote of page 2, so the caller misses it. Offset paging depends on position, and the position moved.

Cursor paging avoids the problem. The caller's `after` names an Id, and the Id still means the same quote after the removal, so the next page starts in the right place.
~~~
