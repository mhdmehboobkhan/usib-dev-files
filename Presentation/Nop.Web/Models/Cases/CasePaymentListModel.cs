using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.UI.Paging;

namespace Nop.Web.Models.Cases
{
    public partial record CasePaymentListModel : BaseNopModel
    {
        public CasePaymentListModel()
        {
            CasePayments = new List<CasePaymentModel>();
            PagingFilteringContext = new CasePaymentPagingModel();
            PageSizeOptions = new List<SelectListItem>();
        }

        public IList<CasePaymentModel> CasePayments { get; set; }
        public CasePaymentPagingModel PagingFilteringContext { get; set; }
        public IList<SelectListItem> PageSizeOptions { get; set; }
    }

    public partial record CasePaymentPagingModel : BasePageableModel
    {
    }
}