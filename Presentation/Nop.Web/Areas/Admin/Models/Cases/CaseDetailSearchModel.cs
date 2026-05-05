using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Mvc.ModelBinding;
using Nop.Web.Framework.Models;
using System.ComponentModel.DataAnnotations;

namespace Nop.Web.Areas.Admin.Models.Cases
{
    /// <summary>
    /// Represents a case detail search model
    /// </summary>
    public partial record CaseDetailSearchModel : BaseSearchModel
    {
        #region Ctor

        public CaseDetailSearchModel()
        {
            AvailableActiveOptions = new List<SelectListItem>();
            AvailableArchivedOptions = new List<SelectListItem>();
            AvailableCaseStatuses = new List<SelectListItem>();
        }

        #endregion

        #region Properties

        [NopResourceDisplayName("Admin.CaseDetail.List.CreatedFromUtc")]
        [UIHint("DateNullable")]
        public DateTime? CreatedFromUtc { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.List.CreatedToUtc")]
        [UIHint("DateNullable")]
        public DateTime? CreatedToUtc { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.List.ApplicantName")]
        public string ApplicantName { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.List.ApplicantName")]
        public int ApplicantId { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.List.DefendantName")]
        public string DefendantName { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.List.Archived")]
        public bool Archived { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.List.CaseStatus")]
        public int CaseStatusId { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.List.CaseNumber")]
        public string CaseNumber { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.List.Active")]
        public int ActiveId { get; set; }

        public IList<SelectListItem> AvailableActiveOptions { get; set; }

        public IList<SelectListItem> AvailableCaseStatuses { get; set; }

        public IList<SelectListItem> AvailableArchivedOptions { get; set; }

        #endregion
    }
}