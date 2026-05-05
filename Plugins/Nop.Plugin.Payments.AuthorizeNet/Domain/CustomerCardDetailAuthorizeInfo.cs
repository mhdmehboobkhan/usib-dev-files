using Nop.Core;

namespace Nop.Plugin.Payments.AuthorizeNet.Domain
{
    /// <summary>
    /// Represents customer card detail authorize info
    /// </summary>
    public partial class CustomerCardDetailAuthorizeInfo : BaseEntity
    {
        /// <summary>
        /// Gets or sets the customer identifier
        /// </summary>
        public int CustomerId { get; set; }

        /// <summary>
        /// Gets or sets the merchant account identifier
        /// </summary>
        public int MerchantAccountId { get; set; }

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
        /// Gets or sets the CIM customer shipping profile identifier
        /// </summary>
        public string CIMShippingProfileId { get; set; }
    }
}