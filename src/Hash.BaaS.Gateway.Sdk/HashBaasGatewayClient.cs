using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Hash.BaaS.Gateway.Sdk;

/// <summary>
/// Typed client for HashBank Gateway v1 endpoints.
/// </summary>
public sealed class HashBaasGatewayClient
{
    private readonly HttpClient _httpClient;

    public HashBaasGatewayClient(HttpClient httpClient)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
    }

    public static HashBaasGatewayClient Create(GatewaySdkOptions options, HttpMessageHandler? innerHandler = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.BaseAddress is null)
            throw new InvalidOperationException("Gateway BaseAddress is required when using the SDK client factory.");

        var signingHandler = new GatewaySigningHandler(options)
        {
            InnerHandler = innerHandler ?? new HttpClientHandler()
        };

        return new HashBaasGatewayClient(new HttpClient(signingHandler)
        {
            BaseAddress = options.BaseAddress
        });
    }

    public Task<StatusResponse> GetStatusAsync(CancellationToken ct = default)
        => SendAsync<StatusResponse>(HttpMethod.Get, "v1/embedded/status", null, ct);

    public Task<GetTermsResponse> GetTermsAsync(string? acceptLanguage = null, CancellationToken ct = default)
        => SendAsync<GetTermsResponse>(HttpMethod.Get, "v1/embedded/terms", null, ct, request =>
        {
            if (!string.IsNullOrWhiteSpace(acceptLanguage))
                request.Headers.AcceptLanguage.ParseAdd(acceptLanguage);
        });

    public Task<CountryOnboardingRequirementsResponse> GetCountryOnboardingRequirementsAsync(string? countryCode = null, CancellationToken ct = default)
    {
        var query = string.IsNullOrWhiteSpace(countryCode)
            ? string.Empty
            : $"?country_code={Uri.EscapeDataString(countryCode.Trim().ToUpperInvariant())}";

        return SendAsync<CountryOnboardingRequirementsResponse>(HttpMethod.Get, $"v1/embedded/countries/onboarding-requirements{query}", null, ct);
    }

    /// <summary>GET /v1/embedded/reference-data — the available onboarding catalog type slugs.</summary>
    public Task<ReferenceDataTypesResponse> GetReferenceDataTypesAsync(CancellationToken ct = default)
        => SendAsync<ReferenceDataTypesResponse>(HttpMethod.Get, "v1/embedded/reference-data", null, ct);

    /// <summary>
    /// GET /v1/embedded/reference-data/{type} — the active <c>{ code, name }</c> entries for one
    /// catalog, localized via <paramref name="acceptLanguage"/> (en-US / ka-GE / uk-UA).
    /// </summary>
    public Task<ReferenceDataItemsResponse> GetReferenceDataAsync(string type, string? acceptLanguage = null, CancellationToken ct = default)
        => SendAsync<ReferenceDataItemsResponse>(HttpMethod.Get, $"v1/embedded/reference-data/{Uri.EscapeDataString(type)}", null, ct, request =>
        {
            if (!string.IsNullOrWhiteSpace(acceptLanguage))
                request.Headers.AcceptLanguage.ParseAdd(acceptLanguage);
        });

    /// <summary>
    /// GET /v1/embedded/reference-data/bundle — many catalogs at once. Pass <paramref name="types"/>
    /// to select specific catalogs, or omit it (null/empty) to fetch ALL. Localized via
    /// <paramref name="acceptLanguage"/> (en-US / ka-GE / uk-UA).
    /// </summary>
    public Task<ReferenceDataBundleResponse> GetReferenceDataBundleAsync(
        IReadOnlyCollection<string>? types = null,
        string? acceptLanguage = null,
        CancellationToken ct = default)
    {
        var query = types is { Count: > 0 }
            ? $"?types={Uri.EscapeDataString(string.Join(",", types))}"
            : string.Empty;

        return SendAsync<ReferenceDataBundleResponse>(HttpMethod.Get, $"v1/embedded/reference-data/bundle{query}", null, ct, request =>
        {
            if (!string.IsNullOrWhiteSpace(acceptLanguage))
                request.Headers.AcceptLanguage.ParseAdd(acceptLanguage);
        });
    }

    public Task<CreatePersonResponse> CreatePersonAsync(CreatePersonRequest request, CancellationToken ct = default)
        => SendAsync<CreatePersonResponse>(HttpMethod.Post, "v1/embedded/persons", request, ct);

    public Task<GetPersonResponse> GetPersonAsync(Guid personId, CancellationToken ct = default)
        => SendAsync<GetPersonResponse>(HttpMethod.Get, $"v1/embedded/persons/{personId}", null, ct);

    public Task<GetPersonResponse> GetPersonByExternalIdAsync(string externalId, CancellationToken ct = default)
        => SendAsync<GetPersonResponse>(HttpMethod.Get, $"v1/embedded/persons-by-external-id/{Uri.EscapeDataString(externalId)}", null, ct);

    public Task<GetPersonResponse> UpdatePersonAsync(Guid personId, UpdatePersonRequest request, CancellationToken ct = default)
        => SendAsync<GetPersonResponse>(HttpMethod.Patch, $"v1/embedded/persons/{personId}", request, ct);

    public Task<GetPersonResponse> DeactivatePersonAsync(Guid personId, CancellationToken ct = default)
        => SendAsync<GetPersonResponse>(HttpMethod.Delete, $"v1/embedded/persons/{personId}", null, ct);

    public Task<CreateKycCheckResponse> CreateKycCheckAsync(CreateKycCheckRequest request, CancellationToken ct = default)
        => SendAsync<CreateKycCheckResponse>(HttpMethod.Post, "v1/embedded/kyc-checks", request, ct);

    public Task<GetKycCheckResponse> GetKycCheckAsync(Guid kycCheckId, CancellationToken ct = default)
        => SendAsync<GetKycCheckResponse>(HttpMethod.Get, $"v1/embedded/kyc-checks/{kycCheckId}", null, ct);

    public Task DeleteKycCheckAsync(Guid kycCheckId, CancellationToken ct = default)
        => SendNoContentAsync(HttpMethod.Delete, $"v1/embedded/kyc-checks/{kycCheckId}", ct);

    public Task<GetKycCheckResponse> InitiateKycCheckAsync(Guid kycCheckId, CancellationToken ct = default)
        => SendAsync<GetKycCheckResponse>(HttpMethod.Post, $"v1/embedded/kyc-checks/{kycCheckId}/initiate", null, ct);

    public async Task<UploadKycDocumentResponse> UploadKycDocumentAsync(UploadKycDocumentRequest request, CancellationToken ct = default)
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(request.KycCheckId), "kyc_check_id");
        form.Add(new StringContent(request.Type.ToString()), "type");

        if (request.Subtype is not null)
            form.Add(new StringContent(request.Subtype.Value.ToString()), "subtype");
        if (!string.IsNullOrWhiteSpace(request.Number))
            form.Add(new StringContent(request.Number), "number");
        if (!string.IsNullOrWhiteSpace(request.Issuer))
            form.Add(new StringContent(request.Issuer), "issuer");

        var file = new StreamContent(request.FileContent);
        file.Headers.ContentType = MediaTypeHeaderValue.Parse(request.ContentType);
        form.Add(file, "file", request.FileName);

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "v1/embedded/kyc-documents") { Content = form };
        using var response = await _httpClient.SendAsync(httpRequest, ct).ConfigureAwait(false);
        return await ReadSuccessAsync<UploadKycDocumentResponse>(response, ct).ConfigureAwait(false);
    }

    public Task<CreateAccountResponse> CreateAccountAsync(CreateAccountRequest request, CancellationToken ct = default)
        => SendAsync<CreateAccountResponse>(HttpMethod.Post, "v1/embedded/accounts", request, ct);

    public Task<GetAccountResponse> GetAccountAsync(Guid accountId, CancellationToken ct = default)
        => SendAsync<GetAccountResponse>(HttpMethod.Get, $"v1/embedded/accounts/{accountId}", null, ct);

    public Task<GetAccountCardsResponse> GetAccountCardsAsync(
        Guid accountId,
        int fromRecord = 0,
        int recordsCount = 25,
        IReadOnlyCollection<CardStatus>? cardStatuses = null,
        CancellationToken ct = default)
    {
        var query = new StringBuilder($"?from_record={fromRecord}&records_count={recordsCount}");
        if (cardStatuses is not null)
        {
            foreach (var status in cardStatuses)
                query.Append("&card_statuses=").Append(Uri.EscapeDataString(status.ToString()));
        }

        return SendAsync<GetAccountCardsResponse>(HttpMethod.Get, $"v1/embedded/accounts/{accountId}/cards{query}", null, ct);
    }

    public Task<GetAccountResponse> CloseAccountAsync(Guid accountId, CancellationToken ct = default)
        => SendAsync<GetAccountResponse>(HttpMethod.Delete, $"v1/embedded/accounts/{accountId}/close", null, ct);

    public Task<GetAccountResponse> CloseAccountAsync(Guid accountId, CloseAccountPatchRequest request, CancellationToken ct = default)
        => SendAsync<GetAccountResponse>(HttpMethod.Patch, $"v1/embedded/accounts/{accountId}/close", request, ct);

    public Task<CreateCardResponse> CreateCardAsync(CreateCardRequest request, bool sendNotification = true, CancellationToken ct = default)
        => SendAsync<CreateCardResponse>(HttpMethod.Post, $"v1/embedded/cards?send_notification={sendNotification.ToString().ToLowerInvariant()}", request, ct);

    public Task<GetCardResponse> GetCardAsync(Guid cardId, CancellationToken ct = default)
        => SendAsync<GetCardResponse>(HttpMethod.Get, $"v1/embedded/cards/{cardId}", null, ct);

    public Task<ActivateCardResponse> ActivateCardAsync(Guid cardId, CancellationToken ct = default)
        => SendAsync<ActivateCardResponse>(HttpMethod.Patch, $"v1/embedded/cards/{cardId}/activate", null, ct);

    public Task<DigitalCardViewResponse> PrepareDigitalCardViewAsync(Guid cardId, CancellationToken ct = default)
        => SendAsync<DigitalCardViewResponse>(HttpMethod.Post, $"v1/embedded/cards/{cardId}/digital-card-view", null, ct);

    public Task<BlockCardResponse> BlockCardAsync(Guid cardId, BlockCardRequest request, CancellationToken ct = default)
        => SendAsync<BlockCardResponse>(HttpMethod.Patch, $"v1/embedded/cards/{cardId}/block", request, ct);

    public Task<UnblockCardResponse> UnblockCardAsync(Guid cardId, CancellationToken ct = default)
        => SendAsync<UnblockCardResponse>(HttpMethod.Patch, $"v1/embedded/cards/{cardId}/unblock", null, ct);

    public Task<ResetPinCounterResponse> ResetCardPinCounterAsync(Guid cardId, CancellationToken ct = default)
        => SendAsync<ResetPinCounterResponse>(HttpMethod.Post, $"v1/embedded/cards/{cardId}/reset-pin-counter", null, ct);

    public Task<GeneratePinKeyResponse> GeneratePinKeyAsync(Guid cardId, GeneratePinKeyRequest? request = null, string? acceptLanguage = null, CancellationToken ct = default)
        => SendAsync<GeneratePinKeyResponse>(HttpMethod.Post, $"v1/embedded/cards/{cardId}/pin/key", request ?? new GeneratePinKeyRequest(), ct, httpRequest =>
        {
            if (!string.IsNullOrWhiteSpace(acceptLanguage))
                httpRequest.Headers.AcceptLanguage.ParseAdd(acceptLanguage);
        });

    public Task<SetPinResponse> SetPinAsync(Guid cardId, SetPinRequest request, CancellationToken ct = default)
        => SendAsync<SetPinResponse>(HttpMethod.Post, $"v1/embedded/cards/{cardId}/pin/set", request, ct);

    public Task<CreateCorporateAccountResponse> CreateCorporateAccountsAsync(CreateCorporateAccountRequest request, CancellationToken ct = default)
        => SendAsync<CreateCorporateAccountResponse>(HttpMethod.Post, "v1/corporate/accounts", request, ct);

    public Task<ListCorporateAccountsResponse> ListCorporateAccountsAsync(
        string? currency = null,
        IReadOnlyCollection<AccountStatus>? statuses = null,
        int fromRecord = 0,
        int recordsCount = 25,
        CancellationToken ct = default)
    {
        var query = new StringBuilder($"?from_record={fromRecord}&records_count={recordsCount}");
        if (!string.IsNullOrWhiteSpace(currency))
            query.Append("&currency=").Append(Uri.EscapeDataString(currency.Trim().ToUpperInvariant()));
        if (statuses is not null)
        {
            foreach (var status in statuses)
                query.Append("&status=").Append(Uri.EscapeDataString(status.ToString()));
        }

        return SendAsync<ListCorporateAccountsResponse>(HttpMethod.Get, $"v1/corporate/accounts{query}", null, ct);
    }

    public Task<GetCorporateAccountResponse> GetCorporateAccountAsync(Guid accountId, CancellationToken ct = default)
        => SendAsync<GetCorporateAccountResponse>(HttpMethod.Get, $"v1/corporate/accounts/{accountId}", null, ct);

    public Task<GetCorporateAccountResponse> CloseCorporateAccountAsync(Guid accountId, CancellationToken ct = default)
        => SendAsync<GetCorporateAccountResponse>(HttpMethod.Delete, $"v1/corporate/accounts/{accountId}/close", null, ct);

    public Task<GetCorporateAccountResponse> CloseCorporateAccountAsync(Guid accountId, CloseCorporateAccountRequest request, CancellationToken ct = default)
    {
        var reason = request.CloseReason.HasValue
            ? $"?close_reason={Uri.EscapeDataString(request.CloseReason.Value.ToString())}"
            : string.Empty;

        return SendAsync<GetCorporateAccountResponse>(HttpMethod.Delete, $"v1/corporate/accounts/{accountId}/close{reason}", null, ct);
    }

    public Task<GetCorporateAccountResponse> RenameCorporateAccountAsync(Guid accountId, RenameCorporateAccountRequest request, CancellationToken ct = default)
        => SendAsync<GetCorporateAccountResponse>(HttpMethod.Patch, $"v1/corporate/accounts/{accountId}/name", request, ct);

    public Task<GetCorporateAccountResponse> AddCorporateAccountCurrencyAsync(Guid accountId, AddCorporateAccountCurrencyRequest request, CancellationToken ct = default)
        => SendAsync<GetCorporateAccountResponse>(HttpMethod.Post, $"v1/corporate/accounts/{accountId}/currencies", request, ct);

    public Task<GetCorporateAccountBalancesResponse> GetCorporateAccountBalancesAsync(Guid accountId, CancellationToken ct = default)
        => SendAsync<GetCorporateAccountBalancesResponse>(HttpMethod.Get, $"v1/corporate/accounts/{accountId}/balances", null, ct);

    public Task<GetCorporateAccountRequisitesResponse> GetCorporateAccountRequisitesAsync(Guid accountId, CancellationToken ct = default)
        => SendAsync<GetCorporateAccountRequisitesResponse>(HttpMethod.Get, $"v1/corporate/accounts/{accountId}/requisites", null, ct);

    public Task<GetCorporateAccountRestrictionsResponse> GetCorporateAccountRestrictionsAsync(Guid accountId, CancellationToken ct = default)
        => SendAsync<GetCorporateAccountRestrictionsResponse>(HttpMethod.Get, $"v1/corporate/accounts/{accountId}/restrictions", null, ct);

    public Task<GatewayFileResponse> DownloadCorporateAccountStatementAsync(
        Guid accountId,
        StatementFormat format,
        DateOnly fromDate,
        DateOnly toDate,
        string language = "en",
        CancellationToken ct = default)
    {
        var query = new StringBuilder()
            .Append("?format=").Append(Uri.EscapeDataString(format.ToString().ToLowerInvariant()))
            .Append("&from_date=").Append(Uri.EscapeDataString(fromDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)))
            .Append("&to_date=").Append(Uri.EscapeDataString(toDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)))
            .Append("&lang=").Append(Uri.EscapeDataString(string.IsNullOrWhiteSpace(language) ? "en" : language.Trim()));

        return SendFileAsync(HttpMethod.Get, $"v1/corporate/accounts/{accountId}/download-statement{query}", ct);
    }

    public Task<CreateCorporateCardResponse> CreateCorporateCardAsync(CreateCorporateCardRequest request, CancellationToken ct = default)
        => SendAsync<CreateCorporateCardResponse>(HttpMethod.Post, "v1/corporate/cards", request, ct);

    public Task<ListCorporateCardDesignTypesResponse> ListCorporateCardDesignTypesAsync(CancellationToken ct = default)
        => SendAsync<ListCorporateCardDesignTypesResponse>(HttpMethod.Get, "v1/corporate/cards/design-types", null, ct);

    public Task<ListCorporateCardsResponse> ListCorporateCardsAsync(
        Guid? accountId = null,
        IReadOnlyCollection<CardStatus>? cardStatuses = null,
        int fromRecord = 0,
        int recordsCount = 25,
        CancellationToken ct = default)
    {
        var query = new StringBuilder($"?from_record={fromRecord}&records_count={recordsCount}");
        if (accountId.HasValue)
            query.Append("&account_id=").Append(Uri.EscapeDataString(accountId.Value.ToString()));
        if (cardStatuses is not null)
        {
            foreach (var status in cardStatuses)
                query.Append("&card_statuses=").Append(Uri.EscapeDataString(status.ToString()));
        }

        return SendAsync<ListCorporateCardsResponse>(HttpMethod.Get, $"v1/corporate/cards{query}", null, ct);
    }

    public Task<GetCorporateCardResponse> GetCorporateCardAsync(Guid cardId, CancellationToken ct = default)
        => SendAsync<GetCorporateCardResponse>(HttpMethod.Get, $"v1/corporate/cards/{cardId}", null, ct);

    public Task<FreezeCorporateCardResponse> FreezeCorporateCardAsync(Guid cardId, CancellationToken ct = default)
        => SendAsync<FreezeCorporateCardResponse>(HttpMethod.Patch, $"v1/corporate/cards/{cardId}/freeze", null, ct);

    public Task<UnfreezeCorporateCardResponse> UnfreezeCorporateCardAsync(Guid cardId, CancellationToken ct = default)
        => SendAsync<UnfreezeCorporateCardResponse>(HttpMethod.Patch, $"v1/corporate/cards/{cardId}/unfreeze", null, ct);

    public Task<ActivateCorporateCardResponse> ActivateCorporateCardAsync(Guid cardId, CancellationToken ct = default)
        => SendAsync<ActivateCorporateCardResponse>(HttpMethod.Patch, $"v1/corporate/cards/{cardId}/activate", null, ct);

    public Task<CloseCorporateCardResponse> CloseCorporateCardAsync(Guid cardId, CancellationToken ct = default)
        => SendAsync<CloseCorporateCardResponse>(HttpMethod.Delete, $"v1/corporate/cards/{cardId}/close", null, ct);

    public Task<DigitalCardViewResponse> PrepareCorporateDigitalCardViewAsync(Guid cardId, CancellationToken ct = default)
        => SendAsync<DigitalCardViewResponse>(HttpMethod.Post, $"v1/corporate/cards/{cardId}/digital-card-view", null, ct);

    public Task<ResetPinCounterResponse> ResetCorporateCardPinCounterAsync(Guid cardId, CancellationToken ct = default)
        => SendAsync<ResetPinCounterResponse>(HttpMethod.Post, $"v1/corporate/cards/{cardId}/reset-pin-counter", null, ct);

    public Task<GeneratePinKeyResponse> GenerateCorporatePinKeyAsync(
        Guid cardId,
        GeneratePinKeyRequest? request = null,
        string? acceptLanguage = null,
        CancellationToken ct = default)
        => SendAsync<GeneratePinKeyResponse>(
            HttpMethod.Post,
            $"v1/corporate/cards/{cardId}/pin/key",
            request ?? new GeneratePinKeyRequest(),
            ct,
            httpRequest =>
            {
                if (!string.IsNullOrWhiteSpace(acceptLanguage))
                    httpRequest.Headers.AcceptLanguage.ParseAdd(acceptLanguage);
            });

    public Task<SetPinResponse> SetCorporatePinAsync(Guid cardId, SetPinRequest request, CancellationToken ct = default)
        => SendAsync<SetPinResponse>(HttpMethod.Post, $"v1/corporate/cards/{cardId}/pin/set", request, ct);

    public Task<ListCorporateTransactionsResponse> ListCorporateTransactionsAsync(
        Guid? cardId = null,
        string? accountNumber = null,
        string? currency = null,
        IReadOnlyCollection<TransactionStatus>? transactionStatuses = null,
        decimal? minAmount = null,
        decimal? maxAmount = null,
        string? currencyCode = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        int fromRecord = 0,
        int recordsCount = 25,
        CancellationToken ct = default)
    {
        var query = new StringBuilder($"?from_record={fromRecord}&records_count={recordsCount}");
        if (cardId.HasValue)
            query.Append("&card_id=").Append(Uri.EscapeDataString(cardId.Value.ToString()));
        if (!string.IsNullOrWhiteSpace(accountNumber))
            query.Append("&account_number=").Append(Uri.EscapeDataString(accountNumber.Trim()));
        if (!string.IsNullOrWhiteSpace(currency))
            query.Append("&currency=").Append(Uri.EscapeDataString(currency.Trim().ToUpperInvariant()));
        if (transactionStatuses is not null)
        {
            foreach (var status in transactionStatuses)
                query.Append("&transaction_statuses=").Append(Uri.EscapeDataString(status.ToString()));
        }
        if (minAmount.HasValue)
            query.Append("&min_amount=").Append(Uri.EscapeDataString(minAmount.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        if (maxAmount.HasValue)
            query.Append("&max_amount=").Append(Uri.EscapeDataString(maxAmount.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        if (!string.IsNullOrWhiteSpace(currencyCode))
            query.Append("&currency_code=").Append(Uri.EscapeDataString(currencyCode.Trim().ToUpperInvariant()));
        if (fromDate.HasValue)
            query.Append("&from_date=").Append(Uri.EscapeDataString(fromDate.Value.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)));
        if (toDate.HasValue)
            query.Append("&to_date=").Append(Uri.EscapeDataString(toDate.Value.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)));

        return SendAsync<ListCorporateTransactionsResponse>(HttpMethod.Get, $"v1/corporate/transactions{query}", null, ct);
    }

    public Task<GetCorporateTransactionResponse> GetCorporateTransactionAsync(long transactionId, CancellationToken ct = default)
        => SendAsync<GetCorporateTransactionResponse>(HttpMethod.Get, $"v1/corporate/transactions/{transactionId}", null, ct);

    /// <summary>
    /// POST /v1/corporate/transactions/exchanges — executes an own-accounts, market-rate currency
    /// exchange (the source/target accounts must both belong to the authenticated corporate customer).
    /// Returns the accepted exchange operation id.
    /// </summary>
    public Task<MakeCorporateExchangeResponse> MakeCorporateExchangeAsync(MakeCorporateExchangeRequest request, CancellationToken ct = default)
        => SendAsync<MakeCorporateExchangeResponse>(HttpMethod.Post, "v1/corporate/transactions/exchanges", request, ct);

    /// <summary>
    /// GET /v1/corporate/rates?from=&amp;to= — the current sell/buy FX rate board for a currency pair.
    /// </summary>
    public Task<CorporateRateBoardResponse> GetCorporateRateBoardAsync(string from, string to, CancellationToken ct = default)
    {
        var query = $"?from={Uri.EscapeDataString(from.Trim().ToUpperInvariant())}&to={Uri.EscapeDataString(to.Trim().ToUpperInvariant())}";
        return SendAsync<CorporateRateBoardResponse>(HttpMethod.Get, $"v1/corporate/rates{query}", null, ct);
    }

    /// <summary>
    /// GET /v1/corporate/rates?from=&amp;to=&amp;amount= — an indicative, customer-scoped conversion
    /// quote for <paramref name="amount"/> of <paramref name="from"/> into <paramref name="to"/>.
    /// </summary>
    public Task<CorporateConversionQuoteResponse> GetCorporateConversionQuoteAsync(string from, string to, decimal amount, CancellationToken ct = default)
    {
        var query = $"?from={Uri.EscapeDataString(from.Trim().ToUpperInvariant())}"
                    + $"&to={Uri.EscapeDataString(to.Trim().ToUpperInvariant())}"
                    + $"&amount={Uri.EscapeDataString(amount.ToString(System.Globalization.CultureInfo.InvariantCulture))}";
        return SendAsync<CorporateConversionQuoteResponse>(HttpMethod.Get, $"v1/corporate/rates{query}", null, ct);
    }

    /// <summary>GET /v1/corporate/transactions/{transaction_id}/details — sectioned, display-ready details of one transaction.</summary>
    public Task<GetCorporateTransactionDetailsResponse> GetCorporateTransactionDetailsAsync(long transactionId, string? acceptLanguage = null, CancellationToken ct = default)
        => SendAsync<GetCorporateTransactionDetailsResponse>(HttpMethod.Get, $"v1/corporate/transactions/{transactionId}/details", null, ct, Headers(acceptLanguage));

    /// <summary>POST /v1/corporate/transfers/calculate — rate, fees, limits and available channels for an interbank transfer.</summary>
    public Task<CalculateCorporateTransferResponse> CalculateCorporateTransferAsync(CalculateCorporateTransferRequest request, string? acceptLanguage = null, CancellationToken ct = default)
        => SendAsync<CalculateCorporateTransferResponse>(HttpMethod.Post, "v1/corporate/transfers/calculate", request, ct, Headers(acceptLanguage));

    /// <summary>GET /v1/corporate/transfers/beneficiaries/{iban} — registered holder of a HashBank IBAN.</summary>
    public Task<CorporateBeneficiaryLookupResponse> LookupCorporateBeneficiaryAsync(string iban, CancellationToken ct = default)
        => SendAsync<CorporateBeneficiaryLookupResponse>(HttpMethod.Get, $"v1/corporate/transfers/beneficiaries/{Uri.EscapeDataString(iban.Trim())}", null, ct);

    /// <summary>POST /v1/corporate/transfers/sepa — creates a SEPA transfer order (not yet placed).</summary>
    public Task<CorporateTransferResponse> CreateCorporateSepaTransferAsync(CreateCorporateTransferRequest request, string? idempotencyKey = null, string? acceptLanguage = null, CancellationToken ct = default)
        => SendAsync<CorporateTransferResponse>(HttpMethod.Post, "v1/corporate/transfers/sepa", request, ct, Headers(acceptLanguage, idempotencyKey));

    /// <summary>POST /v1/corporate/transfers/swift — creates a SWIFT transfer order (not yet placed).</summary>
    public Task<CorporateTransferResponse> CreateCorporateSwiftTransferAsync(CreateCorporateTransferRequest request, string? idempotencyKey = null, string? acceptLanguage = null, CancellationToken ct = default)
        => SendAsync<CorporateTransferResponse>(HttpMethod.Post, "v1/corporate/transfers/swift", request, ct, Headers(acceptLanguage, idempotencyKey));

    /// <summary>POST /v1/corporate/transfers/rtgs — creates a domestic RTGS transfer order (not yet placed).</summary>
    public Task<CorporateTransferResponse> CreateCorporateRtgsTransferAsync(CreateCorporateTransferRequest request, string? idempotencyKey = null, string? acceptLanguage = null, CancellationToken ct = default)
        => SendAsync<CorporateTransferResponse>(HttpMethod.Post, "v1/corporate/transfers/rtgs", request, ct, Headers(acceptLanguage, idempotencyKey));

    /// <summary>POST /v1/corporate/transfers/xbs — creates a cross-border (XBS) transfer order (not yet placed).</summary>
    public Task<CorporateTransferResponse> CreateCorporateXbsTransferAsync(CreateCorporateTransferRequest request, string? idempotencyKey = null, string? acceptLanguage = null, CancellationToken ct = default)
        => SendAsync<CorporateTransferResponse>(HttpMethod.Post, "v1/corporate/transfers/xbs", request, ct, Headers(acceptLanguage, idempotencyKey));

    /// <summary>GET /v1/corporate/transfers/{transfer_id} — a transfer order.</summary>
    public Task<CorporateTransferResponse> GetCorporateTransferAsync(Guid transferId, string? acceptLanguage = null, CancellationToken ct = default)
        => SendAsync<CorporateTransferResponse>(HttpMethod.Get, $"v1/corporate/transfers/{transferId}", null, ct, Headers(acceptLanguage));

    /// <summary>
    /// POST /v1/corporate/transfers/{transfer_id}/place — places a created order. Pass the one-time
    /// code from <see cref="SendCorporateTransferOtpAsync"/> in <see cref="PlaceCorporateTransferRequest.Otp"/>.
    /// </summary>
    public Task<CorporateTransferResponse> PlaceCorporateTransferAsync(Guid transferId, PlaceCorporateTransferRequest? request = null, string? idempotencyKey = null, string? acceptLanguage = null, CancellationToken ct = default)
        => SendAsync<CorporateTransferResponse>(HttpMethod.Post, $"v1/corporate/transfers/{transferId}/place", request, ct, Headers(acceptLanguage, idempotencyKey));

    /// <summary>GET /v1/corporate/transfers/{transfer_id}/attachments.</summary>
    public Task<CorporateTransferAttachmentsResponse> GetCorporateTransferAttachmentsAsync(Guid transferId, string? acceptLanguage = null, CancellationToken ct = default)
        => SendAsync<CorporateTransferAttachmentsResponse>(HttpMethod.Get, $"v1/corporate/transfers/{transferId}/attachments", null, ct, Headers(acceptLanguage));

    /// <summary>POST /v1/corporate/transfers/{transfer_id}/attachments — appends attachments to a transfer order.</summary>
    public Task<CorporateTransferAttachmentsResponse> AddCorporateTransferAttachmentsAsync(Guid transferId, AddCorporateTransferAttachmentsRequest request, string? idempotencyKey = null, string? acceptLanguage = null, CancellationToken ct = default)
        => SendAsync<CorporateTransferAttachmentsResponse>(HttpMethod.Post, $"v1/corporate/transfers/{transferId}/attachments", request, ct, Headers(acceptLanguage, idempotencyKey));

    /// <summary>
    /// POST /v1/corporate/transfers/otp — sends a one-time code to the customer's registered phone.
    /// Use it for <see cref="MakeCorporateInternalTransferAsync"/> or <see cref="PlaceCorporateTransferAsync"/>.
    /// This call and the transfer need different idempotency keys.
    /// </summary>
    public Task<SendCorporateTransferOtpResponse> SendCorporateTransferOtpAsync(string? acceptLanguage = null, CancellationToken ct = default)
        => SendAsync<SendCorporateTransferOtpResponse>(HttpMethod.Post, "v1/corporate/transfers/otp", null, ct, Headers(acceptLanguage));

    /// <summary>
    /// POST /v1/corporate/transfers/internal — same-currency transfer within HashBank. Requires
    /// <see cref="MakeCorporateInternalTransferRequest.Otp"/>. On 503 the code is already spent:
    /// check the transfer status before retrying.
    /// </summary>
    public Task<MakeCorporateInternalTransferResponse> MakeCorporateInternalTransferAsync(MakeCorporateInternalTransferRequest request, string? idempotencyKey = null, string? acceptLanguage = null, CancellationToken ct = default)
        => SendAsync<MakeCorporateInternalTransferResponse>(HttpMethod.Post, "v1/corporate/transfers/internal", request, ct, Headers(acceptLanguage, idempotencyKey));

    /// <summary>POST /v1/embedded/transfers/rtgs — creates an RTGS transfer.</summary>
    public Task<EmbeddedTransferResponse> CreateEmbeddedRtgsTransferAsync(CreateEmbeddedTransferRequest request, string? idempotencyKey = null, CancellationToken ct = default)
        => SendAsync<EmbeddedTransferResponse>(HttpMethod.Post, "v1/embedded/transfers/rtgs", request, ct, Headers(null, idempotencyKey));

    /// <summary>GET /v1/embedded/transfers/{transfer_id}.</summary>
    public Task<EmbeddedTransferResponse> GetEmbeddedTransferAsync(Guid transferId, CancellationToken ct = default)
        => SendAsync<EmbeddedTransferResponse>(HttpMethod.Get, $"v1/embedded/transfers/{transferId}", null, ct);

    /// <summary>GET /v1/embedded/transfers/by-external/{external_reference_id}.</summary>
    public Task<EmbeddedTransferResponse> GetEmbeddedTransferByExternalReferenceAsync(string externalReferenceId, CancellationToken ct = default)
        => SendAsync<EmbeddedTransferResponse>(HttpMethod.Get, $"v1/embedded/transfers/by-external/{Uri.EscapeDataString(externalReferenceId)}", null, ct);

    /// <summary>POST /v1/payments/transfer/estimate — indicative amounts and fee; nothing is moved.</summary>
    public Task<EstimateTransferResponse> EstimatePaymentTransferAsync(EstimateTransferRequest request, string? idempotencyKey = null, CancellationToken ct = default)
        => SendPaymentsAsync<EstimateTransferResponse>(HttpMethod.Post, "v1/payments/transfer/estimate", request, idempotencyKey, ct);

    /// <summary>POST /v1/payments/transfer — executes a transfer from an estimate.</summary>
    public Task<SubmitTransferResponse> SubmitPaymentTransferAsync(SubmitTransferRequest request, string? idempotencyKey = null, CancellationToken ct = default)
        => SendPaymentsAsync<SubmitTransferResponse>(HttpMethod.Post, "v1/payments/transfer", request, idempotencyKey, ct);

    /// <summary>GET /v1/payments/transfer/by-transferId/{transferId}.</summary>
    public Task<GetPaymentTransferResponse> GetPaymentTransferAsync(Guid transferId, CancellationToken ct = default)
        => SendPaymentsAsync<GetPaymentTransferResponse>(HttpMethod.Get, $"v1/payments/transfer/by-transferId/{transferId}", null, null, ct);

    /// <summary>GET /v1/payments/transfer/by-external/{externalTransferId}.</summary>
    public Task<GetPaymentTransferResponse> GetPaymentTransferByExternalIdAsync(string externalTransferId, CancellationToken ct = default)
        => SendPaymentsAsync<GetPaymentTransferResponse>(HttpMethod.Get, $"v1/payments/transfer/by-external/{Uri.EscapeDataString(externalTransferId)}", null, null, ct);

    /// <summary>GET /v1/payments/transfer/list. <paramref name="from"/> and <paramref name="to"/> are Unix timestamps.</summary>
    public Task<ListPaymentTransfersResponse> ListPaymentTransfersAsync(
        long? from = null,
        long? to = null,
        string? currency = null,
        PaymentTransferStatus? status = null,
        bool includeOutgoing = true,
        bool includeIncoming = true,
        CancellationToken ct = default)
    {
        var query = new StringBuilder($"?Out={(includeOutgoing ? "true" : "false")}&In={(includeIncoming ? "true" : "false")}");
        if (from.HasValue)
            query.Append("&from=").Append(from.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        if (to.HasValue)
            query.Append("&to=").Append(to.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        if (!string.IsNullOrWhiteSpace(currency))
            query.Append("&currency=").Append(Uri.EscapeDataString(currency.Trim().ToUpperInvariant()));
        if (status.HasValue)
            query.Append("&status=").Append(status.Value.ToString());

        return SendPaymentsAsync<ListPaymentTransfersResponse>(HttpMethod.Get, $"v1/payments/transfer/list{query}", null, null, ct);
    }

    /// <summary>GET /v1/payments/channels/balances/with/{relatedChannelId} — main-account balances held with a related channel.</summary>
    public Task<GetPaymentBalancesResponse> GetPaymentBalancesAsync(Guid relatedChannelId, CancellationToken ct = default)
        => SendPaymentsAsync<GetPaymentBalancesResponse>(HttpMethod.Get, $"v1/payments/channels/balances/with/{relatedChannelId}", null, null, ct);

    /// <summary>GET /v1/payments/core-transactions — statement transactions of a legal-entity account.</summary>
    public Task<ListStatementTransactionsResponse> ListPaymentCoreTransactionsAsync(
        string relatedChannelName,
        string ccy,
        string accountNumber,
        string cultureId = "en-US",
        int pageNumber = 1,
        int pageItemsCount = 20,
        CancellationToken ct = default)
    {
        var query = $"?relatedChannelName={Uri.EscapeDataString(relatedChannelName)}"
                    + $"&ccy={Uri.EscapeDataString(ccy.Trim().ToUpperInvariant())}"
                    + $"&accountNumber={Uri.EscapeDataString(accountNumber.Trim())}"
                    + $"&cultureId={Uri.EscapeDataString(cultureId)}"
                    + $"&pageNumber={pageNumber}&pageItemsCount={pageItemsCount}";
        return SendPaymentsAsync<ListStatementTransactionsResponse>(HttpMethod.Get, $"v1/payments/core-transactions{query}", null, null, ct);
    }

    private static Action<HttpRequestMessage> Headers(string? acceptLanguage, string? idempotencyKey = null)
        => request =>
        {
            if (!string.IsNullOrWhiteSpace(acceptLanguage))
                request.Headers.AcceptLanguage.ParseAdd(acceptLanguage);
            if (!string.IsNullOrWhiteSpace(idempotencyKey))
                request.Headers.TryAddWithoutValidation("Idempotency-Key", idempotencyKey);
        };

    private async Task<T> SendPaymentsAsync<T>(HttpMethod method, string requestUri, object? body, string? idempotencyKey, CancellationToken ct)
    {
        var result = await SendAsync<PaymentsResult<T>>(method, requestUri, body, ct, Headers(null, idempotencyKey), GatewayJson.PaymentsOptions)
            .ConfigureAwait(false);
        if (!result.Success || result.Data is null)
            throw new JsonException($"Gateway payments call failed: {result.ErrorCode} {result.ErrorMessage}".Trim());
        return result.Data;
    }

    private async Task<T> SendAsync<T>(
        HttpMethod method,
        string requestUri,
        object? body,
        CancellationToken ct,
        Action<HttpRequestMessage>? configure = null,
        JsonSerializerOptions? jsonOptions = null)
    {
        jsonOptions ??= GatewayJson.Options;
        using var request = new HttpRequestMessage(method, requestUri);
        request.Headers.Accept.ParseAdd("application/json");
        configure?.Invoke(request);

        if (body is not null)
        {
            var json = JsonSerializer.Serialize(body, jsonOptions);
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }

        using var response = await _httpClient.SendAsync(request, ct).ConfigureAwait(false);
        return await ReadSuccessAsync<T>(response, ct, jsonOptions).ConfigureAwait(false);
    }

    private async Task<GatewayFileResponse> SendFileAsync(
        HttpMethod method,
        string requestUri,
        CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, requestUri);
        using var response = await _httpClient.SendAsync(request, ct).ConfigureAwait(false);
        await EnsureSuccessAsync(response, ct).ConfigureAwait(false);

        var content = response.Content is null
            ? []
            : await response.Content.ReadAsByteArrayAsync(ct).ConfigureAwait(false);

        return new GatewayFileResponse
        {
            Content = content,
            ContentType = response.Content?.Headers.ContentType?.ToString(),
            FileName = response.Content?.Headers.ContentDisposition?.FileNameStar
                ?? response.Content?.Headers.ContentDisposition?.FileName?.Trim('"')
        };
    }

    private async Task SendNoContentAsync(HttpMethod method, string requestUri, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, requestUri);
        request.Headers.Accept.ParseAdd("application/json");
        using var response = await _httpClient.SendAsync(request, ct).ConfigureAwait(false);
        await EnsureSuccessAsync(response, ct).ConfigureAwait(false);
    }

    private static async Task<T> ReadSuccessAsync<T>(HttpResponseMessage response, CancellationToken ct, JsonSerializerOptions? jsonOptions = null)
    {
        await EnsureSuccessAsync(response, ct).ConfigureAwait(false);
        var json = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        var result = JsonSerializer.Deserialize<T>(json, jsonOptions ?? GatewayJson.Options);
        return result ?? throw new JsonException($"Gateway returned an empty or invalid {typeof(T).Name} response.");
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode)
            return;

        var body = response.Content is null
            ? string.Empty
            : await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);

        throw new GatewayApiException(response, body);
    }
}
