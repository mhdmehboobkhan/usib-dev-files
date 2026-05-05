using Nop.Core.Domain.Payments;

namespace Nop.Core.Domain.Cases
{
    /// <summary>
    /// Represents case detail credit card payment
    /// </summary>
    public partial class CaseDetailCreditCardPayment : BaseEntity
    {
        public CaseDetailCreditCardPayment()
        {
            this.CreditCardPaymentGuid = Guid.NewGuid();
        }

        /// <summary>
        /// Gets or sets the customer GUID
        /// </summary>
        public Guid CreditCardPaymentGuid { get; set; }

        /// <summary>
        /// Gets or sets the Case Detail Id
        /// </summary>
        public int CaseDetailId { get; set; }

        /// <summary>
        /// Gets or sets the CustomerId/ApplicantId for his cases or it can be contact person id
        /// </summary>
        public int CustomerId { get; set; }

        /// <summary>
        /// Gets or sets the Authorized Amount
        /// </summary>
        public decimal AuthorizedAmount { get; set; }

        /// <summary>
        /// Gets or sets the Authorized Amount without tax
        /// </summary>
        public decimal AuthorizedAmountWithoutTax { get; set; }

        /// <summary>
        /// Gets or sets the Transaction fee tax
        /// </summary>
        public decimal TransactionFeeTax { get; set; }

        /// <summary>
        /// Gets or sets the payment status
        /// </summary>
        public int PaymentStatusId { get; set; }

        /// <summary>
        /// Gets or sets the payment method system name
        /// </summary>
        public string PaymentMethodSystemName { get; set; }

        /// <summary>
        /// Gets or sets the authorization transaction identifier
        /// </summary>
        public string AuthorizationTransactionId { get; set; }

        /// <summary>
        /// Gets or sets the authorization transaction code
        /// </summary>
        public string AuthorizationTransactionCode { get; set; }

        /// <summary>
        /// Gets or sets the authorization transaction result
        /// </summary>
        public string AuthorizationTransactionResult { get; set; }

        /// <summary>
        /// Gets or sets the authorize date and time
        /// </summary>
        public DateTime? AuthorizationDateUtc { get; set; }

        /// <summary>
        /// Gets or sets the capture transaction identifier
        /// </summary>
        public string CaptureTransactionId { get; set; }

        /// <summary>
        /// Gets or sets the capture transaction result
        /// </summary>
        public string CaptureTransactionResult { get; set; }
        
        /// <summary>
        /// Gets or sets the capture date and time
        /// </summary>
        public DateTime? CaptureDateUtc { get; set; }

        /// <summary>
        /// Gets or sets the CreatedOnUtc
        /// </summary>
        public DateTime CreatedOnUtc { get; set; }

        /// <summary>
        /// Gets or sets the UpdatedOnUtc
        /// </summary>
        public DateTime UpdatedOnUtc { get; set; }

        /// <summary>
        /// Gets or sets the payment status
        /// </summary>
        public PaymentStatus PaymentStatus
        {
            get => (PaymentStatus)PaymentStatusId;
            set => PaymentStatusId = (int)value;
        }
    }
}
