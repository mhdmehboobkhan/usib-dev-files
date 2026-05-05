using Nop.Web.Framework.Models;

namespace Nop.Web.Areas.Admin.Models.Cases
{
    /// <summary>
    /// Represents a case detail list model
    /// </summary>
    public partial record CaseDetailListModel : BasePagedListModel<CaseDetailModel>
    {
    }
}