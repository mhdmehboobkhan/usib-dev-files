using System;
using Nop.Core;

namespace Nop.Core.Domain.Cases
{
    /// <summary>
    /// Represents a DocuSign envelope for a case document
    /// </summary>
    public partial class CaseDetailDocuSignEnvelope : BaseEntity
    {
        /// <summary>
        /// Gets or sets the case detail download identifier (unsigned document)
        /// </summary>
        public int CaseDetailDownloadId { get; set; }

        /// <summary>
        /// Gets or sets the DocuSign envelope ID
        /// </summary>
        public string EnvelopeId { get; set; }

        /// <summary>
        /// Gets or sets the envelope status identifier
        /// </summary>
        public int EnvelopeStatusId { get; set; }

        /// <summary>
        /// Gets or sets the date when envelope was sent
        /// </summary>
        public DateTime? SentDateUtc { get; set; }

        /// <summary>
        /// Gets or sets the date when envelope was delivered
        /// </summary>
        public DateTime? DeliveredDateUtc { get; set; }

        /// <summary>
        /// Gets or sets the date when document was signed
        /// </summary>
        public DateTime? SignedDateUtc { get; set; }

        /// <summary>
        /// Gets or sets the date when envelope was completed
        /// </summary>
        public DateTime? CompletedDateUtc { get; set; }

        /// <summary>
        /// Gets or sets the date when envelope was declined
        /// </summary>
        public DateTime? DeclinedDateUtc { get; set; }

        /// <summary>
        /// Gets or sets the decline reason
        /// </summary>
        public string DeclinedReason { get; set; }

        /// <summary>
        /// Gets or sets the date when envelope was voided
        /// </summary>
        public DateTime? VoidedDateUtc { get; set; }

        /// <summary>
        /// Gets or sets the void reason
        /// </summary>
        public string VoidedReason { get; set; }

        /// <summary>
        /// Gets or sets the download identifier for the signed document
        /// </summary>
        public int? SignedDocumentDownloadId { get; set; }

        /// <summary>
        /// Gets or sets the signer email address
        /// </summary>
        public string SignerEmail { get; set; }

        /// <summary>
        /// Gets or sets the signer full name
        /// </summary>
        public string SignerName { get; set; }

        /// <summary>
        /// Gets or sets the date when record was created
        /// </summary>
        public DateTime CreatedOnUtc { get; set; }

        /// <summary>
        /// Gets or sets the date when record was last updated
        /// </summary>
        public DateTime UpdatedOnUtc { get; set; }

        /// <summary>
        /// Gets or sets the envelope status
        /// </summary>
        public DocuSignEnvelopeStatus EnvelopeStatus
        {
            get => (DocuSignEnvelopeStatus)EnvelopeStatusId;
            set => EnvelopeStatusId = (int)value;
        }
    }
}