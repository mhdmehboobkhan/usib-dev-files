using Nop.Web.Framework.Models;

namespace Nop.Web.Areas.Admin.Models.Cases
{
    /// <summary>
    /// Represents an case detail contact search model
    /// </summary>
    public partial record CaseDetailContactSearchModel : BaseSearchModel
    {
        #region Properties

        public  int ApplicantId { get; set; }

        #endregion
    }
}