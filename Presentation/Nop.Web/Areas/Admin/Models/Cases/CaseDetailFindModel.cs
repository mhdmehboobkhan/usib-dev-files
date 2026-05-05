using Nop.Web.Framework.Mvc.ModelBinding;
using Nop.Web.Framework.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Nop.Web.Areas.Admin.Models.Cases
{
    /// <summary>
    /// Represents a case detail find model
    /// </summary>
    public partial record CaseDetailFindModel : BaseNopEntityModel
    {
        #region Ctor

        public CaseDetailFindModel()
        {
        }

        #endregion

        #region Properties

        [NopResourceDisplayName("Admin.CaseDetail.Fields.CaseNumber")]
        public string CaseNumber { get; set; }

        #endregion
    }
}