# GitHub Codespaces ♥️ C#

Want to try out C# for web development? 

This repo builds a single ASP.NET Core app (.NET 10, C#) that shows several ways to build a web app in one place:

- **Razor Pages** for every screen, with one shared layout
- **Real weather forecasts** from [Open-Meteo](https://open-meteo.com/) (Tokyo by default), served as a minimal API and as an API controller, documented with OpenAPI and [Scalar](https://learn.microsoft.com/aspnet/core/fundamentals/openapi/using-openapi-documents?view=aspnetcore-10.0#use-scalar-for-interactive-api-documentation)
- **gRPC**: a Greeter service that records each greeting and replies with the real count and server time, and a page that calls it
- **Login and registration** with ASP.NET Core Identity and SQLite
- **A background worker** and a page that shows its status
- **A contact form** validated in the browser (jQuery Validation) and on the server, with messages saved to the database

Where you go from here is up to you!

### Project layout

```
SampleApp.slnx              Solution (the app and its tests)
SampleApp/
  SampleApp.csproj          The web project (namespace: SampleApp)
  Program.cs                Startup: every service registration, the request pipeline and the endpoints
  Pages/                    Razor Pages: Index, Privacy, Greeter, Worker, Error, Weather/ (Index, Api), Contact/ (Index, Messages), Shared/
  Controllers/Api/          Web API controller (/api/weatherforecast)
  Services/                 OpenMeteoWeatherService (+ WeatherOptions, WMO weather codes), gRPC GreeterService, background Worker + WorkerStatus
  Data/                     WeatherForecast/WeatherReport, ApplicationDbContext + DatabaseCounts + EF Core migrations
  Protos/                   gRPC contract (greet.proto)
  Validation/               Custom validation attributes (MaxWords)
  SampleApp.http            Sample HTTP requests for the APIs and pages
  wwwroot/                  Static files (js/weather-api.js, js/max-words.js, lib/)
SampleApp.Tests/            xUnit tests: unit tests and in-memory integration tests of every page and API
vscode-local-extensions/    Local VS Code extensions (see below)
```

| URL | What it is |
| --- | --- |
| `/` | Home: live dashboard (today's weather, record counts, app and worker status) |
| `/Weather` | Weather forecast page, rendered on the server from Open-Meteo |
| `/Weather/Api` | Page that calls `/weatherforecast` or `/api/weatherforecast` from the browser and shows the JSON |
| `/Greeter` | Page that calls the gRPC Greeter service |
| `/Worker` | Status of the background worker |
| `/Contact` | Contact form (jQuery Validation + additional-methods.js, server-side checks); messages are saved |
| `/Contact/Messages` | Saved contact messages (sign-in required) |
| `/weatherforecast` | Weather forecast, minimal API (JSON; 503 if Open-Meteo is unavailable) |
| `/api/weatherforecast` | Weather forecast, API controller (JSON; 503 if Open-Meteo is unavailable) |
| `/Identity/Account/Register`, `/Identity/Account/Login` | User registration and login (also linked from the site header) |
| `/scalar` | Scalar API UI (Development only) |
| `/openapi/v1.json` | OpenAPI document (Development only) |
| `http://localhost:8082` `greet.Greeter/SayHello` | gRPC service (HTTP/2 only) |

### Configuration

Ports are set under `Kestrel:Endpoints`: 8080 for the web app, 8082 for gRPC. `SampleApp/appsettings.json` listens on all network interfaces (for containers and servers), and `appsettings.Development.json` limits this to `localhost` while developing. The Greeter page calls this app's own gRPC endpoint (`Kestrel:Endpoints:Grpc:Url`, with `*` replaced by `localhost`), so changing the port there is enough. Set `GRPC_URL` only to call a Greeter service somewhere else.

The weather comes from the [Open-Meteo forecast API](https://open-meteo.com/en/docs) (free for non-commercial use, no API key, data under CC BY 4.0). The location and number of days are set in the `Weather` section of `SampleApp/appsettings.json` (`Location`, `Latitude`, `Longitude`, `TimeZone`, `Days`). Forecasts are cached for `CacheMinutes` (10). If Open-Meteo can't be reached, the APIs return 503 and the pages show an error; the app never shows made-up values.

The SQLite database (`SampleApp/app.db`) stores the Identity users, the contact messages and the gRPC greetings. The database is created and updated by EF Core migrations when the app starts (in every environment), and it is git-ignored. No email sender is configured, so after registering, use the "Click here to confirm your account" link on the confirmation page.

The app serves plain HTTP. HTTPS redirection and HSTS are turned on only when an HTTPS port is configured with the `ASPNETCORE_HTTPS_PORT` environment variable (for example behind a TLS reverse proxy).

A background worker (`Services/Worker.cs`) writes a log line every minute.

### Run and test from a terminal

```bash
dotnet run --project SampleApp      # then open http://localhost:8080
dotnet test SampleApp.slnx          # runs SampleApp.Tests
```

The tests start the app in memory (no ports needed) with a temporary database, so they don't touch `SampleApp/app.db`. Open-Meteo is replaced by a stub (`SampleApp.Tests/OpenMeteoStub.cs`) so the tests run offline. GitHub Actions builds and tests the solution on every pull request (`.github/workflows/build.yml`). Dependabot checks the GitHub Actions and NuGet packages weekly (`.github/dependabot.yml`).

Code-style and code-quality rules (for example IDE0290, IDE0044 and CA1873) are set as warnings in `.editorconfig`. They appear in VS Code's Problems panel and in `dotnet build`.

### Local VS Code extensions

`vscode-local-extensions/` contains three VS Code extensions that are not on the Marketplace: Debug Console Summary, Explorer Name Colors and VSIX Viewer. In a Codespace or Dev Container, they are installed when VS Code attaches (`postAttachCommand` runs `vscode-local-extensions/install.sh`). Reload the window once to activate them. On Windows, run `vscode-local-extensions/install.cmd`. Their project-specific settings are in `.vscode/settings.json`.

Everything you do here is contained within this one codespace. There is no repository on GitHub yet. If and when you’re ready you can click "Publish Branch" and we’ll create your repository and push up your project. If you were just exploring then and have no further need for this code then you can simply delete your codespace and it's gone forever.

### Run Options

[![Open in GitHub Codespaces](https://img.shields.io/static/v1?style=for-the-badge&label=GitHub+Codespaces&message=Open&color=lightgrey&logo=github)](https://codespaces.new/github/dotnet-codespaces)
[![Open in Dev Container](https://img.shields.io/static/v1?style=for-the-badge&label=Dev+Container&message=Open&color=blue&logo=visualstudiocode)](https://vscode.dev/redirect?url=vscode://ms-vscode-remote.remote-containers/cloneInVolume?url=https://github.com/github/dotnet-codespaces)

You can also run this repository locally by following these instructions: 
1. Clone the repo to your local machine `git clone https://github.com/github/dotnet-codespaces`
1. Open repo in VS Code

## Getting started

1. **📤 One-click setup**: [Open a new Codespace](https://codespaces.new/github/dotnet-codespaces), giving you a fully configured cloud developer environment.
2. **▶️ Run, one-click again**: Use VS Code's built-in *Run* command with the **SampleApp** configuration and open the forwarded port *8080* in your browser.

![Debug menu in VS Code showing the run configuration](images/RunAll.png)

3. Open **/Weather** to see the Weather page, or **/scalar** for Scalar. On Scalar, pick the weather API and click "Test Request" to call and test it.

![A website showing weather (screenshot from an earlier version of the app)](images/BlazorApp.png)

!["UI showing testing an API"](images/scalar.png)


4. **🔄 Iterate quickly:** Codespaces updates the server on each save, and VS Code's debugger lets you dig into the code execution.

5. To stop running, return to VS Code, and click Stop in the debug toolbar.

![VS Code stop debugging](images/StopRun.png)


## Contributing

This project welcomes contributions and suggestions.  Most contributions require you to agree to a
Contributor License Agreement (CLA) declaring that you have the right to, and actually do, grant us
the rights to use your contribution. For details, visit https://cla.opensource.microsoft.com.

When you submit a pull request, a CLA bot will automatically determine whether you need to provide
a CLA and decorate the PR appropriately (e.g., status check, comment). Simply follow the instructions
provided by the bot. You will only need to do this once across all repos using our CLA.

This project has adopted the [Microsoft Open Source Code of Conduct](https://opensource.microsoft.com/codeofconduct/).
For more information see the [Code of Conduct FAQ](https://opensource.microsoft.com/codeofconduct/faq/) or
contact [opencode@microsoft.com](mailto:opencode@microsoft.com) with any additional questions or comments.

## Trademarks

This project may contain trademarks or logos for projects, products, or services. Authorized use of Microsoft 
trademarks or logos is subject to and must follow 
[Microsoft's Trademark & Brand Guidelines](https://www.microsoft.com/en-us/legal/intellectualproperty/trademarks/usage/general).
Use of Microsoft trademarks or logos in modified versions of this project must not cause confusion or imply Microsoft sponsorship.
Any use of third-party trademarks or logos are subject to those third-party's policies.
