using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Web.Areas.Admin.Models.Cases
{
    /// <summary>
    /// Represents an case detail note model
    /// </summary>
    public partial record CaseDetailNoteModel : BaseNopEntityModel
    {
        #region Properties

        public int CaseDetailId { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Notes.Fields.DisplayToCustomer")]
        public bool DisplayToCustomer { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Notes.Fields.Note")]
        public string Note { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Notes.Fields.CreatedBy")]
        public string CreatedBy { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Notes.Fields.CreatedOn")]
        public DateTime CreatedOn { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Notes.Fields.AvailableNoteTemplates")]
        public string AvailableNoteTemplates { get; set; }

        #endregion
    }

    /// <summary>
    /// Represents an case detail note search model
    /// </summary>
    public partial record CaseDetailNoteSearchModel : BaseSearchModel
    {
        #region Properties

        public int CaseDetailId { get; set; }

        [NopResourceDisplayName("Admin.CaseDetailNote.List.ShowSystemGenerated")]
        public bool ShowSystemGenerated { get; set; }

        #endregion
    }

    /// <summary>
    /// Represents an case detail note list model
    /// </summary>
    public partial record CaseDetailNoteListModel : BasePagedListModel<CaseDetailNoteModel>
    {
    }
}