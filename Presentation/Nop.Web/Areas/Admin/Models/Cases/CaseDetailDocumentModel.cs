using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Web.Areas.Admin.Models.Cases
{
    /// <summary>
    /// Represents an case detail dcoument model
    /// </summary>
    public partial record CaseDetailDocumentModel : BaseNopEntityModel
    {
        public CaseDetailDocumentModel()
        {
            AvailableCaseTemplates = new List<SelectListItem>();
        }

        #region Properties

        public int CaseDetailId { get; set; }
        public int TemplateId { get; set; }
        public bool CreateByTemplate { get; set; }
        public int CustomerId { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Documents.Fields.CaseTemplate")]
        public int CaseTemplateId { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Documents.Fields.DownloadGuid")]
        public Guid DownloadGuid { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Documents.Fields.DisplayOrder")]
        public int DisplayOrder { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Documents.Fields.Filename")]
        public string Filename { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Documents.Fields.Displayname")]
        public string Displayname { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Documents.Fields.Description")]
        public string Description { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Documents.Fields.Accept")]
        public bool Accept { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Documents.Fields.Extension")]
        public string Extension { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Documents.Fields.DocumentUploadType")]
        public int DocumentUploadTypeId { get; set; }
        public string DocumentUploadTypeStr { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Documents.Fields.CreatedOn")]
        public DateTime CreatedOnUtc { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Documents.Fields.ApprovedDate")]
        public DateTime? ApprovedDateUtc { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Documents.Fields.DocuSignStatus")]
        public string DocuSignStatus { get; set; }
        public int DocuSignStatusId { get; set; }

        [NopResourceDisplayName("Admin.CaseDetail.Documents.Fields.DocuSignViewUrl")]
        public string DocuSignViewUrl { get; set; }

        #endregion

        public IList<SelectListItem> AvailableCaseTemplates { get; set; }
    }

    /// <summary>
    /// Represents an case detail document search model
    /// </summary>
    public partial record CaseDetailDocumentSearchModel : BaseSearchModel
    {
        #region Properties

        public int CaseDetailId { get; set; }
        public int[] DocumentUploadTypeIds { get; set; }

        #endregion
    }

    /// <summary>
    /// Represents an case detail document list model
    /// </summary>
    public partial record CaseDetailDocumentListModel : BasePagedListModel<CaseDetailDocumentModel>
    {
    }
}