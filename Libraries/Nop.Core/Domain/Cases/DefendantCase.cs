namespace Nop.Core.Domain.Cases
{
    /// <summary>
    /// Represents Defendant Cases
    /// </summary>
    public partial class DefendantCase : BaseEntity
    {
        /// <summary>
        /// Gets or sets the DefendantId using defendent information customer id
        /// </summary>
        public int DefendantId { get; set; }

        /// <summary>
        /// Gets or sets the CaseDetailId
        /// </summary>
        public int CaseDetailId { get; set; }
    }
}