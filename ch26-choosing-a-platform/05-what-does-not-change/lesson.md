# What Does Not Change

The design is the part of the service that the team has already chosen. When the host changes, these parts stay the same.

* **The URLs.** A caller uses `/loan-quotes` and `/calculate-payment` on every host. Naming Resources set those names.
* **The methods.** A create uses POST, and a read uses GET. The methods were set in Methods.
* **The status codes.** A created quote returns 201, a bad request returns 400, and a loan that fails the rules returns 400. Status Codes set those codes.
* **The body shapes.** A response has the same keys on every host. Bodies and Errors set the shapes.
* **The rules.** The shared library holds the rules for a valid loan, and each host calls it.

## What a team should check after a change of host

* Send the same requests to the new host, and compare the status codes and the bodies with the old host.
* Check that the description still matches the real behavior, as Describing the API explains.
* Check that the host's error handling still returns the team's error shape, not the framework's default.

A change of host is safe when these checks pass. A change of host that alters a URL or a status code is a change to the API, and callers will notice it.
