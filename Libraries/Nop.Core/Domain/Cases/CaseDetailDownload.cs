namespace Nop.Core.Domain.Cases
{
    /// <summary>
    /// Represents a case detail download mapping
    /// </summary>
    public partial class CaseDetailDownload : BaseEntity
    {
        /// <summary>
        /// Gets or sets the customer identifier
        /// </summary>
        public int CustomerId { get; set; }

        /// <summary>
        /// Gets or sets the case detail identifier
        /// </summary>
        public int CaseDetailId { get; set; }

        /// <summary>
        /// Gets or sets the download identifier
        /// </summary>
        public int DownloadId { get; set; }

        /// <summary>
        /// Gets or sets the Display name
        /// </summary>
        public string Displayname { get; set; }

        /// <summary>
        /// Gets or sets the Description
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// Gets or sets the TemplateId
        /// </summary>
        public int TemplateId { get; set; }

        /// <summary>
        /// Gets or sets the Accept
        /// </summary>
        public bool Accept { get; set; }

        /// <summary>
        /// Gets or sets the display order
        /// </summary>
        public int DisplayOrder { get; set; }

        /// <summary>
        /// Gets or sets the document upload type
        /// </summary>
        public int DocumentUploadTypeId { get; set; }

        /// <summary>
        /// Gets or sets the CreatedOnUtc
        /// </summary>
        public DateTime CreatedOnUtc { get; set; }

        /// <summary>
        /// Gets or sets the ApprovedDateUtc
        /// </summary>
        public DateTime? ApprovedDateUtc { get; set; }

        /// <summary>
        /// Gets or sets the document upload type
        /// </summary>
        public DocumentUploadType DocumentUploadType
        {
            get => (DocumentUploadType)DocumentUploadTypeId;
            set => DocumentUploadTypeId = (int)value;
        }
    }
}
