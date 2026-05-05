namespace Nop.Core.Domain.Cases
{
    /// <summary>
    /// Represents case detail
    /// </summary>
    public partial class CaseDetail : BaseEntity
    {
        public CaseDetail()
        {
            this.CaseGuid = Guid.NewGuid();
        }

        /// <summary>
        /// Gets or sets the customer GUID
        /// </summary>
        public Guid CaseGuid { get; set; }

        /// <summary>
        /// Gets or sets the CustomerId/ApplicantId for his cases
        /// </summary>
        public int CustomerId { get; set; }

        /// <summary>
        /// Gets or sets the case number
        /// </summary>
        public string CaseNumber { get; set; }

        /// <summary>
        /// Gets or sets the case number with "A"
        /// </summary>
        public string CaseNumberDetail { get; set; }

        /// <summary>
        /// Gets or sets the Archived
        /// </summary>
        public bool Archived { get; set; }

        /// <summary>
        /// Gets or sets the case Active or Deactive
        /// </summary>
        public bool Active { get; set; }

        /// <summary>
        /// Gets or sets the case status
        /// </summary>
        public int CaseStatusId { get; set; }

        /// <summary>
        /// Gets or sets the Case Step Id
        /// </summary>
        public int CaseStepId { get; set; }

        /// <summary>
        /// Gets or sets the bail amount
        /// </summary>
        public decimal BailAmount { get; set; }

        /// <summary>
        /// Gets or sets the authorization transaction identifier
        /// </summary>
        public string AuthorizationTransactionId { get; set; }

        /// <summary>
        /// Gets or sets the authorization transaction code
        /// </summary>
        public string AuthorizationTransactionCode { get; set; }

        /// <summary>
        /// Gets or sets the authorization transaction result
        /// </summary>
        public string AuthorizationTransactionResult { get; set; }

        /// <summary>
        /// Gets or sets the capture transaction identifier
        /// </summary>
        public string CaptureTransactionId { get; set; }

        /// <summary>
        /// Gets or sets the capture transaction result
        /// </summary>
        public string CaptureTransactionResult { get; set; }

        /// <summary>
        /// Gets or sets the Deleted
        /// </summary>
        public bool Deleted { get; set; }

        /// <summary>
        /// Gets or sets the paid date and time
        /// </summary>
        public DateTime? PaidDateUtc { get; set; }

        /// <summary>
        /// Gets or sets the case ClosedOnUtc
        /// </summary>
        public DateTime? ClosedOnUtc { get; set; }

        /// <summary>
        /// Gets or sets the CreatedOnUtc
        /// </summary>
        public DateTime CreatedOnUtc { get; set; }

        /// <summary>
        /// Gets or sets the UpdatedOnUtc
        /// </summary>
        public DateTime UpdatedOnUtc { get; set; }

        /// <summary>
        /// Gets or sets the case status
        /// </summary>
        public CaseStatus CaseStatus
        {
            get => (CaseStatus)CaseStatusId;
            set => CaseStatusId = (int)value;
        }
    }
}