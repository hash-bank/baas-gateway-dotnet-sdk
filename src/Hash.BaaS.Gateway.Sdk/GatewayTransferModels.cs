namespace Hash.BaaS.Gateway.Sdk;

/// <summary>Request for POST /v1/corporate/transfers/calculate — pricing and channel availability for an interbank transfer.</summary>
public sealed class CalculateCorporateTransferRequest
{
    public string? CountryCodeLong { get; set; }
    public string? CountryCodeShort { get; set; }
    public string? AccountNumber { get; set; }
    public string? FromCurrency { get; set; }
    public string? ToCurrency { get; set; }
    public decimal? FromAmount { get; set; }
    public decimal? ToAmount { get; set; }
    public CorporateTransferType? TransferType { get; set; }
    public CorporateTransferChannel? Channel { get; set; }
}

public sealed class CalculateCorporateTransferResponse
{
    public CorporateTransferChannel Channel { get; set; }
    public decimal Rate { get; set; }
    public IReadOnlyList<CorporateTransferFee> Fees { get; set; } = [];
    public decimal MinAmount { get; set; }
    public decimal MaxAmount { get; set; }
    public IReadOnlyList<CorporateTransferAvailableChannel> AvailableChannels { get; set; } = [];
}

public sealed class CorporateTransferFee
{
    public string? Type { get; set; }
    public decimal FeeAmount { get; set; }
    public decimal RecipientAmount { get; set; }
    public decimal PaymentAmount { get; set; }
    public decimal TotalAmount { get; set; }
}

public sealed class CorporateTransferAvailableChannel
{
    public CorporateTransferChannel Channel { get; set; }
    public bool IsAvailable { get; set; }
    public bool InLimit { get; set; }
    public decimal Rate { get; set; }
    public IReadOnlyList<CorporateTransferFee> Fees { get; set; } = [];
}

/// <summary>Response for GET /v1/corporate/transfers/beneficiaries/{iban} — registered holder of a HashBank IBAN.</summary>
public sealed class CorporateBeneficiaryLookupResponse
{
    /// <summary>Individual or Organization.</summary>
    public string HolderType { get; set; } = "Individual";
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? FirstNameLatin { get; set; }
    public string? LastNameLatin { get; set; }
    public string? OrganizationName { get; set; }
}

public sealed class CorporateTransferAddress
{
    public string? Line1 { get; set; }
    public string? Line2 { get; set; }
    public string? City { get; set; }
    public string? PostalCode { get; set; }
    public string? CountrySubdivision { get; set; }
    public string? Country { get; set; }
}

