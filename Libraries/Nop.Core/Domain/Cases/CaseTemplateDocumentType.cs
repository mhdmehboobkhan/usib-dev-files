namespace Nop.Core.Domain.Cases
{
    /// <summary>
    /// Represents a case template document types
    /// </summary>
    public partial class CaseTemplateDocumentType : BaseEntity
    {
        /// <summary>
        /// Gets or sets the case template identifier
        /// </summary>
        public int CaseTemplateId { get; set; }

        /// <summary>
        /// Gets or sets the document type identifier
        /// </summary>
        public int DocumentTypeId { get; set; }

        /// <summary>
        /// Gets or sets the Document
        /// </summary>
        public DocumentType DocumentType
        {
            get => (DocumentType)DocumentTypeId;
            set => DocumentTypeId = (int)value;
        }
    }
}