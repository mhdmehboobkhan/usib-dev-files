using Nop.Core;
using Nop.Core.Domain.Common;

namespace Nop.Plugin.Payments.AuthorizeNet.Domain
{
    /// <summary>
    /// Represents customer card detail with his profile id
    /// </summary>
    public partial class CustomerCardDetail : BaseEntity, ISoftDeletedEntity
    {
        /// <summary>
        /// Gets or sets the store identifier
        /// </summary>
        public int StoreId { get; set; }

        /// <summary>
        /// Gets or sets the customer identifier
        /// </summary>
        public int CustomerId { get; set; }

        /// <summary>
        /// Gets or sets the address identifier
        /// </summary>
        public int AddressId { get; set; }

        /// <summary>
        /// Gets or sets the card type
        /// </summary>
        public string CardType { get; set; }

        /// <summary>
        /// Gets or sets the card name
        /// </summary>
        public string CardName { get; set; }

        /// <summary>
        /// Gets or sets the card number
        /// </summary>
        public string CardNumber { get; set; }

        /// <summary>
        /// Gets or sets the masked credit card first six number
        /// </summary>
        public string MaskedCreditCardFirstSixNumber { get; set; }

        /// <summary>
        /// Gets or sets the masked credit card number
        /// </summary>
        public string MaskedCreditCardNumber { get; set; }

        /// <summary>
        /// Gets or sets the card CVV2
        /// </summary>
        public string CardCvv2 { get; set; }

        /// <summary>
        /// Gets or sets the card expiration month
        /// </summary>
        public string CardExpirationMonth { get; set; }

        /// <summary>
        /// Gets or sets the card expiration year
        /// </summary>
        public string CardExpirationYear { get; set; }
        
        /// <summary>
        /// Gets or sets the card expire detail identifier
        /// </summary>
        public int CardTransactionExpireDetailId { get; set; }

        /// <summary>
        /// Gets or sets the CardStatusId
        /// </summary>
        public int CardStatusId { get; set; }

        ///// <summary>
        ///// Gets or sets the SendExpireEmail
        ///// </summary>
        //public bool SendExpireEmail { get; set; }

        /// <summary>
        /// Gets or sets the Created On Utc
        /// </summary>
        public DateTime CreatedOnUtc { get; set; }

        /// <summary>
        /// Gets or sets the Updated On Utc
        /// </summary>
        public DateTime UpdatedOnUtc { get; set; }

        /// <summary>
        /// Gets or sets the created by
        /// </summary>
        public int CreatedBy { get; set; }

        /// <summary>
        /// Gets or sets the is on hold
        /// </summary>
        public bool IsOnHold { get; set; }

        /// <summary>
        /// Gets or sets the Deleted
        /// </summary>
        public bool Deleted { get; set; }

        /// <summary>
        /// Gets or sets the Customer Card Detail Status
        /// </summary>
        public CustomerCardDetailStatus CardStatus
        {
            get => (CustomerCardDetailStatus)CardStatusId;
            set => CardStatusId = (int)value;
        }
    }
}