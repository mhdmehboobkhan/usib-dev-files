using Nop.Core;
using Nop.Core.Domain.Common;

namespace Nop.Plugin.Payments.AuthorizeNet.Domain
{
    /// <summary>
    /// Represents card sequence 
    /// </summary>
    public partial class CardSequence : BaseEntity, ISoftDeletedEntity
    {
        /// <summary>
        /// Gets or sets the card expire detail identifier
        /// </summary>
        public int CardTransactionExpireDetailId { get; set; }

        /// <summary>
        /// Gets or sets the Sequence Number
        /// </summary>
        public string SequenceNumber { get; set; }

        public bool Deleted { get; set; }
    }
}