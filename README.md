# REST APIs

## What This Tutorial Covers

This tutorial teaches how to design, build, document, and test a REST API. It follows one small running example, a loan quote service, from its first route to its deployment. Examples are provided in C#, Python, and JavaScript, so you can see the same contract built on several hosts.

## License and Support

This repository is provided under the [MIT License](LICENSE). You are free to use, copy, modify, merge, publish, distribute, sublicense, and/or sell the materials in this repository, subject to the terms of that license.

This repository is provided for training and reference purposes only. DataBank IMX does not provide warranties, guarantees, maintenance, troubleshooting, implementation assistance, or technical support for this code or its use. Use it in any way permitted by the MIT License, but you are responsible for evaluating, adapting, testing, and supporting any use of it in your own environment.

## DataBank Responsibilities for Custom Code

All DataBank employees - including those working with AI-assisted tools - are bound by the Development Rules of Engagement. That document defines the rules for quoting, approving, developing, reviewing, scanning, storing, and delivering custom code for client work.

Key obligations that apply to everyone on every custom code engagement:

- **You own the code you deliver.** This applies equally to hand-written code, AI-assisted code, and AI-generated code.
- **Code must be reviewed before delivery.** Polished or well-formatted output is not evidence of correctness.
- **Code must be in source control before delivery.**
- **CI scanning must pass before delivery.** Required checks are the standards policy scan, SonarQube, and Snyk. A passing local build is not a substitute.
- **All third-party dependencies must be license-vetted.** Dependencies must not be added simply because an AI tool suggested them.
- **Only approved AI tools may be used.** Use only IT-approved tools through company accounts.
- **Custom code is billable work.** Code must be tied to an approved quote or engagement before commitment or delivery.
- **Exceptions require explicit approval.** Time pressure alone is not a reason to bypass quote approval, source control, review, or CI scanning.

See the Development Rules of Engagement for the full policy.

---

## The Chapters

Work through them in order. The first chapters introduce HTTP, resources, methods, and status codes. Later chapters cover storage, collections, filtering, caching, retries and idempotency, and versioning. Then the course describes the API, builds the same contract on each host (ASP.NET Core MVC, FastAPI, Flask, Express, a minimal host, Azure Functions, and AWS Lambda), and finishes with a chapter on choosing a platform and a summary design checklist.

Each lesson has a short explanation, a Run section for trying the code, and a Complete files sub-lesson that shows the finished code. Some steps are homework: you edit a starter, then check it, and a worked solution is hidden behind a spoiler until you ask for it.

## Quick start

The tutorial is at [databankimx/training-rest-apis](https://github.com/databankimx/training-rest-apis). Run the setup script from the tutorial's folder, or from anywhere else. It installs what's missing, opens the tutorial in VS Code, and starts the lesson runner:

```pwsh
powershell -NoProfile -ExecutionPolicy Bypass -File .\setup.ps1
```

[QUICKSTART.md](QUICKSTART.md) has the details, including the manual steps if you'd rather not run the script, and how to fix common problems.

## What you need

- Windows 10 or 11
- Git, for cloning the repository
- Node.js 24 or later, for the lesson runner and the JavaScript samples
- Python 3.12 or later, for the Python samples and pytest
- The .NET 10 SDK, for the C# samples
- VS Code, which the setup script installs if it's missing

The C# samples download their NuGet packages the first time they run, so the first run needs internet access.

## Lesson runner

The lesson runner is in the `lesson-runner` folder. It shows the chapters and steps, the quizzes, the language tabs (C#, Python, and JavaScript), the homework, and the Run and Check buttons.

```pwsh
cd lesson-runner
npm install
npm test
npm start
```

`npm test` runs the runner's own tests. It also checks every quiz in the course: each one must have exactly one correct choice.

## Repository layout

* `ch00-introduction` to `ch27-summary-design-checklist` - the lessons, one folder per chapter
* `ch15-shared-contract` - the contract that every host in the course implements
* `projects` - the finished projects for each host
* `lesson-runner` - the Electron lesson runner and its tests
* `resources` - supporting files for course maintenance
* `requirements.txt` - the Python packages for the samples and tests
