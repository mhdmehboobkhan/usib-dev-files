using Nop.Web.Framework.Models;

namespace Nop.Web.Areas.Admin.Models.Cases
{
    /// <summary>
    /// Represents an case contact note list model
    /// </summary>
    public partial record CaseDetailContactListModel : BasePagedListModel<CaseDetailContactModel>
    {
    }
}