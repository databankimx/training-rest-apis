# Summary: Console Test Harnesses

## What a harness does

* It sends the API's requests, one check at a time.
* It reads each answer and compares it with the contract: the status code, the body, and the headers that matter.
* It prints a PASS or a FAIL for each check, and a total at the end.
* It exits with 0 when every check passes, and 1 when any check fails.
* It reads `BASE_URL` for the host's address, and uses `http://localhost:5000` when that is not set.

## The rules to remember

* A harness is a client. It knows the contract, not the host's code.
* Each check should test one thing, so a FAIL names the part that is wrong.
* Run the harness again after every change, so a fix that breaks something else shows up at once.
* A harness proves only what it checks. A passing run does not prove what it does not send.

## Check yourself

```quiz
Why does a harness exit with 1 when a check fails?
○ So the host knows to stop serving requests.
→ The host is not told by the harness. It is the caller's result.
○ So the output is printed in red.
→ The color is not what matters. The exit code is.
◉ So a script or a build can tell that the run failed, without reading the output.
→ Right. The exit code is the result that other tools can check.
○ So the server can log the failure.
→ The harness does not write to the server's log.
```

```quiz
Why does the harness read the host's address from BASE_URL?
◉ So the same harness can run against any host, including one on another port or machine.
→ Right. The address is a setting, not part of the code.
○ Because the host cannot listen on port 5000.
→ The hosts use port 5000 by default. BASE_URL is for other addresses.
○ So the harness can change the host's contract.
→ The harness only reads the contract. It never changes it.
○ Because the browser needs the address to open the page.
→ A harness is a console program. It has no browser.
```

```quiz
Which kind of check catches a wrong status code most directly?
○ A check that counts how many lines the host printed.
→ Line counts say nothing about the answer's status.
○ A check that reads the host's source code.
→ The harness checks the answers. It does not read the code.
◉ A check that sends a request and compares the status code with the one the contract gives.
→ Right. A direct comparison catches the difference.
○ A check that reads the README.
→ The README is documentation, not an answer from the host.
```
