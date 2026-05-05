using Nop.Core.Domain.Common;

namespace Nop.Core.Domain.Cases
{
    /// <summary>
    /// Represents Contact person cases
    /// </summary>
    public partial class ContactPersonCase : BaseEntity, ISoftDeletedEntity
    {
        /// <summary>
        /// Gets or sets the contact person Id
        /// </summary>
        public int ContactPersonId { get; set; }

        /// <summary>
        /// Gets or sets the Case Identifier
        /// </summary>
        public int CaseId { get; set; }

        /// <summary>
        /// Gets or sets the Status
        /// </summary>
        public int ContactPersonStatusId { get; set; }

        /// <summary>
        /// Gets or sets the Deleted
        /// </summary>
        public bool Deleted { get; set; }
    }
}