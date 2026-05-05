using Nop.Web.Framework.Mvc.ModelBinding;
using System.ComponentModel.DataAnnotations;

namespace Nop.Plugin.Payments.AuthorizeNet.Domain
{
    /// <summary>
    /// Represents customer authorize transaction info with detail
    /// </summary>
    public partial class CustomerAuthorizeTransactionWithDetail
    {
        /// <summary>
        /// Gets or sets model identifier
        /// </summary>
        public virtual int Id { get; set; }

        /// <summary>
        /// Gets or sets the store identifier
        /// </summary>
        public int StoreId { get; set; }

        /// <summary>
        /// Gets or sets the merchant account friendly name
        /// </summary>
        public string MerchantAccount { get; set; }

        /// <summary>
        /// Gets or sets the customer identifier
        /// </summary>
        public int CustomerId { get; set; }

        /// <summary>
        /// Gets or sets the customer full name
        /// </summary>
        public string CustomerFullName { get; set; }
        public string CustomerEmail { get; set; }

        /// <summary>
        /// Gets or sets the Masked Card Number
        /// </summary>
        public string MaskedCardNumber { get; set; }

        /// <summary>
        /// Gets or sets the authorized amount
        /// </summary>
        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.AuthorizeTransaction.Fields.AuthorizedAmount")]
        public string AuthorizedAmount { get; set; }
        
        /// <summary>
        /// Gets or sets the authorized amount without tax
        /// </summary>
        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.AuthorizeTransaction.Fields.AuthorizedAmount")]
        public string AuthorizedAmountWithoutTax { get; set; }
        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.AuthorizeTransaction.Fields.AuthorizedAmount")]
        public decimal AuthorizedAmountWithoutTaxValue { get; set; }

        /// <summary>
        /// Gets or sets the transaction fee tax
        /// </summary>
        public string TransactionFeeTax { get; set; }

        /// <summary>
        /// Gets or sets the transaction type
        /// </summary>
        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.AuthorizeTransaction.Fields.TransactionType")]
        public string TransactionType { get; set; }

        /// <summary>
        /// Gets or sets the transaction status
        /// </summary>
        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.AuthorizeTransaction.Fields.TransactionStatus")]
        public string TransactionStatus { get; set; }
        public int TransactionStatusId { get; set; }
        
        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.AuthorizeTransaction.Fields.AuthorizationTransaction")]
        public string AuthorizationTransactionId { get; set; }
        
        /// <summary>
        /// Gets or sets the case number
        /// </summary>
        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.AuthorizeTransaction.Fields.CaseNumber")]
        public string CaseNumber { get; set; }
        public int CaseDetailId { get; set; }

        /// <summary>
        /// Gets or sets the valid days
        /// </summary>
        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.AuthorizeTransaction.Fields.ValidDays")]
        public int ValidDays { get; set; }

        /// <summary>
        /// Gets or sets the pending valid days
        /// </summary>
        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.AuthorizeTransaction.Fields.PendingValidDays")]
        public int PendingValidDays { get; set; }

        /// <summary>
        /// Gets or sets the Transaction valid days update on datettime
        /// Using this to identify the pendingvaliddays update which date to avoid double update at same day
        /// using this to send warning emails too
        /// </summary>
        [UIHint("DateTime")]
        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.AuthorizeTransaction.Fields.PendingValidDaysUpdateOn")]
        public DateTime PendingValidDaysUpdateOn { get; set; }

        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.AuthorizeTransaction.Fields.Active")]
        public bool Active { get; set; }

        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.AuthorizeTransaction.Fields.ReAuthorizeUrl")]
        public string ReAuthorizeUrl { get; set; }

        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.AuthorizeTransaction.Fields.VoidUrl")]
        public string VoidUrl { get; set; }

        /// <summary>
        /// Gets or sets the Created On Utc
        /// </summary>
        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.AuthorizeTransaction.Fields.CreatedOnUtc")]
        public DateTime CreatedOnUtc { get; set; }

        /// <summary>
        /// Gets or sets the Updated On Utc
        /// </summary>
        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.AuthorizeTransaction.Fields.UpdatedOnUtc")]
        public DateTime UpdatedOnUtc { get; set; }
    }
}