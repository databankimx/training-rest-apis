# Homework: The ASP.NET Core Minimal API Host

Each item is a design question. Write your answer first, then open the spoiler.

## Item 1: Why keep the name RequestId?

Minimal APIs use camel case in JSON by default. This host keeps `RequestId` as it is written in C#. A teammate asks why that line is needed. What would the client receive without it?

~~~spoiler
Without the setting, the client would receive `requestId`, which doesn't match the contract's name. The line keeps the names the contract uses, so a client written for another host works here too.
~~~

## Item 2: A new route in the description

A developer adds a `MapGet` route and doesn't hide it from the description. What does the page show, and what is the fix?

~~~spoiler
The page shows the new route, even though it isn't finished. The fix is the call that hides a route from the description, added to the new route. Minimal APIs filter route by route, so each new route needs that call.
~~~

## Item 3: A description without examples

The Minimal API description in this chapter has no examples yet. What does a client lose, and what does the description still promise correctly?

~~~spoiler
A reader of the page loses the example bodies, so it is harder to see what a request looks like. The paths, the methods, and the status codes are still documented, and examples can be added later in the way the MVC host adds them.
~~~
