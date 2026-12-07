# CLAUDE.md

Guidance for Claude Code when working in this repository.

## What this is

One ASP.NET Core app on .NET 10 (`SampleApp/`, namespace `SampleApp`) plus its tests (`SampleApp.Tests/`), in the solution `SampleApp.slnx`. Features: Razor Pages UI, real weather forecasts from Open-Meteo served as a minimal API (`/weatherforecast`) and as an API controller (`/api/weatherforecast`), OpenAPI and Scalar, a gRPC Greeter service, Identity (SQLite), contact messages saved to SQLite, and a background worker. `readme.md` has the full URL list.

## Commands

```bash
dotnet build SampleApp.slnx                 # must stay at 0 warnings / 0 errors
dotnet test SampleApp.slnx                  # xUnit; app runs in memory, no ports needed
dotnet run --project SampleApp              # http://localhost:8080 (web), :8082 (gRPC, HTTP/2 only)
```

CI (`.github/workflows/build.yml`) restores, builds (Release) and tests `SampleApp.slnx` on pull requests to `main`.

## Layout and conventions

- **All app code lives in `SampleApp/`.** The test project is the only exception: it sits at the root because anything inside `SampleApp/` is compiled into the app.
- **Every namespace starts with `SampleApp`** (`SampleApp.Pages`, `SampleApp.Services`, ...). `Program` is `public partial class Program` with `public static void Main`, not top-level statements.
- **UI is Razor Pages only**: `.cshtml` + `.cshtml.cs` in `SampleApp/Pages/`, one layout in `Pages/Shared/_Layout.cshtml` (Identity UI uses it too). There is no Blazor (`.razor`), no MVC `Views/`, and no `Areas/`. Every page must be linked from both the navigation in `_Layout.cshtml` and the "All pages" list in `Index.cshtml`; `SampleApp.Tests/NavigationTests.cs` fails if one is missing. A feature with several pages gets a folder (`Pages/Weather/`, `Pages/Contact/`: `Index` plus the others), and pages use the default route from their path (no route templates after `@page`). Page scripts go in `wwwroot/js/` (for example `weather-api.js`, `max-words.js`), not inline `<script>` blocks.
- **All startup code is in `Program.cs`**: every service registration (`builder.Services.Add*`), the database migration, the request pipeline and the endpoint mapping, in that order and grouped by feature with a comment. Register new services there. Keep `Program` as `public partial class Program` with `public static void Main` (the tests use `WebApplicationFactory<Program>` and `Program.GrpcAddress`).
- **No fixed, sample or random data in the app.** Everything shown comes from a real source: the weather from Open-Meteo (`Services/OpenMeteoWeatherService`, cached), counts and messages from the database, and times from `TimeProvider` or the process. When a source fails, show an error (the APIs return 503); never fall back to made-up values. Fixed test inputs belong only in `SampleApp.Tests` (for example `OpenMeteoStub`).
- **Both weather APIs use `OpenMeteoWeatherService`.** Don't duplicate the forecast logic. The location is in the `Weather` section of `appsettings.json` (`WeatherOptions`, validated on start). Pages that show Open-Meteo data must show its attribution ("Weather data by Open-Meteo.com").
- **Weather pages don't call the app's own API.** `/Weather` (`Pages/Weather/Index`) gets the forecast from `OpenMeteoWeatherService` in its PageModel. `/Weather/Api` (`Pages/Weather/Api`) renders no data on the server; `wwwroot/js/weather-api.js` fetches `/weatherforecast` or `/api/weatherforecast` in the browser.
- **Package versions are pinned** (no `*` ranges). Dependabot proposes NuGet updates weekly, except major versions of Microsoft.AspNetCore.* / EF Core, which follow the TargetFramework (11.x needs net11.0).
- **Code analysis**: `.editorconfig` sets IDE0290, IDE0044, CA1873 and related rules to warning, and `EnforceCodeStyleInBuild` reports them in the build. Fix new warnings; don't suppress them. For example, wrap `logger.Log*` calls whose arguments do work in `if (logger.IsEnabled(...))` (CA1873), and prefer primary constructors (IDE0290). EF Core migrations are marked as generated code.
- **Code style** (also warnings in `.editorconfig`): block-scoped namespaces (`namespace SampleApp.X { ... }`, IDE0160); block bodies for methods (`{ return ...; }`, not `=>`, IDE0022); no `=>` properties (IDE0025). A computed value is a method (`ShowRequestId()`, `RunCount()`), called with `()` in `.cshtml` too. Keep a property only where it must be one, without `=>` or `get { return }`: `WeatherForecast.TemperatureF` is set by the `TemperatureC` setter so it stays in the API JSON, and the `DbSet`s are `{ get; set; } = null!;` for EF Core. Properties initialized with `=` stay as they are. Lambdas still use `=>`.
- **Libraries in `wwwroot/lib`**: the layout and `_ValidationScriptsPartial` load the non-minified files in Development and the `.min` files otherwise (`<environment>` tag helpers).

