using Nop.Web.Framework.Models;

namespace Nop.Web.Models.Cases
{
    /// <summary>
    /// Represents a case detail search model
    /// </summary>
    public partial record CaseDetailSearchModel : BaseSearchModel
    {
    }

    public partial record CaseDetailListModel : BasePagedListModel<CaseDetailModel>
    {
    }
}