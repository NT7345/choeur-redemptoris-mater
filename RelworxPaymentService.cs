using System.Globalization;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

public sealed class RelworxPaymentService(
    HttpClient httpClient,
    IConfiguration configuration,
    ILogger<RelworxPaymentService> logger)
{
    private const string ApiBaseUrl = "https://payments.relworx.com/api/";
    private readonly string _apiKey = configuration["CHOIR_RELWORX_API_KEY"] ?? string.Empty;
    private readonly string _accountNumber = configuration["CHOIR_RELWORX_ACCOUNT_NO"] ?? string.Empty;
    private readonly string _webhookKey = configuration["CHOIR_RELWORX_WEBHOOK_KEY"] ?? string.Empty;
    private readonly string _webhookUrl = configuration["CHOIR_RELWORX_WEBHOOK_URL"] ?? string.Empty;

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(_apiKey) &&
        !string.IsNullOrWhiteSpace(_accountNumber) &&
        !string.IsNullOrWhiteSpace(_webhookKey) &&
        Uri.TryCreate(_webhookUrl, UriKind.Absolute, out var webhookUri) &&
        webhookUri.Scheme == Uri.UriSchemeHttps;

    public string ConfigurationError =>
        string.IsNullOrWhiteSpace(_apiKey)
            ? "La clé API Relworx est absente."
            : string.IsNullOrWhiteSpace(_accountNumber)
                ? "Le numéro de compte marchand Relworx est absent."
                : string.IsNullOrWhiteSpace(_webhookKey)
                    ? "La clé de signature du webhook Relworx est absente."
                    : "L’URL de webhook Relworx doit être une URL publique HTTPS exacte.";

    public async Task<RelworxPaymentStarted> StartMobileMoneyPaymentAsync(
        decimal amount,
        string phoneNumber,
        string reservationId,
        string description,
        CancellationToken cancellationToken)
    {
        if (!IsConfigured)
            throw new InvalidOperationException(ConfigurationError);

        httpClient.BaseAddress = new Uri(ApiBaseUrl);
        httpClient.Timeout = TimeSpan.FromSeconds(25);
        using var request = new HttpRequestMessage(HttpMethod.Post, "mobile-money/request-payment")
        {
            Content = JsonContent.Create(new
            {
                account_no = _accountNumber,
                reference = reservationId,
                msisdn = phoneNumber,
                currency = "USD",
                amount,
                description
            })
        };
        request.Headers.TryAddWithoutValidation("Authorization", _apiKey);
        request.Headers.TryAddWithoutValidation("Accept", "application/vnd.relworx.v2");

        using var response = await httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning("Relworx rejected a collection request with HTTP status {StatusCode}.",
                (int)response.StatusCode);
            throw new RelworxPaymentException("La demande de paiement n'a pas pu être envoyée. Vérifiez le numéro et réessayez.");
        }

        await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var payload = await JsonSerializer.DeserializeAsync<RelworxRequestResponse>(
            responseStream, cancellationToken: cancellationToken);
        if (payload is not { Success: true } || string.IsNullOrWhiteSpace(payload.InternalReference))
        {
            logger.LogWarning("Relworx returned an unsuccessful or incomplete collection response.");
            throw new RelworxPaymentException(payload?.Message ??
                "Relworx n'a pas confirmé la création de la demande de paiement.");
        }

        return new RelworxPaymentStarted(payload.InternalReference);
    }

    public bool IsValidWebhookSignature(string? signatureHeader, string rawBody, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(signatureHeader) || string.IsNullOrWhiteSpace(_webhookKey))
            return false;

        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var part in signatureHeader.Split(','))
        {
            var pair = part.Split('=', 2);
            if (pair.Length != 2 || !values.TryAdd(pair[0].Trim(), pair[1].Trim()))
                return false;
        }
        if (!values.TryGetValue("t", out var timestamp) ||
            !values.TryGetValue("v", out var suppliedSignature) ||
            !long.TryParse(timestamp, NumberStyles.None, CultureInfo.InvariantCulture, out var unixTimestamp))
            return false;

        DateTimeOffset signedAt;
        try
        {
            signedAt = DateTimeOffset.FromUnixTimeSeconds(unixTimestamp);
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }

        if ((now - signedAt).Duration() > TimeSpan.FromMinutes(10))
            return false;

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(rawBody);
        }
        catch (JsonException)
        {
            return false;
        }
        using (document)
        {
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
            return false;
        var signedFields = new[] { "customer_reference", "internal_reference", "status" };
        var fields = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var name in signedFields)
        {
            if (!root.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.String)
                return false;
            fields.Add(name, value.GetString() ?? string.Empty);
        }

        var signedPayload = new StringBuilder(_webhookUrl).Append(timestamp);
        foreach (var field in fields)
            signedPayload.Append(field.Key).Append(field.Value);
        var keyBytes = Encoding.UTF8.GetBytes(_webhookKey);
        var digest = HMACSHA256.HashData(keyBytes, Encoding.UTF8.GetBytes(signedPayload.ToString()));
        if (suppliedSignature.Length == 64 && suppliedSignature.All(Uri.IsHexDigit))
            return CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(Convert.ToHexStringLower(digest)),
                Encoding.ASCII.GetBytes(suppliedSignature.ToLowerInvariant()));

        var expectedBase64 = Convert.ToBase64String(digest);
        return suppliedSignature.Length == expectedBase64.Length &&
            CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(expectedBase64),
                Encoding.ASCII.GetBytes(suppliedSignature));
        }
    }
}

public sealed record RelworxRequestResponse(
    [property: JsonPropertyName("success")] bool Success,
    [property: JsonPropertyName("message")] string? Message,
    [property: JsonPropertyName("internal_reference")] string? InternalReference);

public sealed record RelworxWebhook(
    [property: JsonPropertyName("status")] string? Status,
    [property: JsonPropertyName("message")] string? Message,
    [property: JsonPropertyName("customer_reference")] string? CustomerReference,
    [property: JsonPropertyName("internal_reference")] string? InternalReference,
    [property: JsonPropertyName("msisdn")] string? Msisdn,
    [property: JsonPropertyName("amount")] JsonElement Amount,
    [property: JsonPropertyName("currency")] string? Currency,
    [property: JsonPropertyName("provider")] string? Provider,
    [property: JsonPropertyName("charge")] JsonElement Charge,
    [property: JsonPropertyName("completed_at")] string? CompletedAt);

public sealed record RelworxPaymentStarted(string InternalReference);

public sealed class RelworxPaymentException(string message) : Exception(message);
