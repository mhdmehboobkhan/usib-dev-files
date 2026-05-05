namespace Nop.Core.Domain.Cases
{
    /// <summary>
    /// Represents contact person informations
    /// </summary>
    public partial class ContactPerson : BaseEntity
    {
        /// <summary>
        /// Gets or sets the CustomerId which is contact person by the applicant
        /// </summary>
        public int CustomerId { get; set; }

        /// <summary>
        /// Gets or sets the applicant who enter the contact information
        /// </summary>
        public int ApplicantId { get; set; }
    }
}