using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

// Paiement Mobile Money par pawaPay (API v2, « deposits »).
// Documentation : https://docs.pawapay.io/v2/api-reference/deposits/initiate-deposit
// En RDC, pawaPay prend en charge Airtel Money (AIRTEL_COD), Orange Money (ORANGE_COD) et M-Pesa (VODACOM_MPESA_COD),
// en USD et en CDF. Le client confirme le paiement sur son téléphone (PROVIDER_AUTH).
//
// Règle de sécurité : un rappel (callback) n'est jamais cru tel quel. Le statut est toujours redemandé à pawaPay,
// et le montant, la devise et la référence renvoyés doivent correspondre à la réservation.
public sealed class PawapayPaymentService(
    HttpClient httpClient,
    IConfiguration configuration,
    ILogger<PawapayPaymentService> logger)
{
    private const string SandboxUrl = "https://api.sandbox.pawapay.io/";
    private const string LiveUrl = "https://api.pawapay.io/";
    private readonly string _apiToken = configuration["CHOIR_PAWAPAY_API_TOKEN"] ?? string.Empty;
    private readonly string _environment = (configuration["CHOIR_PAWAPAY_ENVIRONMENT"] ?? "sandbox").Trim().ToLowerInvariant();

    // Pour les tests automatiques seulement : un faux serveur pawaPay sur cette machine (http://localhost:…).
    // Toute autre adresse est ignorée, pour ne jamais envoyer le jeton ailleurs que chez pawaPay.
    private readonly Uri? _testBaseUrl =
        Uri.TryCreate(configuration["CHOIR_PAWAPAY_TEST_BASE_URL"], UriKind.Absolute, out var testUrl) && testUrl.IsLoopback
            ? testUrl
            : null;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_apiToken) && _environment is "sandbox" or "live";

    public bool IsSandbox => _environment != "live";

    public string ConfigurationError =>
        string.IsNullOrWhiteSpace(_apiToken)
            ? "Le jeton API pawaPay est absent."
            : "CHOIR_PAWAPAY_ENVIRONMENT doit valoir « sandbox » ou « live ».";

    // Identifiant de dépôt (UUID v4) calculé à partir de la réservation : la même réservation donne toujours
    // le même identifiant. pawaPay ignore alors les doublons (DUPLICATE_IGNORED) et l'identifiant est connu
    // avant même l'envoi de la demande, comme le recommande la documentation.
    public static string DepositIdFor(string reservationId)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"redemptoris-mater:{reservationId}"))[..16];
        bytes[6] = (byte)((bytes[6] & 0x0f) | 0x40);
        bytes[8] = (byte)((bytes[8] & 0x3f) | 0x80);
        var hex = Convert.ToHexStringLower(bytes);
        return $"{hex[..8]}-{hex[8..12]}-{hex[12..16]}-{hex[16..20]}-{hex[20..]}";
    }

    // Opérateur d'après le numéro (+243 puis 9 chiffres). Africell n'est pas proposé par pawaPay en RDC.
    public static string? ProviderFor(string phoneNumber)
    {
        var digits = new string(phoneNumber.Where(char.IsAsciiDigit).ToArray());
        if (digits.StartsWith("243", StringComparison.Ordinal))
            digits = digits[3..];
        if (digits.Length != 9)
            return null;
        return digits[..2] switch
        {
            "97" or "98" or "99" => "AIRTEL_COD",
            "80" or "84" or "85" or "89" => "ORANGE_COD",
            "81" or "82" or "83" => "VODACOM_MPESA_COD",
            _ => null
        };
    }

    public static string OperatorName(string? provider) => provider switch
    {
        "AIRTEL_COD" => "Airtel Money",
        "ORANGE_COD" => "Orange Money",
        "VODACOM_MPESA_COD" => "M-Pesa",
        _ => "Mobile Money"
    };

    public async Task<string> StartDepositAsync(
        PaymentReservation reservation,
        CancellationToken cancellationToken)
    {
        if (!IsConfigured)
            throw new InvalidOperationException(ConfigurationError);
        var provider = ProviderFor(reservation.PhoneNumber)
            ?? throw new PawapayPaymentException(
                "Ce numéro n'est pas pris en charge. Utilisez un numéro Airtel Money, Orange Money ou M-Pesa.");

        var depositId = DepositIdFor(reservation.Id);
        using var request = CreateRequest(HttpMethod.Post, "v2/deposits");
        // Corps JSON complet avec sa longueur (Content-Length), plutôt qu'un envoi par morceaux.
        request.Content = new StringContent(JsonSerializer.Serialize(new
        {
            depositId,
            amount = FormatAmount(reservation.Amount),
            currency = reservation.Currency.ToUpperInvariant(),
            payer = new
            {
                type = "MMO",
                accountDetails = new
                {
                    phoneNumber = reservation.PhoneNumber.TrimStart('+'),
                    provider
                }
            },
            clientReferenceId = reservation.Id,
            customerMessage = "Billets Redemptoris"
        }), Encoding.UTF8, "application/json");

        using var response = await httpClient.SendAsync(request, cancellationToken);
        var payload = await ReadAsync<PawapayInitiateResponse>(response, cancellationToken);
        if (payload?.Status is "ACCEPTED" or "DUPLICATE_IGNORED")
            return depositId;

        logger.LogWarning("pawaPay rejected deposit {DepositId}: HTTP {StatusCode}, {FailureCode}.",
            depositId, (int)response.StatusCode, payload?.FailureReason?.FailureCode);
        throw new PawapayPaymentException(FailureMessage(payload?.FailureReason?.FailureCode,
            "La demande de paiement n'a pas pu être envoyée. Vérifiez le numéro et réessayez."));
    }

    public async Task<PawapayDepositCheck> CheckDepositAsync(
        PaymentReservation reservation,
        CancellationToken cancellationToken)
    {
        if (!IsConfigured)
            throw new InvalidOperationException(ConfigurationError);
        var depositId = string.IsNullOrWhiteSpace(reservation.InvoiceId)
            ? DepositIdFor(reservation.Id)
            : reservation.InvoiceId;

        using var request = CreateRequest(HttpMethod.Get, $"v2/deposits/{Uri.EscapeDataString(depositId)}");
        using var response = await httpClient.SendAsync(request, cancellationToken);
        var payload = await ReadAsync<PawapayCheckResponse>(response, cancellationToken);
        if (payload is not { Status: "FOUND", Data: not null })
            return new PawapayDepositCheck(PawapayOutcome.Pending, depositId, null);

        var deposit = payload.Data;
        if (deposit.Status == "COMPLETED")
        {
            var sameAmount = decimal.TryParse(deposit.Amount, NumberStyles.Number, CultureInfo.InvariantCulture, out var paid) &&
                paid == reservation.Amount;
            var sameCurrency = string.Equals(deposit.Currency, reservation.Currency, StringComparison.OrdinalIgnoreCase);
            var sameReference = string.IsNullOrEmpty(deposit.ClientReferenceId) || deposit.ClientReferenceId == reservation.Id;
            if (!sameAmount || !sameCurrency || !sameReference || deposit.DepositId != depositId)
            {
                logger.LogWarning("pawaPay deposit {DepositId} does not match reservation {ReservationId}.",
                    depositId, reservation.Id);
                return new PawapayDepositCheck(PawapayOutcome.Mismatch, depositId,
                    "pawaPay confirme un paiement qui ne correspond pas à la réservation (montant, devise ou référence).");
            }
            return new PawapayDepositCheck(PawapayOutcome.Completed, depositId, null);
        }
        if (deposit.Status == "FAILED")
            return new PawapayDepositCheck(PawapayOutcome.Failed, depositId,
                FailureMessage(deposit.FailureReason?.FailureCode, "Le paiement a été refusé ou annulé."));

        // ACCEPTED, PROCESSING, IN_RECONCILIATION : le paiement n'est pas encore terminé.
        return new PawapayDepositCheck(PawapayOutcome.Pending, depositId, null);
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, string path)
    {
        // Adresse complète à chaque requête : le délai d'attente (25 s) est réglé une fois pour toutes dans Program.cs.
        var baseUrl = _testBaseUrl ?? new Uri(IsSandbox ? SandboxUrl : LiveUrl);
        var request = new HttpRequestMessage(method, new Uri(baseUrl, path));
        request.Headers.TryAddWithoutValidation("Authorization", $"Bearer {_apiToken}");
        request.Headers.TryAddWithoutValidation("Accept", "application/json");
        return request;
    }

    private async Task<T?> ReadAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if ((int)response.StatusCode is 401 or 403)
        {
            logger.LogError("pawaPay refused the API token (HTTP {StatusCode}).", (int)response.StatusCode);
            throw new InvalidOperationException("Le jeton API pawaPay est refusé. Vérifiez CHOIR_PAWAPAY_API_TOKEN et CHOIR_PAWAPAY_ENVIRONMENT.");
        }
        try
        {
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            return await JsonSerializer.DeserializeAsync<T>(stream, cancellationToken: cancellationToken);
        }
        catch (JsonException)
        {
            logger.LogWarning("pawaPay returned an unreadable response (HTTP {StatusCode}).", (int)response.StatusCode);
            return default;
        }
    }

    // pawaPay refuse les zéros inutiles : 5 -> "5", 12.5 -> "12.5".
    private static string FormatAmount(decimal amount) =>
        decimal.Round(amount, 2).ToString("0.##", CultureInfo.InvariantCulture);

    private static string FailureMessage(string? code, string fallback) => code switch
    {
        "INSUFFICIENT_BALANCE" => "Le solde Mobile Money est insuffisant.",
        "PAYMENT_NOT_APPROVED" => "Le paiement n'a pas été confirmé sur le téléphone.",
        "PAYER_NOT_FOUND" => "Ce numéro n'a pas de compte Mobile Money actif.",
        "PAYER_LIMIT_REACHED" => "La limite de transactions de ce compte Mobile Money est atteinte.",
        "PROVIDER_TEMPORARILY_UNAVAILABLE" => "L'opérateur Mobile Money est momentanément indisponible. Réessayez plus tard.",
        "AMOUNT_OUT_OF_BOUNDS" => "Ce montant dépasse les limites autorisées par l'opérateur.",
        _ => fallback
    };
}

