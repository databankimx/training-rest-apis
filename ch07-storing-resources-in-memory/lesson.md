# 7. Storing Resources in Memory

The resource design keeps its quotes, so something has to remember them between requests. This chapter builds that memory: a small store that holds loan quotes in a dictionary, with the operations a resource needs (create, read, update, and delete) plus the payment schedule.

The store is a teaching tool. It forgets everything when the program stops, and it can't share its quotes with another copy of the program. Those limits are the subject of the chapter's last step, because a real API that needs its data to survive uses a database instead. This tutorial doesn't teach databases.

**Libraries.** This chapter uses no packages. The store uses each language's standard library for identifiers and locks.
