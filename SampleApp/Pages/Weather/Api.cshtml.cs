using Microsoft.AspNetCore.Mvc.RazorPages;

namespace SampleApp.Pages.Weather
{
    /// <summary>
    /// Calls the two weather APIs from the browser (wwwroot/js/weather-api.js) and shows their JSON,
    /// the way an API client would use them. The page itself loads no data on the server.
    /// </summary>
    public class WeatherApiModel : PageModel
    {
        public void OnGet()
        {
        }
    }
}
