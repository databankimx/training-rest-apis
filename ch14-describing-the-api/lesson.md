# Describing the API

A caller who has never seen your API has two sources of truth: the description you publish, and the server's behavior. When they disagree, the caller loses time, and the bug is usually theirs to find.

This chapter writes a complete description of the API in OpenAPI, the standard format that most tools read. It starts with one route, then adds a page a person can click through, examples a caller can copy, and a check that fails when the description and the server stop agreeing. By the end, every route the course has built is described under both versions.

Each host writes the description its own way. Express uses a YAML file written by hand. FastAPI builds the description from the routes it declares. ASP.NET Core uses a package and a filter. The check in A Check Against Real Behavior runs against each host, so you can see the differences for yourself.