public enum PawapayOutcome { Pending, Completed, Failed, Mismatch }

public sealed record PawapayDepositCheck(PawapayOutcome Outcome, string DepositId, string? FailureReason);

public sealed record PawapayFailureReason(
    [property: JsonPropertyName("failureCode")] string? FailureCode,
    [property: JsonPropertyName("failureMessage")] string? FailureMessage);

public sealed record PawapayInitiateResponse(
    [property: JsonPropertyName("depositId")] string? DepositId,
    [property: JsonPropertyName("status")] string? Status,
    [property: JsonPropertyName("failureReason")] PawapayFailureReason? FailureReason);

public sealed record PawapayDeposit(
    [property: JsonPropertyName("depositId")] string? DepositId,
    [property: JsonPropertyName("status")] string? Status,
    [property: JsonPropertyName("amount")] string? Amount,
    [property: JsonPropertyName("currency")] string? Currency,
    [property: JsonPropertyName("clientReferenceId")] string? ClientReferenceId,
    [property: JsonPropertyName("providerTransactionId")] string? ProviderTransactionId,
    [property: JsonPropertyName("failureReason")] PawapayFailureReason? FailureReason);

public sealed record PawapayCheckResponse(
    [property: JsonPropertyName("status")] string? Status,
    [property: JsonPropertyName("data")] PawapayDeposit? Data);

