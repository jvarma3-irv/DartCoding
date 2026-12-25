using Microsoft.AspNetCore.Mvc;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace WeatherBackendAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class WeatherController : ControllerBase
    {
        private const double DallasLatitude = 32.78;
        private const double DallasLongitude = 96.8;
        private const string DailyFields =
            "temperature_2m_min,temperature_2m_max,precipitation_sum";

        private readonly HttpClient _httpClient;
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<WeatherController> _logger;

        public WeatherController(IHttpClientFactory httpClientFactory, IWebHostEnvironment environment, ILogger<WeatherController> logger)
        {
            _httpClient = httpClientFactory.CreateClient("OpenMeteo");
            _environment = environment;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Get(CancellationToken cancellationToken)
        {
            var datesFilePath = Path.Combine(_environment.ContentRootPath, "dates.txt");
            var outputDirectory = Path.Combine(
                _environment.ContentRootPath,
                "weather-data");

            var errors = new List<string>();
            var processedDates = new List<string>();
            var skippedDates = new List<string>();
            var weatherResults = new List<object>();

            if (!System.IO.File.Exists(datesFilePath))
            {
                return Ok(new
                {
                    message = "dates.txt was not found.",
                    processedDates,
                    skippedDates,
                    errors = new[] { $"File not found: {datesFilePath}" }
                });
            }

            Directory.CreateDirectory(outputDirectory);

            string[] dateLines;

            try
            {
                dateLines = await System.IO.File.ReadAllLinesAsync(
                    datesFilePath,
                    cancellationToken);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Unable to read dates.txt.");

                return Ok(new
                {
                    message = "Unable to read dates.txt.",
                    processedDates,
                    skippedDates,
                    errors = new[] { exception.Message }
                });
            }

            var dates = new HashSet<DateOnly>();

            foreach (var line in dateLines)
            {
                var value = line.Trim();

                if (string.IsNullOrWhiteSpace(value))
                {
                    continue;
                }

                if (!TryParseDate(value, out var date))
                {
                    errors.Add($"Invalid date '{value}'.");
                    continue;
                }

                dates.Add(date);
            }

            foreach (var date in dates.OrderBy(date => date))
            {
                cancellationToken.ThrowIfCancellationRequested();

                var isoDate = date.ToString(
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture);

                var outputFilePath = Path.Combine(
                    outputDirectory,
                    $"{isoDate}.json");

                if (System.IO.File.Exists(outputFilePath))
                {
                    try
                    {
                        var storedResponse = await System.IO.File.ReadAllTextAsync(
                            outputFilePath,
                            cancellationToken);

                        using var storedDocument = JsonDocument.Parse(storedResponse);

                        weatherResults.Add(new
                        {
                            date = isoDate,
                            response = storedDocument.RootElement.Clone(),
                            source = "stored"
                        });

                        skippedDates.Add(isoDate);
                    }
                    catch (Exception exception) when (
                        exception is IOException or JsonException)
                    {
                        errors.Add($"{isoDate}: Unable to read stored JSON - {exception.Message}");
                    }

                    continue;
                }

                try
                {
                    var requestUrl =
                        $"v1/archive" +
                        $"?latitude={DallasLatitude.ToString(CultureInfo.InvariantCulture)}" +
                        $"&longitude={DallasLongitude.ToString(CultureInfo.InvariantCulture)}" +
                        $"&start_date={isoDate}" +
                        $"&end_date={isoDate}" +
                        $"&daily={Uri.EscapeDataString(DailyFields)}" +
                        "&timezone=America%2FChicago";

                    using var response = await _httpClient.GetAsync(
                        requestUrl,
                        cancellationToken);

                    var responseContent = await response.Content.ReadAsStringAsync(
                        cancellationToken);

                    if (!response.IsSuccessStatusCode)
                    {
                        errors.Add(
                            $"{isoDate}: Open-Meteo returned " +
                            $"{(int)response.StatusCode} {response.ReasonPhrase}.");

                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(responseContent))
                    {
                        errors.Add($"{isoDate}: Open-Meteo returned an empty response.");
                        continue;
                    }

                    using var document = JsonDocument.Parse(responseContent);

                    if (!HasWeatherDataForDate(document.RootElement, isoDate))
                    {
                        errors.Add($"{isoDate}: No weather data was returned.");
                        continue;
                    }

                    await System.IO.File.WriteAllTextAsync(
                        outputFilePath,
                        responseContent,
                        cancellationToken);

                    weatherResults.Add(new
                    {
                        date = isoDate,
                        response = document.RootElement.Clone(),
                        source = "api"
                    });

                    processedDates.Add(isoDate);
                }
                catch (HttpRequestException exception)
                {
                    _logger.LogWarning(
                        exception,
                        "Network error while requesting weather for {Date}.",
                        isoDate);

                    errors.Add($"{isoDate}: Network error - {exception.Message}");
                }
                catch (JsonException exception)
                {
                    _logger.LogWarning(
                        exception,
                        "Invalid JSON returned for {Date}.",
                        isoDate);

                    errors.Add($"{isoDate}: Invalid API response - {exception.Message}");
                }
                catch (IOException exception)
                {
                    _logger.LogWarning(
                        exception,
                        "Unable to save weather data for {Date}.",
                        isoDate);

                    errors.Add($"{isoDate}: File error - {exception.Message}");
                }
            }

            return Ok(new
            {
                message = "Weather data processing completed.",
                results = weatherResults,
                processedDates,
                skippedDates,
                errors
            });
        }


        // GET: api/<WeatherController>
        //[HttpGet("forecastfordefaults")]
        //public async Task<IActionResult> Get(
        //    [FromQuery] double latitude = 32.78,
        //    [FromQuery] double longitude = 96.8,
        //    [FromQuery(Name = "start_date")] string startDate = "2021-02-27",
        //    [FromQuery(Name = "end_date")] string endDate = "2021-02-27",
        //    [FromQuery] string daily = "temperature_2m_max,temperature_2m_min,precipitation_sum",
        //    [FromQuery] string timezone = "auto",
        //    CancellationToken cancellationToken = default)
        //{
        //    var requestUrl =
        //        $"v1/archive" +
        //        $"?latitude={latitude}" +
        //        $"&longitude={longitude}" +
        //        $"&start_date={Uri.EscapeDataString(startDate)}" +
        //        $"&end_date={Uri.EscapeDataString(endDate)}" +
        //        $"&daily={Uri.EscapeDataString(daily)}" +
        //        $"&timezone={Uri.EscapeDataString(timezone)}";

            
        //    using var response = await _httpClient.GetAsync(requestUrl, cancellationToken);
        //    var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

        //    return new ContentResult
        //    {
        //        StatusCode = (int)response.StatusCode,
        //        ContentType = "application/json",
        //        Content = responseContent
        //    };
        //}


        private static bool TryParseDate(string value, out DateOnly date)
        {
            var formats = new[]
            {
                "yyyy-MM-dd",
                "yyyy/MM/dd",
                "MM/dd/yyyy",
                "M/d/yyyy",
                "MM-dd-yyyy",
                "M-d-yyyy",
                "dd/MM/yyyy",
                "d/M/yyyy",
                "dd-MM-yyyy",
                "d-M-yyyy"
            };

            return DateOnly.TryParseExact(
                value,
                formats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out date);
        }

        private static bool HasWeatherDataForDate(
            JsonElement root,
            string requestedDate)
        {
            if (!root.TryGetProperty("daily", out var daily) ||
                daily.ValueKind != JsonValueKind.Object ||
                !daily.TryGetProperty("time", out var times) ||
                times.ValueKind != JsonValueKind.Array)
            {
                return false;
            }

            return times.EnumerateArray().Any(
                item => item.GetString() == requestedDate);
        }


    }
}
