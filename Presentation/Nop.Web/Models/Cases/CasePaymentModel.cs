using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Web.Models.Cases
{
    public partial record CasePaymentModel : BaseNopEntityModel
    {
        public CasePaymentModel()
        {
        }

        [NopResourceDisplayName("CasePayment.Fields.CaseDetail")]
        public int CaseDetailId { get; set; }

        [NopResourceDisplayName("CasePayment.Fields.Amount")]
        public decimal Amount { get; set; }
    }
}
