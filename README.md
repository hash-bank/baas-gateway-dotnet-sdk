# HashBank Gateway .NET SDK

![SDK](https://img.shields.io/badge/SDK-HashBank%20Gateway-111827?style=for-the-badge)
![.NET](https://img.shields.io/badge/.NET-8%20%7C%2010-512BD4?style=for-the-badge&logo=dotnet)
![RFC 9421](https://img.shields.io/badge/RFC%209421-HTTP%20Signatures-0F766E?style=for-the-badge)
![Ed25519](https://img.shields.io/badge/Ed25519-Signatures-1F2937?style=for-the-badge)
![License](https://img.shields.io/badge/License-MIT-0A0A0A?style=for-the-badge)

Production-ready .NET SDK and NuGet package for HashBank Gateway authorization, request signing, response verification, and Gateway API usage.

The SDK removes the low-level complexity of HashBank Gateway integration:

- Generates and validates Ed25519 key pairs.
- Signs requests using the HashBank Gateway RFC 9421 profile.
- Adds required Gateway headers consistently.
- Adds `Content-Digest` and `Idempotency-Key` for mutating requests.
- Provides manual signed-response verification helper.
- Provides a typed .NET Gateway client for the full v1 flow.

Store production private keys in your secret manager. Do not commit private keys or paste production keys into browser tooling.

## Contents

- [Architecture](#architecture)
- [SDK Matrix](#sdk-matrix)
- [Gateway Authorization Model](#gateway-authorization-model)
- [.NET Quick Start](#net-quick-start)
- [.NET Typed Gateway Client](#net-typed-gateway-client)
- [Request Signing Profile](#request-signing-profile)
- [Response Verification](#response-verification)
- [Configuration Reference](#configuration-reference)
- [Packaging](#packaging)
- [Repository Layout](#repository-layout)
- [Security Checklist](#security-checklist)
- [License](#license)

## Architecture

```mermaid
sequenceDiagram
    autonumber
    participant App as Client Application
    participant SDK as HashBank Gateway .NET SDK
    participant Portal as Developer Portal
    participant Gateway as HashBank Gateway

    App->>SDK: Configure clientId, product definition, private/public PEM
    SDK->>SDK: Derive keyId from public key
    App->>SDK: Send Gateway request
    SDK->>SDK: Build Content-Digest and RFC 9421 signature
    SDK->>Gateway: Signed HTTP request
    Gateway->>Portal: Resolve client product and active public key
    Portal-->>Gateway: Product code, issuer, active key
    Gateway->>Gateway: Verify signature and idempotency
    Gateway-->>SDK: JSON response + optional response signature
    SDK-->>App: Typed response or GatewayApiException
```

## SDK Matrix

| SDK | Status | Runtime | Scope |
| --- | --- | --- | --- |
| `.NET` | Ready | `.NET 8`, `.NET 10` | Full typed Gateway v1 client, request signing, response verification, key generation |

Repository name:

```text
hash-baas-gateway-dotnet-sdk
```

## Gateway Authorization Model

HashBank Gateway uses signed HTTP requests instead of bearer-token authorization for partner-facing Gateway operations.

Embedded Gateway requests must include:

| Header / Option | Example | Description |
| --- | --- | --- |
| `X-Client-Id` | `00000000-0000-0000-0000-000000000000` | Developer Portal client identifier |
| `X-Product-Code` | `TEST_PRODUCT` | Product definition code received by Gateway |
| `X-Audit-User-Id` | `my-service` | Calling service or user identifier |
| `X-Audit-Source-Type` | `Backend` | Calling channel |
| `Signature-Input` | `sig1=(...)` | RFC 9421 signature metadata |
| `Signature` | `sig1=:...:` | Ed25519 signature |
| `Content-Digest` | `sha-256=:...:` | Required for body-bearing and mutating requests |
| `Idempotency-Key` | GUID | Required for mutating requests |

Gateway resolves the real internal product code from:

```text
X-Client-Id + X-Product-Code
```

The SDK signs the product definition code exactly as sent in `X-Product-Code`.

Corporate Gateway requests (`v1/corporate/*`) use the **same** RFC 9421 HTTP signature profile and the **same** signed header set as embedded — there is **no** bearer token and **no** `Authorization` header. The SDK signs corporate requests exactly like embedded ones (including `X-Client-Id`); the corporate customer is resolved from the signing key, not from a token.

Corporate Gateway requests include the same headers as embedded:

| Header / Option | Example | Description |
| --- | --- | --- |
| `X-Client-Id` | `00000000-0000-0000-0000-000000000000` | Developer Portal client identifier |
| `X-Product-Code` | `TEST_PRODUCT` | Product definition code received by Gateway |
| `X-Audit-User-Id` | `my-service` | Calling service or user identifier |
| `X-Audit-Source-Type` | `Backend` | Calling channel |
| `Signature-Input` | `sig1=(...)` | RFC 9421 signature metadata |
| `Signature` | `sig1=:...:` | Ed25519 signature |
| `Content-Digest` | `sha-256=:...:` | Required for body-bearing and mutating requests |
| `Idempotency-Key` | GUID | Required for mutating requests |

## .NET Quick Start

### Install from NuGet

```bash
dotnet add package Hash.BaaS.Gateway.Sdk
```

For local development before publishing a new package version, reference the project directly:

```bash
dotnet add reference ../hash-baas-gateway-dotnet-sdk/src/Hash.BaaS.Gateway.Sdk/Hash.BaaS.Gateway.Sdk.csproj
```

### Generate Keys

Generate an Ed25519 key pair for Developer Portal registration:

```csharp
using Hash.BaaS.Gateway.Sdk;

var keyPair = GatewayKeyGenerator.Generate();

Console.WriteLine(keyPair.KeyId);
Console.WriteLine(keyPair.PublicKeyPem);
Console.WriteLine(keyPair.PrivateKeyPem);
```

Register `PublicKeyPem` in Developer Portal. Keep `PrivateKeyPem` only in your application secret store.

Validate a configured key pair before deployment:

```csharp
GatewayKeyGenerator.ValidateKeyPair(privateKeyPem, publicKeyPem);
```

Derive the key ID from an existing public key:

```csharp
var keyId = GatewayKeyGenerator.DeriveKeyId(publicKeyPem);
```

The .NET SDK derives `keyid` automatically from `PublicKeyPem` during signing.

### Create Client

```csharp
using Hash.BaaS.Gateway.Sdk;

var options = new GatewaySdkOptions
{
    BaseAddress = new Uri("https://gateway.example.com/"),
    ClientId = "00000000-0000-0000-0000-000000000000",
    ProductCode = "TEST_PRODUCT",
    PrivateKeyPem = privateKeyPem,
    PublicKeyPem = publicKeyPem,
    AuditUserId = "my-service",
    AuditSourceType = "Backend"
};

var gateway = HashBaasGatewayClient.Create(options);

// Terms are returned as a product-scoped, active-only list.
var response = await gateway.GetTermsAsync("en-US");
foreach (var term in response.Terms)
{
    Console.WriteLine($"{term.TermId} {term.TermName} (mandatory: {term.IsMandatory})");
}
```

## .NET Typed Gateway Client

### System, Terms, and Country Eligibility

```csharp
await gateway.GetStatusAsync();

// GetTermsAsync returns a product-scoped, active-only list of terms.
// Response shape: { "terms": [ { term_id, term_name, term_title, term_content, url, is_mandatory } ] }
var termsResponse = await gateway.GetTermsAsync("en-US");
IReadOnlyList<TermModel> terms = termsResponse.Terms;
var mandatoryTermIds = terms.Where(t => t.IsMandatory).Select(t => t.TermId).ToArray();

var requirements = await gateway.GetCountryOnboardingRequirementsAsync();
var georgia = await gateway.GetCountryOnboardingRequirementsAsync("GE");
```

### Onboarding

```csharp
var person = await gateway.CreatePersonAsync(createPersonRequest);

await gateway.GetPersonAsync(person.Person.Id);
await gateway.GetPersonByExternalIdAsync("external-person-001");
await gateway.UpdatePersonAsync(person.Person.Id, updatePersonRequest);
await gateway.DeactivatePersonAsync(person.Person.Id);
```

### KYC

```csharp
var check = await gateway.CreateKycCheckAsync(createKycCheckRequest);
var kycCheckId = Guid.Parse(check.KycCheckId);

await gateway.UploadKycDocumentAsync(new UploadKycDocumentRequest
{
    KycCheckId = check.KycCheckId,
    Type = IdvDocumentType.IDVDocument,
    Subtype = IdvDocumentSubtype.Passport,
    FileContent = File.OpenRead("passport.jpg"),
    FileName = "passport.jpg",
    ContentType = "image/jpeg",
    Number = "P1234567",
    Issuer = "GEO"
});

await gateway.InitiateKycCheckAsync(kycCheckId);
await gateway.GetKycCheckAsync(kycCheckId);
await gateway.DeleteKycCheckAsync(kycCheckId);
```

### Accounts

```csharp
var account = await gateway.CreateAccountAsync(createAccountRequest);
var accountId = Guid.Parse(account.Account.Id);

await gateway.GetAccountAsync(accountId);
await gateway.GetAccountCardsAsync(accountId);
await gateway.CloseAccountAsync(accountId, new CloseAccountPatchRequest
{
    CloseReason = AccountCloseReason.ClosedByClient
});
```

### Cards

```csharp
var card = await gateway.CreateCardAsync(createCardRequest);
var cardId = Guid.Parse(card.Card.Id);

await gateway.GetCardAsync(cardId);
await gateway.ActivateCardAsync(cardId);
await gateway.PrepareDigitalCardViewAsync(cardId);
await gateway.BlockCardAsync(cardId, new BlockCardRequest
{
    BlockType = ApiBlockType.BlockedByCardholder
});
await gateway.UnblockCardAsync(cardId);
await gateway.ResetCardPinCounterAsync(cardId);
```

### PIN Management

```csharp
var pinKey = await gateway.GeneratePinKeyAsync(cardId, acceptLanguage: "en-US");

await gateway.SetPinAsync(cardId, new SetPinRequest
{
    PinSet = new PinSetRequestModel
    {
        RequestId = pinKey.PinKey.RequestId,
        PinBlock = encryptedPinBlockHex,
        EncryptedSessionZpk = encryptedSessionZpkBase64
    }
});
```

### Corporate Accounts

Corporate endpoints use the same Ed25519 HTTP-signature authorization as embedded — no bearer token is required or accepted; the corporate customer is resolved from the signing key.

```csharp
var createdAccounts = await gateway.CreateCorporateAccountsAsync(
    new CreateCorporateAccountRequest
    {
        Account = new CreateCorporateAccountModel
        {
            CurrencyCodes = ["GEL", "USD"],
            Name = "Corporate Operating Account",
            ExternalId = "corp-account-001"
        }
    });

var accounts = await gateway.ListCorporateAccountsAsync(
    currency: "GEL",
    statuses: [AccountStatus.Active]);

var accountId = accounts.Accounts[0].AccountId;
await gateway.GetCorporateAccountAsync(accountId);
await gateway.GetCorporateAccountBalancesAsync(accountId);
await gateway.GetCorporateAccountRequisitesAsync(accountId);
await gateway.GetCorporateAccountRestrictionsAsync(accountId);
await gateway.RenameCorporateAccountAsync(
    accountId,
    new RenameCorporateAccountRequest
    {
        Account = new RenameCorporateAccountModel { Name = "Updated Corporate Account" }
    });
await gateway.AddCorporateAccountCurrencyAsync(
    accountId,
    new AddCorporateAccountCurrencyRequest { CurrencyCode = "EUR" });
```

Close is terminal:

```csharp
await gateway.CloseCorporateAccountAsync(
    accountId,
    new CloseCorporateAccountRequest { CloseReason = AccountCloseReason.ClosedByClient });
```

Download statement files:

```csharp
var statement = await gateway.DownloadCorporateAccountStatementAsync(
    accountId,
    StatementFormat.Xlsx,
    fromDate: new DateOnly(2026, 1, 1),
    toDate: new DateOnly(2026, 1, 31),
    language: "en");

File.WriteAllBytes(statement.FileName ?? "statement.xlsx", statement.Content);
```

### Corporate Cards

```csharp
var designTypes = await gateway.ListCorporateCardDesignTypesAsync();

var createdCard = await gateway.CreateCorporateCardAsync(
    new CreateCorporateCardRequest
    {
        Card = new CreateCorporateCardModel
        {
            AccountNumber = "GE12NB0000000123456789",
            Currency = "GEL",
            CardDesignTypeId = designTypes.DesignTypes[0].DesignId,
            IsVirtual = true,
            ExternalId = "corp-card-001",
            NameOnCard = "GIORGI BERIDZE",
            Assignee = new AssigneePersonModel
            {
                Name = "Giorgi",
                Surname = "Beridze",
                DateOfBirth = new DateOnly(1988, 6, 14),
                CitizenshipCountryCode = "GE",
                PersonalId = "01023456789",
                Phone = "+995555111111"
            }
        }
    });

var cards = await gateway.ListCorporateCardsAsync(
    accountId: accountId,
    cardStatuses: [CardStatus.Active, CardStatus.Blocked]);

var cardId = cards.Cards[0].CardId;
await gateway.GetCorporateCardAsync(cardId);
await gateway.ActivateCorporateCardAsync(cardId);
await gateway.PrepareCorporateDigitalCardViewAsync(cardId);
await gateway.FreezeCorporateCardAsync(cardId);
await gateway.UnfreezeCorporateCardAsync(cardId);
await gateway.ResetCorporateCardPinCounterAsync(cardId);
await gateway.CloseCorporateCardAsync(cardId);
```

Corporate PIN flow:

```csharp
var corporatePinKey = await gateway.GenerateCorporatePinKeyAsync(
    cardId,
    acceptLanguage: "en-US");

await gateway.SetCorporatePinAsync(
    cardId,
    new SetPinRequest
    {
        PinSet = new PinSetRequestModel
        {
            RequestId = corporatePinKey.PinKey.RequestId,
            PinBlock = encryptedPinBlockHex,
            EncryptedSessionZpk = encryptedSessionZpkBase64
        }
    });
```

### Corporate Transactions

```csharp
var transactions = await gateway.ListCorporateTransactionsAsync(
    cardId: cardId,
    accountNumber: "GE00...",
    currency: "GEL",
    transactionStatuses: [TransactionStatus.Posted],
    currencyCode: "USD",
    fromDate: new DateOnly(2026, 1, 1),
    toDate: new DateOnly(2026, 12, 31));

if (transactions.Transactions.Count > 0)
{
    var id = transactions.Transactions[0].TransactionId;
    await gateway.GetCorporateTransactionAsync(id);

    // Sectioned, display-ready details (title, amounts, fee, processing status, sections of fields).
    var details = await gateway.GetCorporateTransactionDetailsAsync(id, acceptLanguage: "en-US");
}
```

### Corporate FX — Rates & Exchange

```csharp
// Rate board for a pair (no amount).
var board = await gateway.GetCorporateRateBoardAsync("USD", "GEL");
// board.SellRate, board.BuyRate

// Indicative, customer-scoped conversion quote (amount supplied).
var quote = await gateway.GetCorporateConversionQuoteAsync("USD", "GEL", amount: 150m);
// quote.ConvertedAmount, quote.Rate

// Own-accounts, market-rate exchange. from == to is valid (each currency shares one IBAN).
var exchange = await gateway.MakeCorporateExchangeAsync(new MakeCorporateExchangeRequest
{
    FromAccountNumber = "GE00...",
    ToAccountNumber   = "GE00...",
    Amount            = 150m,
    Currency          = "USD",
    ToCurrency        = "GEL",
});
// exchange.Id
```

### Corporate Transfers

Interbank transfers (SEPA, SWIFT, RTGS, XBS) are created first, then placed with a one-time code.
Internal transfers (same currency, within HashBank) move money in one call, also with a one-time code.
Each money-moving call takes an optional `idempotencyKey`: pass the same key when you retry a request,
so a retry never creates a second transfer. The one-time code call and the transfer need different keys.

```csharp
// 1. Price it and see which channels are available.
var calc = await gateway.CalculateCorporateTransferAsync(new CalculateCorporateTransferRequest
{
    AccountNumber    = "DE89...",
    CountryCodeShort = "DE",
    FromCurrency     = "EUR",
    ToCurrency       = "EUR",
    FromAmount       = 250m,
    TransferType     = CorporateTransferType.B2B,
    Channel          = CorporateTransferChannel.Sepa,
});

// 2. Create the order (also: CreateCorporateSwiftTransferAsync / Rtgs / Xbs).
var fee = calc.Fees[0];
var order = await gateway.CreateCorporateSepaTransferAsync(new CreateCorporateTransferRequest
{
    TransferType          = CorporateTransferType.B2B,
    AmountType            = CorporateTransferAmountType.Sender,
    CountryCodeShort      = "DE",
    SenderAccountNumber   = "GE00...",
    SenderCurrency        = "EUR",
    SenderAmount          = 250m,
    RecipientCurrency     = "EUR",
    RecipientAmount       = fee.RecipientAmount,
    PaymentAmount         = fee.PaymentAmount,
    TotalAmount           = fee.TotalAmount,
    Rate                  = calc.Rate,
    Fee                   = fee.FeeAmount,
    FeeType               = fee.Type,
    OrderPurposeOfPayment = "Invoice 42",
    Recipient = new CorporateTransferRecipient { Iban = "DE89...", OrganizationName = "ACME GmbH" },
}, idempotencyKey: orderKey);

// 3. Send a one-time code, then place the order with it.
var otp = await gateway.SendCorporateTransferOtpAsync();   // otp.PhoneMask, otp.ExpiresInSeconds
var placed = await gateway.PlaceCorporateTransferAsync(order.Id,
    new PlaceCorporateTransferRequest { Otp = codeFromUser }, idempotencyKey: placeKey);

// Internal transfer within HashBank (same currency).
await gateway.SendCorporateTransferOtpAsync();
var internalTransfer = await gateway.MakeCorporateInternalTransferAsync(new MakeCorporateInternalTransferRequest
{
    FromAccountNumber = "GE00...",
    ToAccountNumber   = "GE00...",
    Currency          = "GEL",
    Amount            = 100m,
    Description       = "Payment",
    BeneficiaryName   = "Beneficiary LLC",
    Otp               = codeFromUser,
}, idempotencyKey: transferKey);
// internalTransfer.TransactionId (may be null until posted), internalTransfer.LongOpId
```

Other calls: `GetCorporateTransferAsync`, `LookupCorporateBeneficiaryAsync(iban)`,
`GetCorporateTransferAttachmentsAsync`, `AddCorporateTransferAttachmentsAsync`.
A 503 from `MakeCorporateInternalTransferAsync` means the code was already spent: check the transfer
status before retrying with a new code.

### Embedded Transfers

```csharp
var transfer = await gateway.CreateEmbeddedRtgsTransferAsync(new CreateEmbeddedTransferRequest
{
    ExternalReferenceId = "your-ref-001",
    SenderAccountNumber = "GE00...",
    SenderCurrency      = "GEL",
    SenderAmount        = 100m,
    RecipientCurrency   = "GEL",
    RecipientAmount     = 100m,
    Recipient = new EmbeddedTransferRecipient { Iban = "GE00...", FirstName = "Nino", LastName = "Beridze" },
}, idempotencyKey: transferKey);

var byId  = await gateway.GetEmbeddedTransferAsync(transfer.Id);
var byRef = await gateway.GetEmbeddedTransferByExternalReferenceAsync("your-ref-001");
// byRef.Status: Accepted, PendingApproval, SentToAts, Completed, Rejected
```

### Payments

Payments endpoints use camelCase JSON and a `{ success, data, errorMessage, errorCode }` envelope.
The SDK unwraps `data` and returns it directly.

```csharp
var estimate = await gateway.EstimatePaymentTransferAsync(new EstimateTransferRequest
{
    DestinationChannel = "destination-channel",
    Amount             = 50m,
    Currency           = "USD",
    SourceUser         = new PaymentUserInfoModel { IdentifierType = PaymentIdentifierType.Iban, Identifier = "GE00..." },
    DestinationUser    = new PaymentUserInfoModel { IdentifierType = PaymentIdentifierType.Username, Identifier = "user" },
});

var submitted = await gateway.SubmitPaymentTransferAsync(new SubmitTransferRequest
{
    EstimateId         = estimate.EstimateId,
    ExternalTransferId = "your-transfer-001",
}, idempotencyKey: transferKey);

var transfer  = await gateway.GetPaymentTransferAsync(submitted.TransferId);
var list      = await gateway.ListPaymentTransfersAsync(status: PaymentTransferStatus.Completed);
var balances  = await gateway.GetPaymentBalancesAsync(relatedChannelId);
var statement = await gateway.ListPaymentCoreTransactionsAsync("channel-name", "USD", "GE00...");
```

### Error Handling

Non-success responses throw `GatewayApiException` and keep the raw Gateway response:

```csharp
try
{
    await gateway.CreateAccountAsync(request);
}
catch (GatewayApiException ex)
{
    Console.WriteLine(ex.StatusCode);
    Console.WriteLine(ex.ResponseBody);
    Console.WriteLine(ex.Detail); // underlying cause; only filled outside Production
}
```

## Request Signing Profile

Body-less requests sign:

```text
"@method" "@target-uri" "@authority"
"x-product-code" "x-client-id" "x-audit-source-type" "x-audit-user-id"
```

Corporate requests sign the **same** component set as the embedded requests (including `x-client-id`); there is no `authorization` component.

Body-bearing and mutating requests sign:

```text
"@method" "@target-uri" "@authority"
"content-digest" "content-type"
"x-product-code" "x-client-id" "x-audit-source-type" "x-audit-user-id"
"idempotency-key"
```

Signature metadata:

```text
label = "sig1"
alg   = "ed25519"
tag   = "hash-baas-v1"
```

For `POST`, `PUT`, `PATCH`, and `DELETE`, the SDK automatically adds:

- `Content-Digest`
- `Idempotency-Key`
- signed `content-digest`
- signed `content-type`
- signed `idempotency-key`

## Response Verification

Manual response verification is available when you have the Gateway platform public key:

```csharp
var verification = await GatewayResponseVerifier.VerifyAsync(
    response,
    platformPublicKeyPem,
    expectedProductCode: "TEST_PRODUCT");

if (!verification.Verified)
{
    Console.WriteLine(verification.Error);
}
```

Verification checks:

- `Signature-Input`
- `Signature`
- `Content-Digest`
- response body integrity
- Ed25519 signature against the platform public key

## Configuration Reference

```json
{
  "HashBaasGateway": {
    "BaseAddress": "https://gateway.example.com/",
    "ClientId": "00000000-0000-0000-0000-000000000000",
    "ProductCode": "TEST_PRODUCT",
    "PrivateKeyPem": "-----BEGIN PRIVATE KEY-----...",
    "PublicKeyPem": "-----BEGIN PUBLIC KEY-----...",
    "AuditUserId": "my-service",
    "AuditSourceType": "Backend"
  }
}
```

| Option | Required | Description |
| --- | --- | --- |
| `BaseAddress` | Yes | Gateway base URL |
| `ClientId` | Yes | Developer Portal client ID |
| `ProductCode` | Yes | Product definition code, for example `TEST_PRODUCT` |
| `PrivateKeyPem` | Yes | Ed25519 PKCS#8 private key |
| `PublicKeyPem` | Yes | Ed25519 SPKI public key registered in Developer Portal |
| `AuditUserId` | Yes | Calling service/user identifier |
| `AuditSourceType` | Yes | Calling channel, usually `Backend` |

## Packaging

Build:

```bash
dotnet build src/Hash.BaaS.Gateway.Sdk/Hash.BaaS.Gateway.Sdk.csproj -c Release
```

Pack:

```bash
dotnet pack src/Hash.BaaS.Gateway.Sdk/Hash.BaaS.Gateway.Sdk.csproj -c Release -o artifacts
```

The NuGet package targets:

```text
net8.0
net10.0
```

## Repository Layout

```text
hash-baas-gateway-dotnet-sdk/
|-- src/
|   `-- Hash.BaaS.Gateway.Sdk/        # .NET SDK and NuGet package source
|-- README.md
`-- LICENSE
```

## Security Checklist

- Use separate keys for development, staging, and production.
- Register only public keys in Developer Portal.
- Store private keys in a secret manager or secure environment configuration.
- Rotate keys periodically.
- Validate key pairs before deployment.
- Use response verification when the platform public key is available.
- Do not commit private keys.
- Do not reuse demo keys in production.

## Changelog

### 2.1.0

- Added corporate transfers: `CalculateCorporateTransferAsync`, `CreateCorporate{Sepa,Swift,Rtgs,Xbs}TransferAsync`,
  `GetCorporateTransferAsync`, `PlaceCorporateTransferAsync`, `SendCorporateTransferOtpAsync`,
  `MakeCorporateInternalTransferAsync`, `LookupCorporateBeneficiaryAsync`, and transfer attachments.
- Added `GetCorporateTransactionDetailsAsync` (`GET /v1/corporate/transactions/{id}/details`).
- Added embedded transfers: `CreateEmbeddedRtgsTransferAsync`, `GetEmbeddedTransferAsync`,
  `GetEmbeddedTransferByExternalReferenceAsync`.
- Added payments: estimate, submit, get by id / external id, list, balances and core transactions.
- Optional `idempotencyKey` on money-moving calls, so retries reuse the same key.
- Person: `IpAddressCountryCode` on create, update and response; `VerificationStatus`,
  `VerificationStatusReason` and `CoreStatus` on the response.
- Card: `ClosedAt` on the card response.
- `GatewayApiException.Detail` exposes the error body's `detail` field.
- Deprecated: `CountryOnboardingRequirementModel.CanSubmitPerson` (no longer returned) and
  `PinKeyRequestModel.ChannelId` (ignored by the Gateway). Both are marked `[Obsolete]` and no longer sent.

### 2.0.0

- BREAKING: `GET /v1/embedded/terms` now returns a product-scoped, active-only **list** of terms instead of a single term.
  - `GetTermsResponse.Term` (single `TermModel`) was removed and replaced by `GetTermsResponse.Terms` (`IReadOnlyList<TermModel>`).
  - `TermModel` now carries `TermId` (long?), `TermName`, `TermTitle`, `TermContent`, `Url` (nullable), and `IsMandatory` (bool), matching the wire JSON `{ "terms": [ { "term_id", "term_name", "term_title", "term_content", "url", "is_mandatory" } ] }`.
  - Migration: replace `response.Term` reads with iteration over `response.Terms`.

## License

This repository is licensed under the MIT License. See [LICENSE](LICENSE).
