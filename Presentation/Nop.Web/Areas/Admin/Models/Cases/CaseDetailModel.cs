using Nop.Web.Framework.Mvc.ModelBinding;
using Nop.Web.Framework.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Nop.Web.Areas.Admin.Models.Cases
{
    /// <summary>
    /// Represents a case detail model
    /// </summary>
    public partial record CaseDetailModel : BaseNopEntityModel
    {
        #region Ctor

        public CaseDetailModel()
        {
            ApplicantInfo = new ApplicantInformationModel();
            DefendantInfo = new DefendantInformationModel();
            CaseDetailNoteSearchModel = new CaseDetailNoteSearchModel();
            CaseDetailContactSearchModel = new CaseDetailContactSearchModel();
            AddCaseDetailNoteModel = new CaseDetailNoteModel();
            AddCaseDetailDocumentModel = new CaseDetailDocumentModel();
            CaseDetailDocumentSearchModel = new CaseDetailDocumentSearchModel();
            MortgageDetail = new CaseDetailMortgageDetailModel();
            CaseDetailFee = new CaseDetailFeeModel();
            PaymentDetail = new CaseDetailPaymentDetailModel();

            SelectedCollateralTypeIds = new List<int>();
            AvailableCollateralTypes = new List<SelectListItem>();
            AvailableCaseStatuses = new List<SelectListItem>();
        }

        #endregion

        #region Properties

        public bool IsEdit { get; set; }

        /// <summary>
        /// Applicant id
        /// </summary>
        public int CustomerId { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Fields.ApplicantName")]
        public string ApplicantName { get; set; }
        public string ApplicantEmail { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Fields.CaseNumber")]
        public string CaseNumber { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Fields.CaseNumberDetail")]
        public string CaseNumberDetail { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Fields.Archived")]
        public bool Archived { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Fields.Active")]
        public bool Active { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Fields.CaseStatus")]
        public int CaseStatusId { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Fields.BailAmount")]
        public decimal BailAmount { get; set; }
        public string BailAmountValue { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Fields.CollateralType")]
        public IList<int> SelectedCollateralTypeIds { get; set; }
        [NopResourceDisplayName("Admin.CaseDetail.Fields.CollateralType")]
        public string CollateralType { get; set; }

        public bool CanCapture { get; set; }
        public bool CanAddAuthorizePayment { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Fields.ClosedOnUtc")]
        public DateTime? ClosedOnUtc { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Fields.CreatedOnUtc")]
        public DateTime CreatedOnUtc { get; set; }

        public DateTime UpdatedOnUtc { get; set; }

        /// <summary>
        /// add case detail notes 
        /// </summary>
        public CaseDetailNoteModel AddCaseDetailNoteModel { get; set; }

        public CaseDetailNoteSearchModel CaseDetailNoteSearchModel { get; set; }

        public CaseDetailContactSearchModel CaseDetailContactSearchModel { get; set; }

        public DefendantInformationModel DefendantInfo { get; set; }

        public ApplicantInformationModel ApplicantInfo { get; set; }

        public CaseDetailDocumentModel AddCaseDetailDocumentModel { get; set; }

        public CaseDetailDocumentSearchModel CaseDetailDocumentSearchModel { get; set; }

        public CaseDetailPaymentDetailModel PaymentDetail { get; set; }

        public CaseDetailMortgageDetailModel MortgageDetail { get; set; }

        public CaseDetailFeeModel CaseDetailFee { get; set; }

        public IList<SelectListItem> AvailableCaseStatuses { get; set; }
        public IList<SelectListItem> AvailableCollateralTypes { get; set; }

        #endregion
    }

    public partial record CaseDetailPaymentDetailModel : BaseNopEntityModel
    {
        [NopResourceDisplayName("Admin.CaseDetail.Fields.PaymentDetail.AuthorizedPaymentWithoutTax")]
        public string AuthorizedPaymentWithoutTax { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Fields.PaymentDetail.AuthorizedTransactionTax")]
        public string AuthorizedTransactionTax { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Fields.PaymentDetail.AuthorizeAmount")]
        public string AuthorizedPayment { get; set; }
    }

    public partial record CaseDetailMortgageDetailModel : BaseNopEntityModel
    {
        [NopResourceDisplayName("Admin.CaseDetail.Fields.MortgageDetail.NameOnMortgage")]
        public string NameOnMortgage { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Fields.MortgageDetail.CurrentBalance")]
        public decimal CurrentBalance { get; set; }
        public string CurrentBalanceValue { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Fields.MortgageDetail.StreetAddress")]
        public string StreetAddress { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Fields.MortgageDetail.State")]
        public int StateId { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Fields.MortgageDetail.State")]
        public string StateName { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Fields.MortgageDetail.City")]
        public string City { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Fields.MortgageDetail.County")]
        public string County { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Fields.MortgageDetail.ZipPostalCode")]
        public string ZipPostalCode { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Fields.MortgageDetail.IndemnitorOne")]
        public string IndemnitorOne { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Fields.MortgageDetail.IndemnitorTwo")]
        public string IndemnitorTwo { get; set; }
    }

    public partial record CaseDetailFeeModel
    {
        [NopResourceDisplayName("Admin.CaseDetail.Fields.Fee.ServiceFee")]
        public string ServiceFee { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Fields.Fee.FillingFee")]
        public string FillingFee { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Fields.Fee.TotalFee")]
        public string TotalFee { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Fields.Fee.TotalFeePaid")]
        public string TotalFeePaid { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Fields.Fee.RemainingServiceFee")]
        public string RemainingServiceFee { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Fields.Fee.FeeStatus")]
        public int FeeStatusId { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Fields.Fee.FeeStatus")]
        public string FeeStatus { get; set; }

        public IList<CaseDetailFeeMainModel> FeeList { get; set; } = new List<CaseDetailFeeMainModel>();
    }
}