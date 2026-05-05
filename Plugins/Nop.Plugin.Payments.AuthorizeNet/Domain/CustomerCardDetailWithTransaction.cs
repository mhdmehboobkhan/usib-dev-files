namespace Nop.Plugin.Payments.AuthorizeNet.Domain
{
    /// <summary>
    /// Represents customer card detail with his latest transaction detail
    /// </summary>
    public partial class CustomerCardDetailWithTransaction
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
        /// Gets or sets the card holder name
        /// </summary>
        public string CardName { get; set; }

        /// <summary>
        /// Gets or sets the masked credit card number
        /// </summary>
        public string MaskedCreditCardNumber { get; set; }

        /// <summary>
        /// Gets or sets the card expiration month
        /// </summary>
        public string ExpireMonth { get; set; }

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
        /// Gets or sets the Card on hold status
        /// </summary>
        public bool IsOnHold { get; set; }

        /// <summary>
        /// Gets or sets the Card Status Id
        /// </summary>
        public int CardStatusId { get; set; }

        /// <summary>
        /// Gets or sets the customer name
        /// </summary>
        public string CustomerName { get; set; }

        /// <summary>
        /// Gets or sets the customer email
        /// </summary>
        public string CustomerEmail { get; set; }

        /// <summary>
        /// Gets or sets the days left
        /// </summary>
        public int? DaysLeft { get; set; }

        /// <summary>
        /// Gets or sets the case detail id
        /// </summary>
        public int? CaseDetailId { get; set; }

        /// <summary>
        /// Gets or sets the total record
        /// </summary>
        public int TotalRecord { get; set; }
    }
}