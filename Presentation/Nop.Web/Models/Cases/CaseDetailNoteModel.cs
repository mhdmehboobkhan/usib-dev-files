using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Web.Models.Cases
{
    /// <summary>
    /// Represents an case detail note model
    /// </summary>
    public partial record CaseDetailNoteModel : BaseNopEntityModel
    {
        #region Properties

        public int CaseDetailId { get; set; }

        [NopResourceDisplayName("CaseDetail.Notes.Fields.Note")]
        public string Note { get; set; }

        [NopResourceDisplayName("CaseDetail.Notes.Fields.CreatedBy")]
        public string CreatedBy { get; set; }

        [NopResourceDisplayName("CaseDetail.Notes.Fields.CreatedOn")]
        public DateTime CreatedOn { get; set; }

        #endregion
    }

    /// <summary>
    /// Represents an case detail note search model
    /// </summary>
    public partial record CaseDetailNoteSearchModel : BaseSearchModel
    {
        #region Properties

        public int CaseDetailId { get; set; }

        #endregion
    }

    /// <summary>
    /// Represents an case detail note list model
    /// </summary>
    public partial record CaseDetailNoteListModel : BasePagedListModel<CaseDetailNoteModel>
    {
    }
}