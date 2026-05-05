using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Web.Models.Cases
{
    /// <summary>
    /// Represents an case detail dcoument model
    /// </summary>
    public partial record CaseDetailDocumentModel : BaseNopEntityModel
    {
        #region Properties

        public int CaseDetailId { get; set; }
        public string CaseNumberDetail { get; set; }

        [NopResourceDisplayName("CaseDetail.Documents.Fields.DownloadGuid")]
        public Guid DownloadGuid { get; set; }

        [NopResourceDisplayName("CaseDetail.Documents.Fields.DisplayOrder")]
        public int DisplayOrder { get; set; }

        [NopResourceDisplayName("CaseDetail.Documents.Fields.Filename")]
        public string Filename { get; set; }

        [NopResourceDisplayName("CaseDetail.Documents.Fields.Displayname")]
        public string Displayname { get; set; }

        [NopResourceDisplayName("CaseDetail.Documents.Fields.Description")]
        public string Description { get; set; }

        [NopResourceDisplayName("CaseDetail.Documents.Fields.TemplateId")]
        public int TemplateId { get; set; }

        [NopResourceDisplayName("CaseDetail.Documents.Fields.Accept")]
        public bool Accept { get; set; }

        [NopResourceDisplayName("CaseDetail.Documents.Fields.Extension")]
        public string Extension { get; set; }

        [NopResourceDisplayName("CaseDetail.Documents.Fields.CreatedOn")]
        public DateTime CreatedOnUtc { get; set; }

        [NopResourceDisplayName("CaseDetail.Documents.Fields.ApprovedDate")]
        public DateTime? ApprovedDateUtc { get; set; }

        [NopResourceDisplayName("CaseDetail.Documents.Fields.DocuSignStatus")]
        public string DocuSignStatus { get; set; }
        public int DocuSignStatusId { get; set; }

        [NopResourceDisplayName("CaseDetail.Documents.Fields.DocuSignViewUrl")]
        public string DocuSignViewUrl { get; set; }

        [NopResourceDisplayName("CaseDetail.Documents.Fields.DocumentUploadType")]
        public int DocumentUploadTypeId { get; set; }
        public string DocumentUploadTypeStr { get; set; }

        #endregion
    }

    /// <summary>
    /// Represents an case detail document search model
    /// </summary>
    public partial record CaseDetailDocumentSearchModel : BaseSearchModel
    {
        public CaseDetailDocumentSearchModel()
        {
            CaseDetailDocumentModel = new CaseDetailDocumentModel();
        }

        #region Properties

        public int[] DocumentTypeIds { get; set; }

        public CaseDetailDocumentModel CaseDetailDocumentModel { get; set; }


        #endregion
    }

    /// <summary>
    /// Represents an case detail document list model
    /// </summary>
    public partial record CaseDetailDocumentListModel : BasePagedListModel<CaseDetailDocumentModel>
    {
    }
}
