# Describing the API

A caller who has never seen your API has two sources of truth: the description you publish, and the server's behavior. When they disagree, the caller loses time, and the bug is usually theirs to find.

This chapter writes a description of the quote API in OpenAPI, the standard format most tools read. It shows the description in a page a person can click through, adds examples a caller can copy, and runs a check that fails when the description and the server stop agreeing. The last step records the changes in a changelog.

Each host produces the description its own way. Express has no generator in this course, so its description is a YAML file written by hand. FastAPI builds its description from the routes it declares. ASP.NET Core uses a package to do the same. The check in step 4 runs against all three, so you can see the difference for yourself.
