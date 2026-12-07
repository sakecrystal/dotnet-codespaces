using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace SampleApp.Tests
{
    /// <summary>Every page must be reachable from both the shared navigation (_Layout) and the home page (Index).</summary>
    public partial class NavigationTests(SampleAppFactory factory) : IClassFixture<SampleAppFactory>
    {
        // Other things to reach that aren't Razor Pages of the app itself.
        private static readonly string[] OtherLinks =
        [
            "/weatherforecast",
            "/api/weatherforecast",
            "/scalar",
            "/openapi/v1.json",
        ];

        [GeneratedRegex("href=\"([^\"#?]*)")]
        private static partial Regex HrefRegex();

        [Fact]
        public async Task Navigation_links_to_every_page()
        {
            // Use a page other than Index so only the layout's header is checked.
            var html = await factory.CreateClient().GetStringAsync("/Privacy");

            AssertLinksToEverything(Section(html, "<header", "</header>"), "the navigation (_Layout.cshtml)");
            Assert.Contains("/Identity/Account/Login", html);      // _LoginPartial (signed out)
            Assert.Contains("/Identity/Account/Register", html);
        }

        [Fact]
        public async Task Home_page_links_to_every_page()
        {
            var html = await factory.CreateClient().GetStringAsync("/");
            var main = Section(html, "<main", "</main>");

            AssertLinksToEverything(main, "the home page body (Index.cshtml)");
            Assert.Contains("/Identity/Account/Login", main);
            Assert.Contains("/Identity/Account/Register", main);
            Assert.Contains("/Identity/Account/Manage", main);
        }

        private void AssertLinksToEverything(string html, string where)
        {
            var links = HrefRegex().Matches(html).Select(m => m.Groups[1].Value).ToHashSet(StringComparer.OrdinalIgnoreCase);

            var missing = AppPages()
                .Where(routes => !routes.Any(links.Contains))
                .Select(routes => routes[0])
                .Concat(OtherLinks.Where(link => !links.Contains(link)))
                .ToList();

            Assert.True(missing.Count == 0, $"Not linked from {where}: {string.Join(", ", missing)}");
        }

        /// <summary>The URLs of each Razor page in the app (not the Identity UI area), discovered from routing.</summary>
        private List<string[]> AppPages()
        {
            var endpoints = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>();
            var pages = endpoints
                .Select(e => (Endpoint: e, Page: e.Metadata.GetMetadata<PageActionDescriptor>()))
                .Where(x => x.Page is not null && string.IsNullOrEmpty(x.Page.AreaName))
                .GroupBy(x => x.Page!.ViewEnginePath)
                .Select(g => g.Select(x => "/" + x.Endpoint.RoutePattern.RawText).ToArray())
                .ToList();

            Assert.NotEmpty(pages);
            return pages;
        }

        private static string Section(string html, string start, string end)
        {
            var from = html.IndexOf(start, StringComparison.Ordinal);
            var to = html.IndexOf(end, from, StringComparison.Ordinal);
            Assert.True(from >= 0 && to > from, $"Section {start} not found");
            return html[from..to];
        }
    }
}
