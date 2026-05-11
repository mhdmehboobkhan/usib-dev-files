using Nop.Core.Domain.Common;

namespace Nop.Core.Domain.Cases
{
    /// <summary>
    /// Represents Case Detail Payment Proof
    /// </summary>
    public partial class CaseDetailPaymentProof : BaseEntity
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
        /// Gets or sets the payment amount
        /// </summary>
        public decimal PaymentAmount { get; set; }

        /// <summary>
        /// Gets or sets the Case detail download id
        /// </summary>
        public int CaseDetailDownloadId { get; set; }

        /// <summary>
        /// Fee associated with this payment proof, if applicable (e.g. for payment plan or cashbond).
        /// </summary>
        public int CaseDetailFeeId { get; set; }

        /// <summary>
        /// Gets or sets the Case payment proof type id
        /// </summary>
        public int CasePaymentProofTypeId { get; set; }

        /// <summary>
        /// Gets or sets the Case payment proof status id
        /// </summary>
        public int CasePaymentProofStatusId { get; set; }

        /// <summary>
        /// Gets or sets the CreatedOnUtc
        /// </summary>
        public DateTime CreatedOnUtc { get; set; }

        /// <summary>
        /// Gets or sets the ApprovedDateUtc
        /// </summary>
        public DateTime? ApprovedDateUtc { get; set; }

        /// <summary>
        /// Gets or sets the Case payment proof type
        /// </summary>
        public CasePaymentProofType CasePaymentProofType
        {
            get => (CasePaymentProofType)CasePaymentProofTypeId;
            set => CasePaymentProofTypeId = (int)value;
        }

        /// <summary>
        /// Gets or sets the Case payment proof status
        /// </summary>
        public CasePaymentProofStatus CasePaymentProofStatus
        {
            get => (CasePaymentProofStatus)CasePaymentProofStatusId;
            set => CasePaymentProofStatusId = (int)value;
        }
    }
}