public sealed record PawapayCallback(
    [property: JsonPropertyName("depositId")] string? DepositId);

public sealed class PawapayPaymentException(string message) : Exception(message);

// Choisit le service de paiement : CHOIR_PAYMENT_PROVIDER = pawapay ou relworx.
// Sans ce réglage, pawaPay est utilisé dès que son jeton est configuré, sinon Relworx.
public sealed class PaymentGateway(
    RelworxPaymentService relworx,
    PawapayPaymentService pawapay,
    IConfiguration configuration)
{
    public RelworxPaymentService Relworx => relworx;
    public PawapayPaymentService Pawapay => pawapay;

    public string Provider =>
        (configuration["CHOIR_PAYMENT_PROVIDER"] ?? string.Empty).Trim().ToLowerInvariant() switch
        {
            "pawapay" => "pawapay",
            "relworx" => "relworx",
            _ => pawapay.IsConfigured ? "pawapay" : "relworx"
        };

    public bool IsConfigured => Provider == "pawapay" ? pawapay.IsConfigured : relworx.IsConfigured;

    public string ConfigurationError => Provider == "pawapay" ? pawapay.ConfigurationError : relworx.ConfigurationError;

    public string DisplayName => Provider == "pawapay" ? "pawaPay" : "Relworx";

    public async Task<string> StartAsync(PaymentReservation reservation, CancellationToken cancellationToken)
    {
        if (Provider == "pawapay")
            return await pawapay.StartDepositAsync(reservation, cancellationToken);
        var started = await relworx.StartMobileMoneyPaymentAsync(reservation.Amount, reservation.PhoneNumber,
            reservation.Id, reservation.EventTitle, cancellationToken);
        return started.InternalReference;
    }
}
