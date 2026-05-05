using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Web.Areas.Admin.Models.Cases
{
    public record CaseDetailFeeMainModel : BaseNopEntityModel
    {
        public CaseDetailFeeMainModel()
        {
            AvailableCaseFeeStatuses = new List<SelectListItem>();
        }
        public int CaseDetailId { get; set; }

        public int Percentage { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Fields.Fee.Amount")]
        public string Amount { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Fields.Fee.FeeStatus")]
        public int StatusId { get; set; }
        [NopResourceDisplayName("Admin.CaseDetail.Fields.Fee.FeeStatus")]
        public string Status { get; set; }
        public string FeeStatusColor { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Fields.Fee.CaseFeePayType")]
        public int CaseFeePayTypeId { get; set; }
        [NopResourceDisplayName("Admin.CaseDetail.Fields.Fee.CaseFeePayType")]
        public string PayType { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Fields.Fee.DisplayName")]
        public string DisplayName { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Fields.Fee.Proof")]
        public int CaseDetailDownloadId { get; set; }

        public IList<SelectListItem> AvailableCaseFeeStatuses { get; set; }
    }
}