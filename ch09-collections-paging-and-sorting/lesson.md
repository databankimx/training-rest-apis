# Collections: Paging and Sorting

A collection is a list of things: the quotes the store holds, the payments in a schedule, the acceptances on a quote. Chapter 7 returned every quote in one answer. That's fine with three quotes. With ten thousand, the answer gets large and slow to build, and a caller who wants the first screen of results waits for all of them.

This chapter teaches the server to hand the list out in pages. A page is a fixed number of items, and the caller asks for the next one. You'll see offset paging, where the caller names a page number, and cursor paging, where the caller names the last item it saw. You'll also see the rules that keep pages honest: a default size, a maximum size, and a link that points to the next page so the caller never has to build the address itself.

The store now holds 25 quotes, so there's something to page through. The list comes back in Id order unless the caller asks for another order with `sort`. A page only means something when the order stays the same from one request to the next, so every tie is broken by Id.

The steps run in order, and each one changes the same list route. You'll sort the list first, then page it, then add the links and the cursor. The homework and the summary come last.
