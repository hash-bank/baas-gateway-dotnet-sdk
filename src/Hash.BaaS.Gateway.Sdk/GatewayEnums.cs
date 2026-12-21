namespace Hash.BaaS.Gateway.Sdk;

public enum AccountCloseReason { ClosedByCardholder, ClosedByClient, ClosedByIssuer, ClosedBySystem }
public enum AccountStatus { Active, Blocked, Closing, Closed }
public enum ApiBlockType { BlockedByCardUser, BlockedByCardholder, BlockedByCardholderViaPhone, BlockedByClient, BlockedByIssuer, Counterfeit, Fraudulent, Lost, Stolen }
public enum CardStatus { Created, Personalized, Ordered, Dispatched, Active, Blocked, Closing, Closed, Expired, AwaitingRenewal }
public enum CardType { Virtual, ChipAndPin, ChipAndPinAnonymous }
public enum Gender { Male = 1, Female = 2 }
public enum IdvDocumentSubtype { NationalIDFront, NationalIDBack, Passport, ResidencePermitFront, ResidencePermitBack }
public enum IdvDocumentType { IDVDocument, IDVReport, IDVSelfieImage }
public enum IdvResultSource { Jumio, Onfido, Sumsub, Veriff }
public enum IdvResultStatus { Approved, Consider, Declined }
public enum KycCheckRejectReason { BlurryImage, DifferentBirthdate, DocumentDamaged, ExpiredDocument, InformationOnDocumentPartlyCovered, NameMismatch, PersonUnder18YearsOfAge, Other }
public enum KycCheckStatus { Mock, Created, Initiated, Pending, Approved, Rejected, Deleted }
public enum KycStatus { NotConfirmed, Pending, PendingManual, Rejected, Verified }
public enum PersonStatus { Active, Deactivated, Rejected }
public enum RestrictionType { Incasso, Seizure }
public enum StatementFormat { Xlsx, Xml, Pdf }
public enum TransactionStatus { Authorized, Posted, Reversed, Released, Declined }
public enum VerificationStatus { Registered = 0, Verified = 1, Identified = 2, Rejected = 3, InReview = 4, Failed = 5, TransactionDenied = 6 }
public enum VerificationStatusReason
{
    AccessBlocked = 2, CustomerRequested = 3, AmlClosed = 4, Lock = 5, BlockPep = 6, TransgardChecked = 7,
    IndividualEntrepreneur = 8, Verified = 9, AmlVerified = 10, TransgardPaused = 11, AmlChecked = 12,
    OperationsReviewed = 13, IsInternational = 14, IsHighRiskCustomer = 15, DocumentsNeedsToBeRequested = 16,
    NonResidentCustomer = 22, TransgardAllow = 24, TransgardAllowPep = 25, TransGuardBlockPep = 26,
    WaitingForCeoApproval = 27, Age65 = 29, DocumentExpireDate = 31
}
public enum CoreStatus { Inactive = 0, Active = 1 }
public enum CorporateTransactionProcessingStatus { New, Pending, Failed, Success, Reversal, Unknown }
public enum CorporateTransferType { P2P = 1, P2B = 2, B2P = 3, B2B = 4 }
public enum CorporateTransferChannel { Swift = 1, Rtgs = 2, Xbs = 3, Sepa = 4 }
public enum CorporateTransferAmountType { Sender = 0, Recipient = 1 }
public enum EmbeddedTransferStatus { Accepted = 0, PendingApproval = 1, SentToAts = 2, Completed = 3, Rejected = 4 }
public enum PaymentIdentifierType { Username, Iban }
public enum PaymentFeeType { Fixed, Percentage, None }
public enum PaymentTransferStatus { Pending, Processing, Completed, Failed, Cancelled, FailedFromBankTransaction, Reversed, ReversalFailed }

// NOTE: The onboarding fields that used to be enums here — document_type, expected_turnover,
// expected_monthly_income, source_of_income, expected_transaction_type, account_opening_reason,
// employment_type, employment_work_type, business_activity_type, risk_profile — are now plain
// string CODES sourced from the gateway's reference-data catalogs. Fetch the active codes from
// GET /v1/embedded/reference-data/{type} (or /bundle) and submit one of those `code` values.
// See HashBaasGatewayClient.GetReferenceData* and the ReferenceData* response models.
