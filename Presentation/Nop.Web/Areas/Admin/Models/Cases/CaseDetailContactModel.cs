using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Web.Areas.Admin.Models.Cases
{
    /// <summary>
    /// Represents an case detail contact model
    /// </summary>
    public partial record CaseDetailContactModel : BaseNopEntityModel
    {
        #region Properties

        public int CaseDetailId { get; set; }

        public int CustomerId { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Contacts.Fields.Email")]
        public string Email { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Contacts.Fields.FullName")]
        public string FullName { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Contacts.Fields.Phone")]
        public string Phone { get; set; }

        #endregion
    }
}