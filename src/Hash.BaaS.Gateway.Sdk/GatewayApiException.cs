namespace Hash.BaaS.Gateway.Sdk;

/// <summary>
/// Exception thrown when the Gateway returns a non-success HTTP response.
/// </summary>
public sealed class GatewayApiException : HttpRequestException
{
    public GatewayApiException(HttpResponseMessage response, string responseBody)
        : base($"HashBank Gateway returned {(int)response.StatusCode} {response.ReasonPhrase}.")
    {
        StatusCode = response.StatusCode;
        ReasonPhrase = response.ReasonPhrase;
        Headers = response.Headers.ToDictionary(
            header => header.Key,
            header => string.Join(", ", header.Value),
            StringComparer.OrdinalIgnoreCase);
        ResponseBody = responseBody;
        Detail = ReadDetail(responseBody);
    }

    public new System.Net.HttpStatusCode StatusCode { get; }

    public string? ReasonPhrase { get; }

    public IReadOnlyDictionary<string, string> Headers { get; }

    public string ResponseBody { get; }

    /// <summary>
    /// Underlying diagnostic from the error body's <c>detail</c> field. The Gateway only fills it
    /// outside Production; null otherwise.
    /// </summary>
    public string? Detail { get; }

    private static string? ReadDetail(string responseBody)
    {
        if (string.IsNullOrWhiteSpace(responseBody))
            return null;

        try
        {
            using var document = System.Text.Json.JsonDocument.Parse(responseBody);
            return document.RootElement.ValueKind == System.Text.Json.JsonValueKind.Object
                   && document.RootElement.TryGetProperty("detail", out var detail)
                   && detail.ValueKind == System.Text.Json.JsonValueKind.String
                ? detail.GetString()
                : null;
        }
        catch (System.Text.Json.JsonException)
        {
            return null;
        }
    }
}
