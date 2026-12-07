using System.Net;
using System.Text.RegularExpressions;

namespace SampleApp.Tests
{
    /// <summary>Helpers for posting Razor Pages forms (which require an antiforgery token).</summary>
    internal static partial class HtmlForms
    {
        [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
        private static partial Regex AntiforgeryTokenRegex();

        /// <summary>GETs <paramref name="url"/>, then POSTs <paramref name="fields"/> with the page's antiforgery token.</summary>
        public static async Task<HttpResponseMessage> PostFormAsync(
            HttpClient client, string url, IDictionary<string, string> fields)
        {
            var page = await client.GetStringAsync(url);
            var match = AntiforgeryTokenRegex().Match(page);
            Assert.True(match.Success, $"No antiforgery token found on {url}");

            var form = new Dictionary<string, string>(fields)
            {
                ["__RequestVerificationToken"] = WebUtility.HtmlDecode(match.Groups[1].Value)
            };
            return await client.PostAsync(url, new FormUrlEncodedContent(form));
        }
    }
}
