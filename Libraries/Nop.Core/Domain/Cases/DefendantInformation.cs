namespace Nop.Core.Domain.Cases
{
    /// <summary>
    /// Represents Defendant Information
    /// </summary>
    public partial class DefendantInformation : BaseEntity
    {
        /// <summary>
        /// Gets or sets the CustomerId/DefendantId for which cases will creat
        /// </summary>
        public int CustomerId { get; set; }

        /// <summary>
        /// Gets or sets the DetnetionCenter
        /// </summary>
        public string DetnetionCenter { get; set; }

        /// <summary>
        /// Gets or sets the country of birth
        /// </summary>
        public int BirthCountryId { get; set; }
    }
}