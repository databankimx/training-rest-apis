# Choosing a Platform

The course has built the same loan calculator on seven hosts. Each one answers the same requests with the same contract, so the choice between them is a choice about how the team will build and run the service.

This chapter compares the seven hosts in the same design terms, and explains when each one fits a team. It has no code. Each step is prose and tables, and the chapter ends with homework and a summary.

The chapter covers four things:

* How the seven hosts differ on routing, validation, errors, description, state, and hosting.
* Which differences come from the host, and which come from the contract the team has already designed.
* The conditions under which each host fits a team.
* The parts of the design that stay the same whichever host the team picks.

The chapter gives conditions, not a single best host. A team's skills, its hosting rules, and its need for state all change the answer.
