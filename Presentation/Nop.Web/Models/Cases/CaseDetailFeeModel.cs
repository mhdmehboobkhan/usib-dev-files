using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Web.Models.Cases
{
    public partial record CaseDetailFeeModel : BaseNopEntityModel
    {
        public CaseDetailFeeModel()
        {
            AvailableCaseFeePayTypes = new List<SelectListItem>();
        }
        public bool ContactPerson { get; set; }

        public int CustomerId { get; set; }
        public int CaseDetailId { get; set; }
        public int CaseStepId { get; set; }

        public bool IsCashBondOrPaymentPlanOnly { get; set; }
        public bool HideCaseDetailFeeSection { get; set; }

        // Dynamic page title based on collateral type
        public string PageTitle { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.BailAmount")]
        public decimal BailAmount { get; set; }
        public string BailAmountVal { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.FeeAmount")]
        public decimal FeeAmount { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.ServiceFee")]
        public string ServiceFee { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.FillingFee")]
        public string FillingFee { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.TotalFee")]
        public string TotalFee { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.TotalFeePaid")]
        public string TotalFeePaid { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.FeeStatus")]
        public int FeeStatusId { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.FeeStatus")]
        public string FeeStatus { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.CaseFeePayType")]
        public int CaseFeePayTypeId { get; set; }
        [NopResourceDisplayName("CaseDetail.Fields.CaseFeePayType")]
        public string CaseFeePayType { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.CaseDetailDownload")]
        public int CaseDetailDownloadId { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.DisplayName")]
        public string DisplayName { get; set; }

        public Type PaymentViewComponentName { get; set; }
        
        public int RequiredPercentage { get; set; }
        
        [NopResourceDisplayName("CaseDetail.Fields.RemainingServiceFee")]
        public string RemainingServiceFee { get; set; }
        
        public bool HasPendingRemainingFee { get; set; }
        
        public IList<CaseDetailFeeMainModel> FeeList { get; set; } = new List<CaseDetailFeeMainModel>();

        public IList<SelectListItem> AvailableCaseFeePayTypes { get; set; }
    }

    public class CaseDetailFeeMainModel
    {
        public int Percentage { get; set; }
        public string Amount { get; set; }
        public string Status { get; set; }
        public string FeeStatusColor { get; set; }
        public string PayType { get; set; }
        public string DisplayName { get; set; }
        public int CaseDetailDownloadId { get; set; }
    }
}
