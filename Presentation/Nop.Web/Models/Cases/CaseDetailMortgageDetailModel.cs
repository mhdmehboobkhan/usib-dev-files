using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Web.Models.Cases
{
    public partial record CaseDetailMortgageDetailModel : BaseNopEntityModel
    {
        public CaseDetailMortgageDetailModel()
        {
            AvailableStates = new List<SelectListItem>();
        }

        public int CustomerId { get; set; }
        public int CaseDetailId { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.MortgageDetail.NameOnMortgage")]
        public string NameOnMortgage { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.MortgageDetail.CurrentBalance")]
        public decimal CurrentBalance { get; set; }
        public string CurrentBalanceValue { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.MortgageDetail.StreetAddress")]
        public string StreetAddress { get; set; } 

        [NopResourceDisplayName("CaseDetail.Fields.MortgageDetail.State")]
        public int StateId { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.MortgageDetail.State")]
        public string MortgageStateName { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.MortgageDetail.City")]
        public string City { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.MortgageDetail.County")]
        public string County { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.MortgageDetail.ZipPostalCode")]
        public string ZipPostalCode { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.MortgageDetail.IndemnitorOne")]
        public string IndemnitorOne { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.MortgageDetail.IndemnitorTwo")]
        public string IndemnitorTwo { get; set; }

        /// <summary>
        /// It represents the current case step id which is going to save in the database after submit the form
        /// </summary>
        public int CaseStepId { get; set; }

        /// <summary>
        /// It represents the existing case step id saved in the database
        /// </summary>
        public int ExistingCaseStepId { get; set; }

        public IList<SelectListItem> AvailableStates { get; set; }
    }
}