## Configuration

- `SampleApp/appsettings.json` defines the Kestrel endpoints on all interfaces (`http://*:8080` as `Http`, and `http://*:8082` as `Grpc` with `Protocols: Http2`, because gRPC without TLS needs an HTTP/2-only port). `appsettings.Development.json` overrides both URLs with `localhost`.
- HTTPS redirection and HSTS run only when `HTTPS_PORT` (`ASPNETCORE_HTTPS_PORT`) is set (`Program.HttpsPortKey`). The app itself serves only HTTP. The Greeter page's gRPC client calls the Kestrel `Grpc` endpoint (`Program.GrpcAddress`; `*` becomes `localhost`), unless `GRPC_URL` is set.
- The Kestrel config overrides `ASPNETCORE_URLS`/`ASPNETCORE_HTTP_PORTS`. The warning "Overriding address(es) 'http://*:8080'" at startup is expected in this container.
- SQLite `SampleApp/app.db` holds Identity users, `ContactMessages` and `Greetings`. Migrations run on startup in every environment (in `Program.cs`). `app.db` is git-ignored: delete it after manual runs and never commit it.
- To change the model, add a migration: `dotnet ef migrations add <Name> --project SampleApp --output-dir Data/Migrations` (the tool is installed with `dotnet tool install --global dotnet-ef`). SQLite can't `ORDER BY` a `DateTimeOffset`, so sort by `Id`.
- Contact messages contain personal data: `/Contact/Messages` requires sign-in, and logs record only the message ID.

## Testing notes

- `SampleApp.Tests/SampleAppFactory.cs` (a `WebApplicationFactory<Program>`) uses a temporary SQLite file, replaces Open-Meteo with `OpenMeteoStub`, and routes the gRPC client calls to the in-memory `TestServer`. Reuse it for new integration tests. `WeatherUnavailableFactory` makes Open-Meteo fail.
- Tests share one factory (and database) per class, so use unique values (for example a GUID) when a test counts records.
- To POST a Razor Pages form in tests, use `HtmlForms.PostFormAsync`, which fetches the antiforgery token first.
- To check the real app (ports 8080/8082), run `SampleApp/bin/Debug/net10.0/SampleApp.dll` in the background and use `curl`. gRPC works with `curl --http2-prior-knowledge`. Stop it by PID. Don't use `pkill -f SampleApp.dll`: it also matches and kills the calling shell.

## Gotchas

- The gRPC C# namespace is `SampleApp.Greet` (`option csharp_namespace` in `Protos/greet.proto`). Don't use `SampleApp.Grpc`: inside `SampleApp` it would shadow `Grpc.Core`.
- `greet.proto` uses `GrpcServices="Both"` because the Greeter page needs the client. If VS Code reports CS0426/CS8795 for generated code while `dotnet build` succeeds, the C# extension is stale. Restart the language server or reload the window.
- `InterceptorsNamespaces` in the csproj lists the namespaces of the minimal API generator and the configuration binding generator (`BindingExtensions.g.cs`). If VS Code reports CS9137 for another generated file, add the namespace named in the message there.
- In this Codespace, `origin` is the user's fork (`sakecrystal/dotnet-codespaces`) and `upstream` is `github/dotnet-codespaces`. Push only to `origin`, and only when asked.
- `vscode-local-extensions/` holds local VS Code extensions (vsix + unpacked). `install.sh` runs from the devcontainer's `postAttachCommand`. These aren't app code.
