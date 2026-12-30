# The Shared Contract

The loan calculator is one design that several hosts can run. This chapter describes the part of that design that every host shares: the routes, the quote and its fields, the response envelope, the status codes, and the order of the checks.

The host chapters that follow answer to this contract. Each one starts from the lessons here and then shows only what its framework does differently. That's why this chapter comes first: once you know what must stay the same, the differences between hosts are easy to see.

There's no code to run in this chapter. The lessons describe the contract, and the host chapters are where you build and test each host against it. The chapter ends with homework and a summary, as each chapter does.
