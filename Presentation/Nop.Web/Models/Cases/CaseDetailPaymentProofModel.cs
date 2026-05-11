using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Web.Models.Cases
{
    public partial record CaseDetailPaymentProofModel : BaseNopEntityModel
    {
        public CaseDetailPaymentProofModel()
        {
            AvailableCasePaymentProofTypes = new List<SelectListItem>();
        }

        public int CustomerId { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.Customer")]
        public string CustomerFullName { get; set; }

        public int CaseDetailId { get; set; }

        public int CaseDetailDownloadId { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.DisplayName")]
        public string DisplayName { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.PaymentAmount")]
        public decimal PaymentAmount { get; set; }
        public string PaymentAmountStr { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.CasePaymentProofType")]
        public int CasePaymentProofTypeId { get; set; }
        public string CasePaymentProofType { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.CasePaymentProofStatus")]
        public int CasePaymentProofStatusId { get; set; }
        public string CasePaymentProofStatus { get; set; }

        public int? CaseDetailFeeId { get; set; }
        public bool IsManagedByFee => CaseDetailFeeId.HasValue && CaseDetailFeeId > 0;

        /// <summary>
        /// It represents the current case step id which is going to save in the database after submit the form
        /// </summary>
        public int CaseStepId { get; set; }

        /// <summary>
        /// It represents the existing case step id saved in the database
        /// </summary>
        public int ExistingCaseStepId { get; set; }

        public IList<SelectListItem> AvailableCasePaymentProofTypes { get; set; }
    }

    /// <summary>
    /// Represents a case payment proof search model
    /// </summary>
    public partial record CaseDetailPaymentProofSearchModel : BaseSearchModel
    {
        public int CaseDetailId { get; set; }
    }

    public partial record CaseDetailPaymentProofListModel : BasePagedListModel<CaseDetailPaymentProofModel>
    {
    }
}
