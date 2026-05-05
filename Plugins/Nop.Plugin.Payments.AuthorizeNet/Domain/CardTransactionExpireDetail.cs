using Nop.Core;
using Nop.Core.Domain.Common;

namespace Nop.Plugin.Payments.AuthorizeNet.Domain
{
    /// <summary>
    /// Represents card transaction expire detail 
    /// </summary>
    public partial class CardTransactionExpireDetail : BaseEntity, ISoftDeletedEntity
    {
        //public int CardTypeId { get; set; }

        /// <summary>
        /// Gets or sets the card name
        /// </summary>
        public string CardName { get; set; }

        /// <summary>
        /// Gets or sets the days
        /// </summary>
        public int Days { get; set; }

        /// <summary>
        /// Gets or sets the auto update without expire
        /// </summary>
        public bool AutoUpdateWithoutExpire { get; set; }

        /// <summary>
        /// Gets or sets the default
        /// </summary>
        public bool IsDefault { get; set; }

        /// <summary>
        /// Gets or sets the active
        /// </summary>
        public bool Active { get; set; }

        public bool Deleted { get; set; }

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
    }
}