using Nop.Core;

namespace Nop.Plugin.Payments.AuthorizeNet.Domain
{
    /// <summary>
    /// Represents customer authorize transaction info
    /// </summary>
    public partial class CustomerAuthorizeTranscation : BaseEntity
    {
        public CustomerAuthorizeTranscation()
        {
            this.TransactionGuid = Guid.NewGuid();
        }

        /// <summary>
        /// Gets or sets the Transaction GUID
        /// </summary>
        public Guid TransactionGuid { get; set; }

        /// <summary>
        /// Gets or sets the merchant account identifier
        /// </summary>
        public int MerchantAccountId { get; set; }

        /// <summary>
        /// Gets or sets the customer identifier
        /// </summary>
        public int CustomerId { get; set; }

        /// <summary>
        /// Gets or sets the Billing Address Id
        /// </summary>
        public int BillingAddressId { get; set; }

        /// <summary>
        /// Gets or sets the customer card detail identifier
        /// </summary>
        public int CustomerCardDetailId { get; set; }

        /// <summary>
        /// Gets or sets the CIM customer profile identifier
        /// </summary>
        public string CIMProfileId { get; set; }

        /// <summary>
        /// Gets or sets the CIM customer payment profile identifier
        /// </summary>
        public string CIMPaymentProfileId { get; set; }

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
        /// Gets or sets the capture transaction identifier
        /// </summary>
        public string CaptureTransactionId { get; set; }

        /// <summary>
        /// Gets or sets the capture transaction result
        /// </summary>
        public string CaptureTransactionResult { get; set; }

        /// <summary>
        /// Gets or sets the Authorized Amount
        /// </summary>
        public decimal AuthorizedAmount { get; set; }

        /// <summary>
        /// Gets or sets the Transaction Status Id
        /// </summary>
        public int TransactionStatusId { get; set; }

        /// <summary>
        /// Gets or sets the Transaction type Id
        /// </summary>
        public int TransactionTypeId { get; set; }

        /// <summary>
        /// Gets or sets the valid days
        /// </summary>
        public int ValidDays { get; set; }

        /// <summary>
        /// Gets or sets the pending valid days
        /// </summary>
        public int PendingValidDays { get; set; }

        /// <summary>
        /// Gets or sets the warning number
        /// </summary>
        public int WarningNumber { get; set; }

        /// <summary>
        /// Gets or sets the Transaction valid days update on datettime
        /// Using this to identify the pendingvaliddays update which date to avoid double update at same day
        /// using this to send warning emails too
        /// </summary>
        public DateTime PendingValidDaysUpdateOn { get; set; }

        /// <summary>
        /// Gets or sets the Active
        /// </summary>
        public bool Active { get; set; }

        ///// <summary>
        ///// Gets or sets the Authorized On Utc
        ///// </summary>
        //public DateTime? AuthorizedOnUtc { get; set; }

        /// <summary>
        /// Gets or sets the Created On Utc
        /// </summary>
        public DateTime CreatedOnUtc { get; set; }

        /// <summary>
        /// Gets or sets the Updated On Utc
        /// </summary>
        public DateTime UpdatedOnUtc { get; set; }

        /// <summary>
        /// Gets or sets the Transaction Status
        /// </summary>
        public AuthorizeTransactionStatus TransactionStatus
        {
            get => (AuthorizeTransactionStatus)TransactionStatusId;
            set => TransactionStatusId = (int)value;
        }
    }
}