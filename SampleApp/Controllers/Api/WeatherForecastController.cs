using Microsoft.AspNetCore.Mvc;
using SampleApp.Data;
using SampleApp.Services;

namespace SampleApp.Controllers.Api
{
    [ApiController]
    [Route("api/[controller]")]
    public class WeatherForecastController(OpenMeteoWeatherService weather) : ControllerBase
    {
        /// <summary>The real daily forecast for the configured location (from Open-Meteo).</summary>
        [HttpGet(Name = "GetWeatherForecastFromController")]
        [ProducesResponseType<WeatherReport>(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
        public async Task<ActionResult<WeatherReport>> Get(CancellationToken cancellationToken)
        {
            try
            {
                return await weather.GetReportAsync(cancellationToken);
            }
            catch (WeatherUnavailableException ex)
            {
                return Problem(ex.Message, statusCode: StatusCodes.Status503ServiceUnavailable);
            }
        }
    }
}
