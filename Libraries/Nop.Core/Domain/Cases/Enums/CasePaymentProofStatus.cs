namespace Nop.Core.Domain.Cases
{
    /// <summary>
    /// Represents an case payment proof status enumeration
    /// </summary>
    public enum CasePaymentProofStatus
    {
        /// <summary>
        /// Submitted by applicant, awaiting review
        /// </summary>
        Pending = 1,

        /// <summary>
        /// Admin is actively reviewing the document
        /// </summary>
        UnderReview = 2,

        /// <summary>
        /// Approved and counted toward payment overview
        /// </summary>
        Approved = 3,

        /// <summary>
        /// Rejected by admin (applicant may resubmit)
        /// </summary>
        Rejected = 4,
    }
}