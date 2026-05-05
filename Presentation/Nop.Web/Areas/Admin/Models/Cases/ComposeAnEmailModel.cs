using Nop.Web.Framework.Mvc.ModelBinding;
using Nop.Web.Framework.Models;

namespace Nop.Web.Areas.Admin.Models.Cases
{
    /// <summary>
    /// Represents a compose an email model
    /// </summary>
    public partial record ComposeAnEmailModel : BaseNopEntityModel
    {
        #region Ctor

        public ComposeAnEmailModel()
        {
        }

        #endregion

        #region Properties

        /// <summary>
        /// Case id
        /// </summary>
        public int CaseId { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.ComposeAnEmail.Fields.To")]
        public string To { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.ComposeAnEmail.Fields.Subject")]
        public string Subject { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.ComposeAnEmail.Fields.Body")]
        public string Body { get; set; }

        #endregion
    }
}