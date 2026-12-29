# Deploying the ASP.NET Core MVC Host

The code you have written runs on your own machine. A real server adds a few things around it, and most of them don't touch the controllers at all. This step makes one change to the code and explains the rest.

The complete files for this step are in the Complete files lesson after this one.

## Read the address from the environment

```csharp
string host = Environment.GetEnvironmentVariable("HOST") ?? "127.0.0.1";
string port = Environment.GetEnvironmentVariable("PORT") ?? "5000";
builder.WebHost.UseUrls($"http://{host}:{port}");
```

* `Environment.GetEnvironmentVariable` reads a setting from the environment the server starts in. It returns `null` when the setting isn't there.
* `??` uses the value on the right when the setting is missing. Without any settings, the host still listens on `127.0.0.1` port 5000.
* `UseUrls` tells Kestrel, the web server inside ASP.NET Core, where to listen. It must be set before `Build`, as it is here.
* On a real server, `HOST` is usually set to an address other than `127.0.0.1`, so the server can take requests from outside the machine.

## Publish the app

```pwsh
dotnet publish -c Release -o .\publish
```

* `dotnet publish` builds the app for running, not for debugging. The output folder holds everything the server needs.
* The lessons use `dotnet run`, which builds and starts the app in one step. A real server runs the published files instead.

## What a real server changes

* **Hosting.** The app runs on a machine someone else manages, such as a virtual machine, a container platform or a Windows service host. Your code stays the same, but where it runs and how it's started don't.
* **Configuration.** Settings such as the port, the host and any secrets come from the environment, so the same code can run in several places. ASP.NET Core also reads `ASPNETCORE_ENVIRONMENT`, which should be `Production` on a real server.
* **Developer features.** Development mode shows detailed error pages. Setting `ASPNETCORE_ENVIRONMENT` to `Production` keeps those pages off.
* **The process that keeps it running.** A server process needs a manager to restart it after a crash and after a reboot. Tools such as systemd, a Windows service, or a container platform do that job.
* **A reverse proxy.** Many real servers put a proxy in front of Kestrel. The proxy takes HTTPS, handles the public address, and forwards each request to the app. ASP.NET Core needs its forwarded-headers middleware to see the original address.
* **Public docs.** The `/docs` page shows every route to anyone who can reach the server. A real server can keep the page behind a login, or leave Swagger out of the publish.
* **Storage.** The store in this course lives in memory, so every quote is lost when the process restarts. A real server keeps quotes in a database. The controllers don't change, but the store does.

The lessons run this code the way it's written here, so the runner doesn't start a process manager or a proxy for you. Those are the parts you set up on the real server.

## Try it

Stop the server, then start it with a different port in a pwsh window in your project folder:

```pwsh
$env:PORT = "5050"
dotnet run
```

Open [http://localhost:5050/ping](http://localhost:5050/ping) in your browser. Then clear the setting with `Remove-Item Env:PORT`, so later steps use port 5000 again.

## Check it automatically

With the server running on the default port, run `dotnet test` in a second pwsh window, or click the **Test** button in the lesson runner.
