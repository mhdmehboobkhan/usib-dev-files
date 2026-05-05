using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;
using System.ComponentModel.DataAnnotations;

namespace Nop.Web.Models.Cases
{
    public partial record CaseDetailModel : BaseNopEntityModel
    {
        public CaseDetailModel()
        {
            DefendantInfo = new DefendantInformationModel();
            BailBondInfo = new CaseDetailBailBondModel();
            MortgageDetail = new CaseDetailMortgageDetailModel();
            CaseDetailFee = new CaseDetailFeeModel();
        }
        public bool ContactPerson { get; set; }

        public int CustomerId { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.ApplicantName")]
        public string ApplicantName { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.CaseNumber")]
        public string CaseNumber { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.CaseNumber")]
        [Display(Prompt = "A-000-000-000")]
        public string CaseNumberDetail { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.CollateralType")]
        public string CollateralTypeStr { get; set; }

        public bool Archived { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.Active")]
        public bool Active { get; set; }

        public int CaseStatus { get; set; }

        public int CaseStep { get; set; }

        public bool CanAddPaymentProof { get; set; }
        public bool CanAddAuthorizePayment { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.AuthorizedAmount")]
        public string AuthorizedPayment { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.AuthorizedPaymentWithoutTax")]
        public string AuthorizedPaymentWithoutTax { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.AuthorizedTransactionTax")]
        public string AuthorizedTransactionTax { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.InvitedContacts")]
        public int InvitedContacts { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.CollateralStatus")]
        public string CollateralStatus { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.DocumentsGenerated")]
        public bool DocumentsGenerated { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.ClosedOnUtc")]
        public DateTime? ClosedOnUtc { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.CreatedOnUtc")]
        public DateTime CreatedOnUtc { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.UpdatedOnUtc")]
        public DateTime UpdatedOnUtc { get; set; }

        public DefendantInformationModel DefendantInfo { get; set; }
        public CaseDetailBailBondModel BailBondInfo { get; set; }
        public CaseDetailMortgageDetailModel MortgageDetail { get; set; }
        public CaseDetailFeeModel CaseDetailFee { get; set; }
    }
}
