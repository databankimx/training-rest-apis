# Checklist: Platforms and Tests

This part covers the host the API runs on, the tests that check it, and the clients that call it.

## Choosing a host (Chapters 16 to 20 and 26)

* [ ] The host fits the team's language skills and its hosting rules.
* [ ] The host can keep the state the design needs. A host that keeps no state needs a separate service for any data that lasts.
* [ ] The routing, validation and error handling on the host return the contract's shapes.
* [ ] The description and any page are produced by the host, or by a tool the team chose.

## Testing (Chapter 21)

* [ ] A console harness sends the API's requests and checks each response.
* [ ] Each check prints a pass or a fail, so a failure is visible.
* [ ] The harness runs on every host the team uses.

## Clients (Chapter 22)

* [ ] A small client calls the API the way a real caller would.
* [ ] The client uses relative URLs, or otherwise works on every host it is served from.

## Serverless hosts (Chapters 24 and 25)

* [ ] A function keeps no state between calls.
* [ ] The function is tested with a request built in code, or with a saved event.
* [ ] A deployment check covers the route, the settings and the limits, which an in-process test does not reach.

## Applications (Chapter 23)

* [ ] The finished application is organized in its own project, with its own dependencies listed.
* [ ] A new team member can build and run it from the instructions alone.
