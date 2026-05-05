using Nop.Core.Domain.Cases;
using Nop.Core.Domain.Customers;

namespace Nop.Services.Cases
{
    /// <summary>
    /// DocuSign service interface
    /// </summary>
    public partial interface IDocuSignService
    {
        /// <summary>
        /// Send a document to DocuSign for signing
        /// </summary>
        /// <param name="caseDetailDownloadId">Case detail download identifier</param>
        /// <param name="customer">Customer who will sign the document</param>
        /// <param name="returnUrl">URL to redirect after signing (optional)</param>
        /// <returns>DocuSign envelope record</returns>
        Task<CaseDetailDocuSignEnvelope> SendDocumentForSigningAsync(CaseDetailDownload caseDetailDownload,
            Customer customer, 
            string returnUrl = null);

        /// <summary>
        /// Get DocuSign envelope by ID
        /// </summary>
        /// <param name="envelopeId">Envelope identifier</param>
        /// <returns>DocuSign envelope</returns>
        Task<CaseDetailDocuSignEnvelope> GetEnvelopeByIdAsync(int envelopeId);

        /// <summary>
        /// Get DocuSign envelope by DocuSign envelope ID
        /// </summary>
        /// <param name="docuSignEnvelopeId">DocuSign envelope ID</param>
        /// <returns>DocuSign envelope</returns>
        Task<CaseDetailDocuSignEnvelope> GetEnvelopeByDocuSignIdAsync(string docuSignEnvelopeId);

        /// <summary>
        /// Get DocuSign envelope by case detail download ID
        /// </summary>
        /// <param name="caseDetailDownloadId">Case detail download identifier</param>
        /// <returns>DocuSign envelope</returns>
        Task<CaseDetailDocuSignEnvelope> GetEnvelopeByCaseDetailDownloadIdAsync(int caseDetailDownloadId);

        /// <summary>
        /// Insert DocuSign envelope
        /// </summary>
        /// <param name="envelope">DocuSign envelope</param>
        Task InsertEnvelopeAsync(CaseDetailDocuSignEnvelope envelope);

        /// <summary>
        /// Update DocuSign envelope
        /// </summary>
        /// <param name="envelope">DocuSign envelope</param>
        Task UpdateEnvelopeAsync(CaseDetailDocuSignEnvelope envelope);

        /// <summary>
        /// Delete DocuSign envelope
        /// </summary>
        /// <param name="envelope">DocuSign envelope</param>
        Task DeleteEnvelopeAsync(CaseDetailDocuSignEnvelope envelope);

        /// <summary>
        /// Check and update envelope status from DocuSign
        /// </summary>
        /// <param name="envelopeId">Envelope identifier</param>
        /// <returns>Updated envelope</returns>
        Task<CaseDetailDocuSignEnvelope> UpdateEnvelopeStatusAsync(int envelopeId);

        /// <summary>
        /// Download signed document from DocuSign
        /// </summary>
        /// <param name="envelope">DocuSign envelope</param>
        /// <returns>Download ID of the signed document</returns>
        Task<int> DownloadSignedDocumentAsync(CaseDetailDocuSignEnvelope envelope);

        /// <summary>
        /// Process DocuSign webhook event
        /// </summary>
        /// <param name="webhookData">Webhook XML data from DocuSign</param>
        Task ProcessWebhookEventAsync(string webhookData);

        /// <summary>
        /// Resend envelope for signing
        /// </summary>
        /// <param name="envelopeId">Envelope identifier</param>
        Task ResendEnvelopeAsync(int envelopeId);

        /// <summary>
        /// Void an envelope
        /// </summary>
        /// <param name="envelopeId">Envelope identifier</param>
        /// <param name="voidReason">Reason for voiding</param>
        Task<bool> VoidEnvelopeAsync(int envelopeId, string voidReason);

        /// <summary>
        /// Get sender view URL for admin to view envelope on DocuSign
        /// </summary>
        Task<string> GetSenderViewUrlAsync(int envelopeId, string returnUrl = "");

        /// <summary>
        /// Get recipient view URL for viewing signed document on DocuSign
        /// </summary>
        Task<string> GetRecipientViewUrlAsync(int envelopeId, string returnUrl = "");
    }
}