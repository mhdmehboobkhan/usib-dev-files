namespace Nop.Core.Domain.Cases
{
    public partial class CaseDetailPaymentOverview
    {
        public int Id { get; set; }
        public decimal BailAmount { get; set; }
        public decimal TotalAuthorizedAmount { get; set; }
        public decimal TotalAuthorizedAmountWithoutTax { get; set; }
        public decimal TotalAuthorizedTax { get; set; }
        public decimal TotalProofAmount { get; set; }
        public decimal TotalPaidAmount { get; set; }

        public decimal PendingAmount => BailAmount - TotalPaidAmount;
    }
}