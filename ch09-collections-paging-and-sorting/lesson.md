# Collections: Paging and Sorting

A collection is a list of things, such as the quotes the store holds. Chapter 7 returned every quote in one answer. That's fine with three quotes. With ten thousand, the answer gets large and slow to build, and a caller who wants the first screen of results waits for all of them.

This chapter teaches the server to hand the list out in pages. A page is a fixed number of quotes, and the caller asks for the next one. You'll see sorting first, so the order is fixed and the same for every request. Then you'll see offset paging, where the caller names a page number, and cursor paging, where the caller names the last quote it saw. Along the way you'll set the rules that keep pages honest: a default size, a largest size, and a link that points to the next page, so the caller never builds the address itself.

The store starts with 25 quotes from a seed file, so there's something to page through. Every lesson in this chapter changes the same list route, and each lesson starts from the result of the one before it. The last two lessons are a homework problem and a summary.
