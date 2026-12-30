using System.Net;
using System.Text.Json;

namespace StudyHub.Api.Services;

public sealed record PublicApiResult(int StatusCode, JsonElement? Data, string? Error);

public sealed class PublicApiClient(HttpClient client)
{
    // All addresses come from fixed provider hosts in the controller, not user-provided URLs.
    public async Task<PublicApiResult> GetAsync(string url, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await client.GetAsync(url, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return response.StatusCode switch
                {
                    HttpStatusCode.NotFound => new(404, null, "The provider could not find this resource."),
                    HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity =>
                        new(400, null, "The provider rejected the input."),
                    HttpStatusCode.TooManyRequests => new(429, null, "The provider is rate limiting requests. Try again later."),
                    _ => new(502, null, "The public data provider returned an error.")
                };
            }

            var text = await response.Content.ReadAsStringAsync(cancellationToken);
            using var json = JsonDocument.Parse(text);
            return new(200, json.RootElement.Clone(), null);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new(504, null, "The public data provider timed out.");
        }
        catch (HttpRequestException)
        {
            return new(502, null, "The public data provider is unreachable.");
        }
        catch (JsonException)
        {
            return new(502, null, "The public data provider returned invalid JSON.");
        }
    }
}
