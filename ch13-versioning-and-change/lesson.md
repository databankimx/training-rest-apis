# Versioning and Change

An API is a promise to the people who call it. Once a client depends on a field name, a route or a status code, changing it can break that client, and the client's owner may not hear about it until something fails.

This chapter covers how to change the API without breaking the callers who already use it. The quote API gets two new versions. Version 1 is what the earlier chapters built. Version 2 renames one field, and version 1 keeps answering as it always did.

Two questions run through the chapter. Which changes are safe, and how does a caller say which version it wants? The steps answer them in order: a version in the URL, a version in a header, a change that is safe to make, a change that is not, and what the server answers for a version it doesn't have.
