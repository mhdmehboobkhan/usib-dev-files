namespace Nop.Core.Domain.Cases
{
    /// <summary>
    /// Represents case detail fee
    /// </summary>
    public partial class CaseDetailFee : BaseEntity
    {
        public CaseDetailFee()
        {
            this.CaseDetailFeeGuid = Guid.NewGuid();
        }

        /// <summary>
        /// Gets or sets the customer GUID
        /// </summary>
        public Guid CaseDetailFeeGuid { get; set; }

        /// <summary>
        /// Gets or sets the Case Detail Id
        /// </summary>
        public int CaseDetailId { get; set; }

        /// <summary>
        /// Gets or sets the BailAmount
        /// </summary>
        public decimal BailAmount { get; set; }

        /// <summary>
        /// Gets or sets the PercentAgeOfFee
        /// </summary>
        public int PercentAgeOfFee { get; set; }

        /// <summary>
        /// Gets or sets the CaseFillingFee
        /// </summary>
        public int CaseFillingFee { get; set; }

        /// <summary>
        /// Gets or sets the TransactionFee
        /// </summary>
        public decimal TransactionFee { get; set; }

        /// <summary>
        /// Gets or sets the case Fee Pay Type Id
        /// </summary>
        public int CaseFeePayTypeId { get; set; }

        /// <summary>
        /// Gets or sets the case fee status
        /// </summary>
        public int CaseFeeStatusId { get; set; }

        /// <summary>
        /// Gets or sets the CaseDetailDownload
        /// </summary>
        public int CaseDetailDownloadId { get; set; }

        /// <summary>
        /// Gets or sets the paid date and time
        /// </summary>
        public DateTime? PaidDateUtc { get; set; }

        /// <summary>
        /// Gets or sets the CreatedOnUtc
        /// </summary>
        public DateTime CreatedOnUtc { get; set; }

        /// <summary>
        /// Gets or sets the UpdatedOnUtc
        /// </summary>
        public DateTime UpdatedOnUtc { get; set; }

        /// <summary>
        /// Gets or sets the case fee pay type
        /// </summary>
        public CaseFeePayType CaseFeePayType
        {
            get => (CaseFeePayType)CaseFeePayTypeId;
            set => CaseFeePayTypeId = (int)value;
        }

        /// <summary>
        /// Gets or sets the case fee status
        /// </summary>
        public CaseFeeStatus CaseFeeStatus
        {
            get => (CaseFeeStatus)CaseFeeStatusId;
            set => CaseFeeStatusId = (int)value;
        }
    }
}