using Nop.Web.Framework.Mvc.ModelBinding;
using Nop.Web.Framework.Models;

namespace Nop.Web.Areas.Admin.Models.Cases
{
    /// <summary>
    /// Represents a note template model
    /// </summary>
    public partial record NoteTemplateModel : BaseNopEntityModel
    {
        #region Ctor

        public NoteTemplateModel()
        {

        }

        #endregion

        #region Properties

        [NopResourceDisplayName("Admin.NoteTemplate.Fields.Note")]
        public string Note { get; set; }

        [NopResourceDisplayName("Admin.NoteTemplate.Fields.Name")]
        public string Name { get; set; }

        public DateTime CreatedOnUtc { get; set; }

        public DateTime UpdatedOnUtc { get; set; }
        public string UpdatedBy { get; set; }

        #endregion
    }

    /// <summary>
    /// Represents a note template search model
    /// </summary>
    public partial record NoteTemplateSearchModel : BaseSearchModel
    {
        #region Properties

        [NopResourceDisplayName("Admin.NoteTemplate.Fields.SearchNoteName")]
        public string NoteName { get; set; }

        #endregion
    }

    /// <summary>
    /// Represents a locale resource list model
    /// </summary>
    public partial record NoteTemplateListModel : BasePagedListModel<NoteTemplateModel>
    {
    }
}