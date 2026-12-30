using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using StudyHub.Api.Services;

namespace StudyHub.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ExploreController(PublicApiClient publicApi) : ControllerBase
{
    // Open-Meteo: current weather
    [HttpGet("weather")]
    public async Task<IActionResult> Weather([FromQuery] double? latitude, [FromQuery] double? longitude, CancellationToken ct)
    {
        if (!ValidCoordinates(latitude, longitude)) return Invalid("Latitude must be -90 to 90 and longitude -180 to 180.");
        var url = FormattableString.Invariant($"https://api.open-meteo.com/v1/forecast?latitude={latitude}&longitude={longitude}&current=temperature_2m,wind_speed_10m,weather_code");
        return await CallProvider("Open-Meteo", url, ct);
    }

    [HttpGet("forecast")]
    public async Task<IActionResult> Forecast([FromQuery] double? latitude, [FromQuery] double? longitude, [FromQuery] int days = 3, CancellationToken ct = default)
    {
        if (!ValidCoordinates(latitude, longitude) || days is < 1 or > 7)
            return Invalid("Invalid coordinates or forecast days (1–7).");
        var url = FormattableString.Invariant($"https://api.open-meteo.com/v1/forecast?latitude={latitude}&longitude={longitude}&daily=temperature_2m_max,temperature_2m_min,weather_code&timezone=auto&forecast_days={days}");
        return await CallProvider("Open-Meteo", url, ct);
    }

    // Open Library: book search. Cap result size and encode the query.
    [HttpGet("books")]
    public async Task<IActionResult> Books([FromQuery] string? q, [FromQuery] int limit = 5, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(q) || q.Trim().Length is < 2 or > 100 || limit is < 1 or > 20)
            return Invalid("Provide a search term of 2–100 characters and a limit of 1–20.");
        return await CallProvider("Open Library",
            $"https://openlibrary.org/search.json?q={Uri.EscapeDataString(q.Trim())}&fields=key,title,author_name,first_publish_year&limit={limit}", ct);
    }

    // Frankfurter: published reference rates, not live trading prices.
    [HttpGet("rates")]
    public async Task<IActionResult> Rates([FromQuery] string from = "USD", [FromQuery] string to = "EUR", CancellationToken ct = default)
    {
        if (!CurrencyCode(from) || !CurrencyCode(to) || from.Equals(to, StringComparison.OrdinalIgnoreCase))
            return Invalid("Provide two different three-letter currency codes.");
        return await CallProvider("Frankfurter", RateUrl(from, to), ct);
    }

    [HttpGet("convert")]
    public async Task<IActionResult> ConvertCurrency([FromQuery] decimal amount, [FromQuery] string from = "USD",
        [FromQuery] string to = "EUR", CancellationToken ct = default)
    {
        if (amount <= 0 || amount > 1_000_000_000 || !CurrencyCode(from) || !CurrencyCode(to) ||
            from.Equals(to, StringComparison.OrdinalIgnoreCase))
            return Invalid("Amount must be positive and at most one billion; currencies must be distinct three-letter codes.");

        var result = await publicApi.GetAsync(RateUrl(from, to), ct);
        if (result.StatusCode != 200) return ProviderError(result);
        var data = result.Data!.Value;
        if (data.ValueKind != JsonValueKind.Object || !data.TryGetProperty("rate", out var rateElement) ||
            rateElement.ValueKind != JsonValueKind.Number || !rateElement.TryGetDecimal(out var rate) ||
            rate <= 0 || rate > 1_000_000_000 || !data.TryGetProperty("date", out var date))
            return Problem(statusCode: 502, title: "Unexpected exchange-rate response");

        return Ok(new { source = "Frankfurter", date, from = from.ToUpperInvariant(),
            to = to.ToUpperInvariant(), amount, rate, converted = decimal.Round(amount * rate, 2) });
    }

    // Nager.Holidays public calendar (community v4).
    [HttpGet("holidays")]
    public async Task<IActionResult> Holidays([FromQuery] string country = "US", [FromQuery] int? year = null, CancellationToken ct = default)
    {
        int selectedYear = year ?? DateTime.UtcNow.Year;
        if (string.IsNullOrWhiteSpace(country) || !Regex.IsMatch(country, "^[A-Za-z]{2}$") ||
            selectedYear < DateTime.UtcNow.Year || selectedYear > DateTime.UtcNow.Year + 5)
            return Invalid("Provide a two-letter country code and a year from the current year to five years ahead.");
        return await CallProvider("Nager.Holidays",
            $"https://nagerholidays.com/api/v4/Holidays/{country.ToUpperInvariant()}/{selectedYear}", ct);
    }

    private static bool ValidCoordinates(double? latitude, double? longitude) =>
        latitude.HasValue && longitude.HasValue && double.IsFinite(latitude.Value) && double.IsFinite(longitude.Value) &&
        latitude is >= -90 and <= 90 && longitude is >= -180 and <= 180;

    private static bool CurrencyCode(string value) => Regex.IsMatch(value ?? "", "^[A-Za-z]{3}$");

    private static string RateUrl(string from, string to) =>
        $"https://api.frankfurter.dev/v2/rate/{from.ToUpperInvariant()}/{to.ToUpperInvariant()}";

    private IActionResult Invalid(string message) => Problem(statusCode: 400, title: "Invalid input", detail: message);

    private IActionResult ProviderError(PublicApiResult result) =>
        Problem(statusCode: result.StatusCode, title: result.Error);

    private async Task<IActionResult> CallProvider(string source, string url, CancellationToken ct)
    {
        var result = await publicApi.GetAsync(url, ct);
        return result.StatusCode == 200 ? Ok(new { source, data = result.Data }) : ProviderError(result);
    }
}
