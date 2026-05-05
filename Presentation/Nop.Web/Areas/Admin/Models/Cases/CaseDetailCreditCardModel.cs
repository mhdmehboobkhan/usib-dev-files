using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Web.Areas.Admin.Models.Cases
{
    public partial record CaseDetailCreditCardModel : BaseNopEntityModel
    {
        public CaseDetailCreditCardModel()
        {
        }

        public bool ContactPerson { get; set; }
        public int CustomerId { get; set; }
        public int AuthorizedCustomerId { get; set; }

        public int CaseDetailId { get; set; }
        public string CaseNumber { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Fields.BailAmount")]
        public decimal BailAmount { get; set; }
        public string BailAmountTotal { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Fields.AuthorizeAmount")]
        public int AuthorizeAmount { get; set; }
        [NopResourceDisplayName("Admin.CaseDetail.Fields.AuthorizeAmountDetail")]
        public string AuthorizeAmountDetail { get; set; }
        [NopResourceDisplayName("Admin.CaseDetail.Fields.AuthorizedTransactionTax")]
        public string AuthorizedTransactionTax { get; set; }

        public string PendingAuthorizeAmount { get; set; }

        public Type PaymentViewComponentName { get; set; }

        /// <summary>
        /// Only need to use for re Authorize puerpose
        /// </summary>
        public int AuthorizeTransactionId { get; set; }

        /// <summary>
        /// Only need to use for re Authorize puerpose
        /// </summary>
        public int MerchantAccountId { get; set; }

        public int CardDetailId { get; set; }
    }
}

