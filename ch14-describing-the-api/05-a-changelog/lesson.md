# A Changelog

~~~paths
@all
A changelog tells a caller what changed between versions, in the order the caller would meet it. It is for people, not machines, so it's written in plain language, and each entry says whether the caller must do anything.

This step adds a `CHANGELOG.md` to the project, in the style of the Keep a Changelog convention. Entries are grouped under `Added`, `Changed` and similar headings. Each release gets a heading, and changes that haven't shipped yet go under `Unreleased`.

Dates are left out on purpose. The entries describe changes the course has made, not a release you have published. Add a date when you give the API a version number.

The complete files for this step are in the Complete files lesson after this one.

@csharp
The changelog is a plain Markdown file in the project folder. It isn't compiled or served, so it doesn't change the code:

```text
CHANGELOG.md
```

* A changelog that is served next to the description can be useful. Keep it a file, not code, so the check doesn't have to read it.

@python
The changelog is also a plain Markdown file. Put it beside the package, not inside it:

```text
CHANGELOG.md
ch01_reference_server/
```

* The file is read by people, so the server doesn't load it.

@javascript
The changelog is a plain Markdown file in the project folder, beside `openapi.yaml`:

```text
CHANGELOG.md
openapi.yaml
```

* Both files describe the same API, so keep them in the same folder.

Open `CHANGELOG.md` in the lesson runner. Read the `Notes for callers` section, then write a line of your own under `Unreleased` that describes a change you'd make to the API next.
~~~
