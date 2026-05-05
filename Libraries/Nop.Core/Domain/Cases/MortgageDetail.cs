namespace Nop.Core.Domain.Cases
{
    /// <summary>
    /// Represents Case Mortgage Detail
    /// </summary>
    public partial class MortgageDetail : BaseEntity
    {
        /// <summary>
        /// Gets or sets the applicant using customer id
        /// </summary>
        public int CustomerId { get; set; }

        /// <summary>
        /// Gets or sets the CaseDetailId
        /// </summary>
        public int CaseDetailId { get; set; }

        /// <summary>
        /// Gets or sets the NameOnMortgage
        /// </summary>
        public string NameOnMortgage { get; set; }

        /// <summary>
        /// Gets or sets the Current Balance
        /// </summary>
        public decimal CurrentBalance { get; set; }

        /// <summary>
        /// Gets or sets the StreetAddress
        /// </summary>
        public string StreetAddress { get; set; }

        /// <summary>
        /// Gets or sets the StateId
        /// </summary>
        public int StateId { get; set; }

        /// <summary>
        /// Gets or sets the City
        /// </summary>
        public string City { get; set; }

        /// <summary>
        /// Gets or sets the County
        /// </summary>
        public string County { get; set; }

        /// <summary>
        /// Gets or sets the ZipPostalCode
        /// </summary>
        public string ZipPostalCode { get; set; }

        /// <summary>
        /// Gets or sets the indemnitor one
        /// </summary>
        public string IndemnitorOne { get; set; }

        /// <summary>
        /// Gets or sets the indemnitor two
        /// </summary>
        public string IndemnitorTwo { get; set; }
    }
}