public sealed class CorporateTransferRecipient
{
    public string? Iban { get; set; }
    public string? FirstName { get; set; }
    public string? MiddleName { get; set; }
    public string? LastName { get; set; }
    public string? OrganizationName { get; set; }
    public string? TaxCode { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public string? Nationality { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? BankCode { get; set; }
    public string? BankName { get; set; }
    public string? BankBranchName { get; set; }
    public CorporateTransferAddress? Address { get; set; }
}

/// <summary>
/// Request for POST /v1/corporate/transfers/{sepa|swift|rtgs|xbs}. Pricing fields come from
/// <see cref="CalculateCorporateTransferResponse"/>. The transfer is created, then placed with
/// <see cref="HashBaasGatewayClient.PlaceCorporateTransferAsync"/>.
/// </summary>
public sealed class CreateCorporateTransferRequest
{
    public CorporateTransferType? TransferType { get; set; }
    public CorporateTransferAmountType? AmountType { get; set; }
    public string? CountryCodeShort { get; set; }
    public string? CountryCodeLong { get; set; }
    public string? SenderAccountNumber { get; set; }
    public string? SenderCurrency { get; set; }
    public decimal? SenderAmount { get; set; }
    public string? RecipientCurrency { get; set; }
    public decimal? RecipientAmount { get; set; }
    public decimal? PaymentAmount { get; set; }
    public decimal? TotalAmount { get; set; }
    public decimal? Rate { get; set; }
    public decimal? Fee { get; set; }
    public string? FeeType { get; set; }
    public string? OrderPurposeOfPayment { get; set; }
    public string? SourceOfIncome { get; set; }
    public List<string>? Attachments { get; set; }
    public CorporateTransferRecipient? Recipient { get; set; }
}

public sealed class CorporateTransferResponse
{
    public Guid Id { get; set; }
    public CorporateTransferChannel Channel { get; set; }
    public CorporateTransferType TransferType { get; set; }
    public string? CountryCodeShort { get; set; }
    public string? CountryCodeLong { get; set; }
    public CorporateTransferAmountType AmountType { get; set; }
    public string? RecipientCurrency { get; set; }
    public decimal RecipientAmount { get; set; }
    public decimal Rate { get; set; }
    public string? FeeType { get; set; }
    public decimal Fee { get; set; }
    public string? SenderCurrency { get; set; }
    public decimal SenderAmount { get; set; }
    public decimal PaymentAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public string? SenderAccountNumber { get; set; }
    public string? OrderPurposeOfPayment { get; set; }
    public CorporateTransferRecipient? Recipient { get; set; }
    public IReadOnlyList<string> Attachments { get; set; } = [];
    public IReadOnlyDictionary<string, string?> DataSourceNames { get; set; } = new Dictionary<string, string?>();
}

/// <summary>Request for POST /v1/corporate/transfers/{transfer_id}/place.</summary>
public sealed class PlaceCorporateTransferRequest
{
    /// <summary>One-time code from <see cref="HashBaasGatewayClient.SendCorporateTransferOtpAsync"/>.</summary>
    public string? Otp { get; set; }
}

public sealed class AddCorporateTransferAttachmentsRequest
{
    public List<string>? Attachments { get; set; }
}

public sealed class CorporateTransferAttachmentsResponse
{
    public IReadOnlyList<string> Attachments { get; set; } = [];
}

/// <summary>Response for POST /v1/corporate/transfers/otp.</summary>
public sealed class SendCorporateTransferOtpResponse
{
    public string PhoneMask { get; set; } = string.Empty;
    public DateTimeOffset ExpiresAt { get; set; }
    public int ExpiresInSeconds { get; set; }
}

/// <summary>Request for POST /v1/corporate/transfers/internal — same-currency transfer within HashBank.</summary>
public sealed class MakeCorporateInternalTransferRequest
{
    public string? FromAccountNumber { get; set; }
    public string? ToAccountNumber { get; set; }
    public string? Currency { get; set; }
    public decimal Amount { get; set; }
    public string? Description { get; set; }
    public string? BeneficiaryName { get; set; }
    /// <summary>One-time code from <see cref="HashBaasGatewayClient.SendCorporateTransferOtpAsync"/>. Required.</summary>
    public string? Otp { get; set; }
}

public sealed class MakeCorporateInternalTransferResponse
{
    /// <summary>Core-banking id of the debited leg; omitted when no transaction row has posted yet.</summary>
    public long? TransactionId { get; set; }
    public long LongOpId { get; set; }
}

/// <summary>Response for GET /v1/corporate/transactions/{transaction_id}/details.</summary>
public sealed class GetCorporateTransactionDetailsResponse
{
    public CorporateTransactionDetailsModel TransactionDetails { get; set; } = new();
}

public sealed class CorporateTransactionDetailsModel
{
    public string? Title { get; set; }
    public string? Header { get; set; }
    public string? OpClassGroup { get; set; }
    public decimal Amount { get; set; }
    public string Ccy { get; set; } = string.Empty;
    public decimal AdditionalAmount { get; set; }
    public string AdditionalCcy { get; set; } = string.Empty;
    public decimal Fee { get; set; }
    public string FeeCcy { get; set; } = string.Empty;
    public CorporateTransactionProcessingStatus ProcessingStatus { get; set; }
    public bool CanDownload { get; set; }
    public bool CanReversal { get; set; }
    public bool CanRepeat { get; set; }
    public IReadOnlyList<CorporateTransactionDetailsSection> Sections { get; set; } = [];
}

public sealed class CorporateTransactionDetailsSection
{
    public string SectionName { get; set; } = string.Empty;
    public IReadOnlyList<CorporateTransactionDetailsField> Fields { get; set; } = [];
}

public sealed class CorporateTransactionDetailsField
{
    public string? Attribute { get; set; }
    public string? Value { get; set; }
    public string? Property { get; set; }
}

/// <summary>Request for POST /v1/embedded/transfers/rtgs.</summary>
public sealed class CreateEmbeddedTransferRequest
{
    public string? ExternalReferenceId { get; set; }
    public CorporateTransferType? TransferType { get; set; }
    public CorporateTransferAmountType? AmountType { get; set; }
    public string? CountryCodeShort { get; set; }
    public string? CountryCodeLong { get; set; }
    public string? SenderAccountNumber { get; set; }
    public string? SenderCurrency { get; set; }
    public decimal SenderAmount { get; set; }
    public string? RecipientCurrency { get; set; }
    public decimal RecipientAmount { get; set; }
    public decimal PaymentAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal Rate { get; set; }
    public decimal Fee { get; set; }
    public string? FeeType { get; set; }
    public string? OrderPurposeOfPayment { get; set; }
    public string? Description { get; set; }
    public EmbeddedTransferSender? Sender { get; set; }
    public EmbeddedTransferRecipient? Recipient { get; set; }
}

public sealed class EmbeddedTransferResponse
{
    public Guid Id { get; set; }
    public string? ExternalReferenceId { get; set; }
    public EmbeddedTransferStatus Status { get; set; }
    public CorporateTransferChannel? Channel { get; set; }
    public CorporateTransferType? TransferType { get; set; }
    public CorporateTransferAmountType? AmountType { get; set; }
    public string? CountryCodeShort { get; set; }
    public string? CountryCodeLong { get; set; }
    public string? SenderAccountNumber { get; set; }
    public string? SenderCurrency { get; set; }
    public decimal SenderAmount { get; set; }
    public string? RecipientCurrency { get; set; }
    public decimal RecipientAmount { get; set; }
    public decimal PaymentAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal Rate { get; set; }
    public decimal Fee { get; set; }
    public string? FeeType { get; set; }
    public string? OrderPurposeOfPayment { get; set; }
    public string? Description { get; set; }
    public EmbeddedTransferSender? Sender { get; set; }
    public EmbeddedTransferRecipient? Recipient { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class EmbeddedTransferSender
{
    public string? Name { get; set; }
    public string? CountryOfResidence { get; set; }
    public string? BirthDate { get; set; }
    public string? CityOfBirth { get; set; }
    public string? CountryOfBirth { get; set; }
}

public sealed class EmbeddedTransferRecipient
{
    public string? Iban { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? OrganizationName { get; set; }
    public string? CountryOfResidence { get; set; }
    public string? BankCode { get; set; }
    public string? BankName { get; set; }
}
