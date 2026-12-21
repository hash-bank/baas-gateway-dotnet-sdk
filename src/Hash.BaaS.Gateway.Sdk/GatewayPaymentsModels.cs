namespace Hash.BaaS.Gateway.Sdk;

// Payments endpoints (/v1/payments/...) use camelCase JSON and wrap every response in
// { success, data, errorMessage, errorCode }. The SDK unwraps "data" for you.

/// <summary>Response envelope of every /v1/payments endpoint.</summary>
public sealed class PaymentsResult<T>
{
    public bool Success { get; set; }
    public T? Data { get; set; }
    public string? ErrorMessage { get; set; }
    public string? ErrorCode { get; set; }
}

public sealed class PaymentUserInfoModel
{
    public PaymentIdentifierType IdentifierType { get; set; }
    public string Identifier { get; set; } = string.Empty;
}

public sealed class EstimateTransferRequest
{
    public string DestinationChannel { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = string.Empty;
    public PaymentUserInfoModel SourceUser { get; set; } = null!;
    public PaymentUserInfoModel DestinationUser { get; set; } = null!;
}

public sealed class EstimateTransferResponse
{
    public Guid EstimateId { get; set; }
    public string Currency { get; set; } = string.Empty;
    public decimal SourceAmount { get; set; }
    public decimal DestinationAmount { get; set; }
    public string DestinationCurrency { get; set; } = string.Empty;
    public PaymentFeeModel? Fee { get; set; }
}

public sealed class PaymentFeeModel
{
    public PaymentFeeType FeeType { get; set; }
    public decimal FeeAmount { get; set; }
    public string Currency { get; set; } = string.Empty;
}

public sealed class SubmitTransferRequest
{
    public Guid EstimateId { get; set; }
    public string ExternalTransferId { get; set; } = string.Empty;
}

public sealed class SubmitTransferResponse
{
    public Guid TransferId { get; set; }
    public string ExternalTransferId { get; set; } = string.Empty;
    public PaymentTransferStatus TransferStatus { get; set; }
}

public sealed class PaymentTransferModel
{
    public Guid TransferId { get; set; }
    public string ExternalTransferId { get; set; } = string.Empty;
    public string Currency { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal FeeAmount { get; set; }
    public string FeeCurrency { get; set; } = string.Empty;
    public decimal DestinationAmount { get; set; }
    public PaymentTransferStatus TransferStatus { get; set; }
    public string SourceChannel { get; set; } = string.Empty;
    public string DestinationChannel { get; set; } = string.Empty;
    public IReadOnlyDictionary<string, string>? FailureReason { get; set; }
}

public sealed class GetPaymentTransferResponse
{
    public PaymentTransferModel Transfer { get; set; } = null!;
}

public sealed class ListPaymentTransfersResponse
{
    public IReadOnlyList<PaymentTransferModel> Transfers { get; set; } = [];
    public int Total { get; set; }
}

public sealed class PaymentBalanceModel
{
    public string Currency { get; set; } = string.Empty;
    public string AccountNumber { get; set; } = string.Empty;
    public decimal Balance { get; set; }
}

public sealed class GetPaymentBalancesResponse
{
    public Guid RelatedChannelId { get; set; }
    public string RelatedChannelName { get; set; } = string.Empty;
    public IReadOnlyList<PaymentBalanceModel> AccountBalances { get; set; } = [];
}

public sealed class StatementTransactionModel
{
    public long TranId { get; set; }
    public string TranType { get; set; } = string.Empty;
    public string AccountNumber { get; set; } = string.Empty;
    public decimal AmountDebit { get; set; }
    public decimal AmountCredit { get; set; }
    public string Ccy { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? ReceiverName { get; set; }
    public string? ReceiverAccount { get; set; }
    public string? SenderName { get; set; }
    public string? SenderAccountNumber { get; set; }
    public string? ReceiverBankCode { get; set; }
    public string? ReceiverBankName { get; set; }
    public string? SenderBankCode { get; set; }
    public string? SenderBankName { get; set; }
    public string? PayerId { get; set; }
    public string? PayerName { get; set; }
    public DateTime TranDate { get; set; }
}

public sealed class ListStatementTransactionsResponse
{
    public IReadOnlyList<StatementTransactionModel> Transactions { get; set; } = [];
}
