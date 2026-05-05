using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Web.Models.Cases
{
    public partial record CaseDetailBailBondModel : BaseNopEntityModel
    {
        public CaseDetailBailBondModel()
        {
            SelectedCollateralTypeIds = new List<int>();
            AvailableCollateralTypes = new List<SelectListItem>();
        }

        public bool ContactPerson { get; set; }
        public bool ValidateCollateralTypes { get; set; }

        public int CustomerId { get; set; }
        public int CaseDetailId { get; set; }
        public string CaseNumber { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.CollateralType")]
        public IList<int> SelectedCollateralTypeIds { get; set; }
        [NopResourceDisplayName("CaseDetail.Fields.CollateralType")]
        public string CollateralTypeStr { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.BailAmount")]
        public decimal BailAmount { get; set; }
        public string BailAmountTotal { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.AuthorizeAmount")]
        public decimal AuthorizeAmount { get; set; }
        [NopResourceDisplayName("CaseDetail.Fields.AuthorizeAmountDetail")]
        public string AuthorizeAmountDetail { get; set; }
        [NopResourceDisplayName("CaseDetail.Fields.AuthorizedTransactionTax")]
        public string AuthorizedTransactionTax { get; set; }
        public string PendingAuthorizeAmount { get; set; }

        public Type PaymentViewComponentName { get; set; }

        /// <summary>
        /// It represents the current case step id which is going to save in the database after submit the form
        /// </summary>
        public int CaseStepId { get; set; }
        
        /// <summary>
        /// It represents the existing case step id saved in the database
        /// </summary>
        public int ExistingCaseStepId { get; set; }

        /// <summary>
        /// Only need to use for re Authorize puerpose
        /// </summary>
        public int AuthorizeTransactionId { get; set; }
        public int CardDetailId { get; set; }

        public IList<SelectListItem> AvailableCollateralTypes { get; set; }
    }
}
