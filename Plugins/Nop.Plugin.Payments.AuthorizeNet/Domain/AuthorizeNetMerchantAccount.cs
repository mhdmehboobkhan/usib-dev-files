using Nop.Core;

namespace Nop.Plugin.Payments.AuthorizeNet.Domain
{
    /// <summary>
    /// Represents authorize net merchant account
    /// </summary>
    public partial class AuthorizeNetMerchantAccount : BaseEntity
    {
        /// <summary>
        /// Gets or sets the store identifier
        /// </summary>
        public int StoreId { get; set; }

        /// <summary>
        /// Gets or sets the UseSandbox
        /// </summary>
        public bool UseSandbox { get; set; }

        /// <summary>
        /// Gets or sets the TransactModeId
        /// </summary>
        public int TransactModeId { get; set; }

        /// <summary>
        /// Gets or sets the TransactionKey
        /// </summary>
        public string TransactionKey { get; set; }

        /// <summary>
        /// Gets or sets the LoginId
        /// </summary>
        public string LoginId { get; set; }

        /// <summary>
        /// Gets or sets the friendly name
        /// </summary>
        public string FriendlyName { get; set; }

        /// <summary>
        /// Gets or sets the UseShippingAddressAsBilling
        /// </summary>
        public bool UseShippingAddressAsBilling { get; set; }

        /// <summary>
        /// Gets or sets the AdditionalFeePercentage
        /// </summary>
        public bool AdditionalFeePercentage { get; set; }

        /// <summary>
        /// Gets or sets the AdditionalFee
        /// </summary>
        public decimal AdditionalFee { get; set; }

        /// <summary>
        /// Gets or sets the DisplayOrder
        /// </summary>
        public int DisplayOrder { get; set; }

        /// <summary>
        /// Gets or sets the AdditionalFee
        /// </summary>
        public bool Active { get; set; }

        public bool Deleted { get; set; }

        /// <summary>
        /// Gets or sets the CreatedOnUtc
        /// </summary>
        public DateTime CreatedOnUtc { get; set; }
    }
}