# GitHub Codespaces ♥️ C#

Want to try out C# for web development? 

This repo builds a single ASP.NET Core app that combines a Weather API, OpenAPI integration to test with [Scalar](https://learn.microsoft.com/aspnet/core/fundamentals/openapi/using-openapi-documents?view=aspnetcore-10.0#use-scalar-for-interactive-api-documentation), and Razor Pages that display the data (.NET/C#).

Where you go from here is up to you!

### Project layout

```
SampleApp.slnx            Solution
SampleApp/
  SampleApp.csproj        The one web project (namespace: SampleApp)
  Program.cs              Startup: Razor Pages, Weather API, OpenAPI/Scalar, gRPC, Identity, background worker
  Pages/                  Razor Pages: Index, Privacy, Weather, WeatherApi, Greeter, Worker, Contact, Error, Shared/
  Validation/             Custom validation attributes (MaxWords)
  Controllers/Api/        Web API controller (/api/weatherforecast)
  Data/                   WeatherForecast, HTTP client for the Weather page, ApplicationDbContext + EF Core migrations
  Protos/, Services/      gRPC Greeter service, background Worker
  wwwroot/                Static files
```

| URL | What it is |
| --- | --- |
| `/` | Home page |
| `/weather` | Weather page (Razor Pages) that calls the Weather API |
| `/weather/api` | Weather page that calls the API controller |
| `/Greeter` | Page that calls the gRPC Greeter service |
| `/Worker` | Status of the background worker |
| `/Contact` | Contact form (jQuery Validation + additional-methods.js, server-side checks) |
| `/weatherforecast` | Weather API, minimal API (JSON) |
| `/api/weatherforecast` | Weather API, controller (JSON) |
| `/Identity/Account/Register`, `/Identity/Account/Login` | User registration and login (also linked from the site header) |
| `/scalar` | Scalar API UI (Development only) |
| `/openapi/v1.json` | OpenAPI document (Development only) |
| `http://localhost:8082` `greet.Greeter/SayHello` | gRPC service (HTTP/2 only) |

Ports are set under `Kestrel:Endpoints` in `SampleApp/appsettings.json`: 8080 for the web app, 8082 for gRPC. The weather pages call the API at `WEATHER_URL` (default `http://localhost:8080`) and the Greeter page calls gRPC at `GRPC_URL` (default `http://localhost:8082`), so change them too if you change the ports.

Identity stores users in SQLite (`SampleApp/app.db`). In Development, the database is created by EF Core migrations on startup, and it is git-ignored. No email sender is configured, so after registering, use the "Click here to confirm your account" link on the confirmation page.

A background worker (`Services/Worker.cs`) writes a log line every minute.

### Local VS Code extensions

`vscode-local-extensions/` contains three VS Code extensions that are not on the Marketplace: Debug Console Summary, Explorer Name Colors and VSIX Viewer. In a Codespace or Dev Container, they are installed when VS Code attaches (`postAttachCommand` runs `vscode-local-extensions/install.sh`). Reload the window once to activate them. On Windows, run `vscode-local-extensions/install.cmd`. Their project-specific settings are in `.vscode/settings.json`.

From a terminal, run it with `dotnet run --project SampleApp`.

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

3. Open **/weather** to see the Weather page, or **/scalar** for Scalar. On Scalar, pick the weather API and click "Test Request" to call and test it.

![A website showing weather](images/BlazorApp.png)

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
