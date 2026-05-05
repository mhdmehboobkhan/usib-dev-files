using Nop.Core.Domain.Common;

namespace Nop.Core.Domain.Cases
{
    /// <summary>
    /// Represents Case Detail Note
    /// </summary>
    public partial class CaseDetailNote : BaseEntity, ISoftDeletedEntity
    {
        public CaseDetailNote()
        {
        }

        /// <summary>
        /// Gets or sets the CaseDetailId
        /// </summary>
        public int CaseDetailId { get; set; }

        /// <summary>
        /// Gets or sets the Note
        /// </summary>
        public string Note { get; set; }

        /// <summary>
        /// Gets or sets the System generated
        /// </summary>
        public bool SystemGenerated { get; set; }

        /// <summary>
        /// Gets or sets the DisplayToCustomer
        /// </summary>
        public bool DisplayToCustomer { get; set; }

        /// <summary>
        /// Gets or sets the CreatedOnUtc
        /// </summary>
        public DateTime CreatedOnUtc { get; set; }

        /// <summary>
        /// Gets or sets the CreatedBy
        /// </summary>
        public int CreatedBy { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the entity has been deleted
        /// </summary>
        public bool Deleted { get; set; }
    }
}