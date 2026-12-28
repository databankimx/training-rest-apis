# Versioning and Change

An API is a promise to the people who call it. Once a client depends on a field name, a route or a status code, changing it can break that client, and the client's owner may not hear about it until something fails.

This chapter covers how to change the API without breaking the callers who already use it. The quote API gets a second version, version 2, which renames one field. Version 1 keeps answering as it always did.

Three questions run through the chapter. How does a caller say which version it wants? Which changes are safe to make without a new version? And what should the server answer when a caller asks for a version that doesn't exist?
