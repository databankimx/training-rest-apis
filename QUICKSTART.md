# Quick start

This guide gets the REST APIs runner open and every sample working. The runner is a desktop window, so the tutorial needs no server to read, but some lessons start a local API that you call from the runner or a browser.

The tutorial lives at [databankimx/training-rest-apis](https://github.com/databankimx/training-rest-apis). Clone it into `C:\Development\training\training-rest-apis`, or let the setup script do that for you.

## Quick setup with the script

### What gets installed

By default, the setup installs:

* Git
* PowerShell 7
* Node.js 24 or newer
* Python 3.12
* .NET SDK 10
* Microsoft Visual C++ runtime
* VS Code, with the extensions ms-dotnettools.csharp, ms-dotnettools.csdevkit, and ms-python.python
* Notepad++

The setup then runs these steps: Repository environment (.venv); npm packages; Course tests. At the end it opens the repository in VS Code and starts the lesson runner window.

### Getting started

There are three methods available to set up this tutorial. They are currently Windows-only.

#### Full Automation (if you don't have Git currently set up)

1. Obtain the tutorial's GitHub slug name, which is `training-rest-apis`
2. Open PowerShell using "Run as Administrator"
3. Run the script below

```pwsh
# Obtain the load tutorial script
irm https://raw.githubusercontent.com/databankimx/training-shared-template/main/load-tutorial.ps1 -OutFile "$env:TEMP\load-tutorial.ps1"

# Perform automated setup
powershell -NoProfile -ExecutionPolicy Bypass -File "$env:TEMP\load-tutorial.ps1" -RepoUrl https://github.com/databankimx/training-rest-apis.git
```

#### Automated Setup from Local Repo (assumes you already have Git installed and set up)

1. Obtain the tutorial's GitHub slug name, which is `training-rest-apis`
2. Open PowerShell using "Run as Administrator"
3. Create the base folder if it doesn't exist yet:

```pwsh
New-Item -ItemType Directory -Force -Path C:\Development\training | Out-Null
```

4. Clone the repository:

```pwsh
cd C:\Development\training
git clone https://github.com/databankimx/training-rest-apis.git
cd training-rest-apis
```

5. If desired, edit `setup.json` before the installs (see "Change what gets installed" below)
6. Run the setup script:

```pwsh
powershell -NoProfile -ExecutionPolicy Bypass -File .\setup.ps1
```

If you use a different base path, add `-BaseDirectory <BASE_DIR>` to the command.

#### Manual Setup from Local Repo

1. Clone the repository, as in step 4 above
2. Follow the manual steps below

### Switches and notes

* `-SkipInstall` checks what's installed and installs nothing.
* `-NoLaunch` runs the setup but doesn't open VS Code or start the runner.
* Installing uses winget. If winget isn't available, install **App Installer** from the Microsoft Store first. Company policy can block installs, in which case the script stops and you'll need IT.
* If an install needs administrator rights, the script stops before installing anything and asks you to run it again from an Administrator PowerShell window.

### Change what gets installed

The settings are in `setup.json`, in the repository folder:

* Set an install's `"install"` to `true` to include it, or `false` to skip it.
* `"pinned"` sets the version. `"extensions"` lists the VS Code extensions to add.
* Save the file, then run `setup.ps1` again. It skips what's already installed.

## Manual setup

### 1. Install the tools

| Tool | Why | Check |
|---|---|---|
| **Node.js 24 or newer** | The lesson runner and the JavaScript samples | `node --version` |
| **Python 3.12** | The Python samples and their tests | `python --version` |
| **.NET SDK 10** | The C# samples | `dotnet --version` |
| **VS Code** | The editor, with the C# and Python extensions | |
| **Git** (optional) | Updating the repository | `git --version` |

Restart PowerShell after installing, so the new PATH is picked up.

### 2. Set up the Python environment

```pwsh
cd C:\Development\training\training-rest-apis
python -m venv .venv
.venv\Scripts\python.exe -m pip install --upgrade pip
.venv\Scripts\python.exe -m pip install -r requirements.txt
```

**Check:** `.venv\Scripts\python.exe -c "import fastapi, flask, pytest; print('ok')"` prints `ok`.

### 3. Install the lesson runner's packages

```pwsh
cd lesson-runner
npm install
```

**Check:** `npm test` finishes with a summary of passing tests. One existing test may fail in a fresh checkout; if it does, report which test it is.

### 4. Start the lesson runner

```pwsh
npm start
```

The window opens on the first lesson. The chapter tree is on the left.

## Troubleshooting

| What you see | What to do |
|---|---|
| `ModuleNotFoundError` in a Python sample | The package isn't in `.venv`. Repeat step 2, and run the sample with `.venv\Scripts\python.exe`. |
| `npm` can't find a package | Run `npm install` again inside `lesson-runner`. |
| A C# sample fails on its first run | It needs internet access to download NuGet packages. Try again when you're connected. |
| Lesson math or code colors are missing | Restart the runner with `npm start`. |
| Winget install fails | Install App Installer from the Microsoft Store, or ask IT if policy blocks it. |

If a problem isn't listed here, note the step you were on and the full error text, then report it. The first error is often the useful one.
