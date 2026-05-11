namespace Nop.Core.Domain.Cases
{
    /// <summary>
    /// Represents an case payment proof type enumeration
    /// </summary>
    public enum CasePaymentProofType
    {
        /// <summary>
        /// Cash Bond
        /// </summary>
        CashBond = 1,

        /// <summary>
        /// Payment Plan
        /// </summary>
        PaymentPlan = 2,

        /// <summary>
        /// Real estate
        /// </summary>
        RealEstate = 3,
        
        /// <summary>
        /// Bail amount split from fee payment
        /// </summary>
        FeeSplit = 4,
    }
}