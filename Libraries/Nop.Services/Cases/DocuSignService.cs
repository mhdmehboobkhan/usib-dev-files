using DocuSign.eSign.Api;
using DocuSign.eSign.Client;
using DocuSign.eSign.Model;
using Newtonsoft.Json.Linq;
using Nop.Core;
using Nop.Core.Domain.Cases;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Media;
using Nop.Core.Infrastructure;
using Nop.Data;
using Nop.Services.Configuration;
using Nop.Services.Customers;
using Nop.Services.Logging;
using Nop.Services.Media;
using System.Text;

namespace Nop.Services.Cases
{
    /// <summary>
    /// DocuSign service implementation
    /// </summary>
    public partial class DocuSignService : IDocuSignService
    {
        #region Fields

        private readonly ILogger _logger;
        private readonly IWorkContext _workContext;
        private readonly IDownloadService _downloadService;
        private readonly ICaseService _caseService;
        private readonly IRepository<CaseDetailDocuSignEnvelope> _docuSignEnvelopeRepository;
        private readonly DocuSignSettings _docuSignSettings;
        private readonly INopFileProvider _fileProvider;
        private readonly IWebHelper _webHelper;
        private readonly ICustomerService _customerService;

        #endregion

        #region Ctor

        public DocuSignService(ILogger logger,
            IWorkContext workContext,
            IDownloadService downloadService,
            ICaseService caseService,
            IRepository<CaseDetailDocuSignEnvelope> docuSignEnvelopeRepository,
            DocuSignSettings docuSignSettings,
            INopFileProvider fileProvider,
            IWebHelper webHelper,
            ICustomerService customerService)
        {
            _workContext = workContext;
            _downloadService = downloadService;
            _logger = logger;
            _caseService = caseService;
            _docuSignEnvelopeRepository = docuSignEnvelopeRepository;
            _docuSignSettings = docuSignSettings;
            _fileProvider = fileProvider;
            _webHelper = webHelper;
            _customerService = customerService;
        }

        #endregion

        #region Utilities

        /// <summary>
        /// Get DocuSign API client
        /// </summary>
        private async Task<(ApiClient client, string accountId)> GetDocuSignClientAsync()
        {
            // Get settings from configuration
            var integrationKey = _docuSignSettings.IntegrationKey;
            var userId = _docuSignSettings.UserId;
            var rsaPrivateKey = _docuSignSettings.RSAPrivateKey;
            var accountId = _docuSignSettings.AccountId;
            var basePath = _docuSignSettings.BasePath;

            // Create API client
            var docuSignClient = new ApiClient(basePath);
            var oAuthBasePath = _docuSignSettings.UseSandbox ? "account-d.docusign.com" : "account.docusign.com";

            // JWT authentication
            var scopes = new List<string> { "signature", "impersonation" };

            // Convert RSA private key string to stream
            using (var privateKeyStream = new MemoryStream(Encoding.UTF8.GetBytes(rsaPrivateKey)))
            {
                var authToken = docuSignClient.RequestJWTUserToken(
                    integrationKey,
                    userId,
                    oAuthBasePath,
                    privateKeyStream,
                    1,
                    scopes);

                // Remove if exists first
                if (docuSignClient.Configuration.DefaultHeader.ContainsKey("Authorization"))
                {
                    docuSignClient.Configuration.DefaultHeader.Remove("Authorization");
                }

                // Then add
                docuSignClient.Configuration.DefaultHeader.Add("Authorization", "Bearer " + authToken.access_token);
            }

            return (docuSignClient, accountId);
        }

        /// <summary>
        /// Create envelope definition for a document
        /// </summary>
        private EnvelopeDefinition CreateEnvelopeDefinition(
            byte[] documentBytes,
            string documentName,
            string signerEmail,
            string signerName,
            string returnUrl = null)
        {
            // Create document
            var document = new Document
            {
                DocumentBase64 = Convert.ToBase64String(documentBytes),
                Name = documentName,
                FileExtension = "pdf",
                DocumentId = "1",
                TransformPdfFields = "false"
            };

            // Create signer
            var signer = new Signer
            {
                Email = signerEmail,
                Name = signerName,
                RecipientId = "1",
                RoutingOrder = "1",
                ClientUserId = signerEmail
            };

            // Create sign here tab at bottom of page
            var signHere = new SignHere
            {
                DocumentId = "1",
                RecipientId = "1",
                TabLabel = "SignHereTab",
                AnchorString = "Signature:",
                AnchorXOffset = "100",
                AnchorYOffset = "-5",
                AnchorUnits = "pixels",
                AnchorMatchWholeWord = "true",
                AnchorIgnoreIfNotPresent = "true",  // no error if text not found
                AnchorTabProcessorVersion = "v2"     // more accurate text matching
            };

            // Add tabs to signer
            signer.Tabs = new Tabs
            {
                SignHereTabs = new List<SignHere> { signHere }
            };

            // Create envelope
            var envelope = new EnvelopeDefinition
            {
                EmailSubject = $"Please sign: {documentName}",
                Documents = new List<Document> { document },
                Recipients = new Recipients
                {
                    Signers = new List<Signer> { signer }
                },
                Status = "sent"
            };

            // Add return URL if provided
            if (!string.IsNullOrEmpty(returnUrl))
            {
                envelope.EventNotification = new EventNotification
                {
                    Url = returnUrl,
                    LoggingEnabled = "true",
                    RequireAcknowledgment = "true",
                    UseSoapInterface = "false",
                    IncludeDocuments = "true",
                    IncludeEnvelopeVoidReason = "true",
                    IncludeTimeZone = "true",
                    IncludeSenderAccountAsCustomField = "true",
                    IncludeDocumentFields = "true",
                    IncludeCertificateOfCompletion = "true",
                    EnvelopeEvents = new List<EnvelopeEvent>
                    {
                        new EnvelopeEvent { EnvelopeEventStatusCode = "sent" },
                        new EnvelopeEvent { EnvelopeEventStatusCode = "delivered" },
                        new EnvelopeEvent { EnvelopeEventStatusCode = "completed" },
                        new EnvelopeEvent { EnvelopeEventStatusCode = "declined" },
                        new EnvelopeEvent { EnvelopeEventStatusCode = "voided" }
                    },
                    RecipientEvents = new List<RecipientEvent>
                    {
                        new RecipientEvent { RecipientEventStatusCode = "Sent" },
                        new RecipientEvent { RecipientEventStatusCode = "Delivered" },
                        new RecipientEvent { RecipientEventStatusCode = "Completed" },
                        new RecipientEvent { RecipientEventStatusCode = "Declined" },
                        new RecipientEvent { RecipientEventStatusCode = "AuthenticationFailed" },
                        new RecipientEvent { RecipientEventStatusCode = "AutoResponded" }
                    }
                };
            }

            return envelope;
        }

        /// <summary>
        /// Map DocuSign status string to enum
        /// </summary>
        private DocuSignEnvelopeStatus MapDocuSignStatus(string status)
        {
            if (string.IsNullOrEmpty(status))
                return DocuSignEnvelopeStatus.Failed;

            return status.ToLowerInvariant() switch
            {
                "sent" => DocuSignEnvelopeStatus.Sent,
                "delivered" => DocuSignEnvelopeStatus.Delivered,
                "signed" => DocuSignEnvelopeStatus.Signed,
                "completed" => DocuSignEnvelopeStatus.Completed,
                "declined" => DocuSignEnvelopeStatus.Declined,
                "voided" => DocuSignEnvelopeStatus.Voided,
                _ => DocuSignEnvelopeStatus.Failed
            };
        }

        #endregion

        #region Methods

        /// <summary>
        /// Send a document to DocuSign for signing
        /// </summary>
        public virtual async Task<CaseDetailDocuSignEnvelope> SendDocumentForSigningAsync(CaseDetailDownload caseDetailDownload,
            Customer customer, string returnUrl = null)
        {
            try
            {
                // Get the document
                var download = await _downloadService.GetDownloadByIdAsync(caseDetailDownload.DownloadId);
                if (download == null || download.UseDownloadUrl)
                    throw new NopException("Document not found");

                var fileName = download.DownloadGuid + download.Extension;

                // Get document bytes
                byte[] documentBytes = null;
                if (download.DownloadBinary != null && download.DownloadBinary.Length > 1)
                {
                    documentBytes = download.DownloadBinary;
                }
                else
                {
                    var filePath = _fileProvider.MapPath(string.Format(NopCasesDefaults.DefaultDocumentFilesPath, customer.CustomerGuid));
                    filePath = _fileProvider.Combine(filePath, fileName);
                    documentBytes = await _fileProvider.ReadAllBytesAsync(filePath);
                }

                if (documentBytes == null || documentBytes.Length == 0)
                    throw new NopException("Document content is empty");

                // Get DocuSign client
                var (docuSignClient, accountId) = await GetDocuSignClientAsync();

                var documentName = !string.IsNullOrEmpty(caseDetailDownload.Displayname) ? $"{caseDetailDownload.Displayname}" : CommonHelper.ConvertToString(download.DownloadGuid);
                // Create envelope
                var envelopeDefinition = CreateEnvelopeDefinition(
                    documentBytes,
                    documentName,
                    customer.Email,
                    $"{customer.FirstName} {customer.LastName}".Trim(),
                    returnUrl);

                // Send envelope
                var envelopesApi = new EnvelopesApi(docuSignClient);
                var envelopeSummary = envelopesApi.CreateEnvelope(accountId, envelopeDefinition);

                // Create tracking record
                var envelope = new CaseDetailDocuSignEnvelope
                {
                    CaseDetailDownloadId = caseDetailDownload.Id,
                    EnvelopeId = envelopeSummary.EnvelopeId,
                    EnvelopeStatus = DocuSignEnvelopeStatus.Sent,
                    SentDateUtc = DateTime.UtcNow,
                    SignerEmail = customer.Email,
                    SignerName = $"{customer.FirstName} {customer.LastName}".Trim(),
                    CreatedOnUtc = DateTime.UtcNow,
                    UpdatedOnUtc = DateTime.UtcNow
                };
                await InsertEnvelopeAsync(envelope);

                await _logger.InformationAsync($"DocuSign envelope sent successfully. CaseDetail: {caseDetailDownload.CaseDetailId}, DownloadId: {caseDetailDownload.DownloadId}, EnvelopeId: {envelopeSummary.EnvelopeId}");

                return envelope;
            }
            catch (Exception ex)
            {
                await _logger.ErrorAsync($"Error sending document to DocuSign for CaseDetail: {caseDetailDownload.CaseDetailId}, DownloadId: {caseDetailDownload.DownloadId}: {ex.Message}", ex);
                return null;
            }
        }

        /// <summary>
        /// Get DocuSign envelope by ID
        /// </summary>
        public virtual async Task<CaseDetailDocuSignEnvelope> GetEnvelopeByIdAsync(int envelopeId)
        {
            return await _docuSignEnvelopeRepository.GetByIdAsync(envelopeId, cache => default);
        }

        /// <summary>
        /// Get DocuSign envelope by DocuSign envelope ID
        /// </summary>
        public virtual async Task<CaseDetailDocuSignEnvelope> GetEnvelopeByDocuSignIdAsync(string docuSignEnvelopeId)
        {
            if (string.IsNullOrEmpty(docuSignEnvelopeId))
                return null;

            var query = _docuSignEnvelopeRepository.Table
                .Where(e => e.EnvelopeId == docuSignEnvelopeId);

            return await query.FirstOrDefaultAsync();
        }

        /// <summary>
        /// Get DocuSign envelope by case detail download ID
        /// </summary>
        public virtual async Task<CaseDetailDocuSignEnvelope> GetEnvelopeByCaseDetailDownloadIdAsync(int caseDetailDownloadId)
        {
            var query = _docuSignEnvelopeRepository.Table
                .Where(e => e.CaseDetailDownloadId == caseDetailDownloadId)
                .OrderByDescending(e => e.CreatedOnUtc);

            return await query.FirstOrDefaultAsync();
        }

        /// <summary>
        /// Insert DocuSign envelope
        /// </summary>
        public virtual async Task InsertEnvelopeAsync(CaseDetailDocuSignEnvelope envelope)
        {
            await _docuSignEnvelopeRepository.InsertAsync(envelope);
        }

        /// <summary>
        /// Update DocuSign envelope
        /// </summary>
        public virtual async Task UpdateEnvelopeAsync(CaseDetailDocuSignEnvelope envelope)
        {
            envelope.UpdatedOnUtc = DateTime.UtcNow;
            await _docuSignEnvelopeRepository.UpdateAsync(envelope);
        }

        /// <summary>
        /// Delete DocuSign envelope
        /// </summary>
        public virtual async Task DeleteEnvelopeAsync(CaseDetailDocuSignEnvelope envelope)
        {
            await _docuSignEnvelopeRepository.DeleteAsync(envelope);
        }

        /// <summary>
        /// Check and update envelope status from DocuSign
        /// </summary>
        public virtual async Task<CaseDetailDocuSignEnvelope> UpdateEnvelopeStatusAsync(int envelopeId)
        {
            try
            {
                var envelope = await GetEnvelopeByIdAsync(envelopeId);
                if (envelope == null)
                    throw new NopException("Envelope not found");

                // Get DocuSign client
                var (docuSignClient, accountId) = await GetDocuSignClientAsync();

                // Get envelope status
                var envelopesApi = new EnvelopesApi(docuSignClient);
                var envelopeData = envelopesApi.GetEnvelope(accountId, envelope.EnvelopeId);

                // Update status
                var oldStatus = envelope.EnvelopeStatus;
                envelope.EnvelopeStatus = MapDocuSignStatus(envelopeData.Status);

                // Update dates based on status
                if (envelope.EnvelopeStatus == DocuSignEnvelopeStatus.Delivered && envelope.DeliveredDateUtc == null)
                    envelope.DeliveredDateUtc = DateTime.UtcNow;

                if (envelope.EnvelopeStatus == DocuSignEnvelopeStatus.Completed && envelope.CompletedDateUtc == null)
                {
                    envelope.CompletedDateUtc = DateTime.UtcNow;
                    envelope.SignedDateUtc = DateTime.UtcNow;
                }

                if (envelope.EnvelopeStatus == DocuSignEnvelopeStatus.Declined && envelope.DeclinedDateUtc == null)
                    envelope.DeclinedDateUtc = DateTime.UtcNow;

                if (envelope.EnvelopeStatus == DocuSignEnvelopeStatus.Voided && envelope.VoidedDateUtc == null)
                    envelope.VoidedDateUtc = DateTime.UtcNow;

                await UpdateEnvelopeAsync(envelope);

                // If completed, download the signed document
                if (envelope.EnvelopeStatus == DocuSignEnvelopeStatus.Completed &&
                    envelope.SignedDocumentDownloadId == null)
                {
                    await DownloadSignedDocumentAsync(envelope);
                }

                return envelope;
            }
            catch (Exception ex)
            {
                await _logger.ErrorAsync($"Error updating envelope status: {ex.Message}", ex);
                throw;
            }
        }

        /// <summary>
        /// Download signed document from DocuSign
        /// </summary>
        public virtual async Task<int> DownloadSignedDocumentAsync(CaseDetailDocuSignEnvelope envelope)
        {
            try
            {
                // Get DocuSign client
                var (docuSignClient, accountId) = await GetDocuSignClientAsync();

                // Download signed document
                var envelopesApi = new EnvelopesApi(docuSignClient);
                var documentStream = envelopesApi.GetDocument(accountId, envelope.EnvelopeId, "combined");

                // Convert to byte array
                byte[] documentBytes;
                using (var memoryStream = new MemoryStream())
                {
                    documentStream.CopyTo(memoryStream);
                    documentBytes = memoryStream.ToArray();
                }

                // Get original document info
                var caseDetailDownload = await _caseService.GetCaseDetailDownloadById(envelope.CaseDetailDownloadId);
                var caseCustomer = await _customerService.GetCustomerByIdAsync(caseDetailDownload.CustomerId);
                var originalDownload = await _downloadService.GetDownloadByIdAsync(caseDetailDownload.DownloadId);

                var fileExtension = ".pdf";
                // Create new download for signed document
                var signedDownload = new Download
                {
                    DownloadGuid = Guid.NewGuid(),
                    UseDownloadUrl = false,
                    DownloadBinary = null,
                    ContentType = MimeTypes.ApplicationPdf,
                    Filename = $"Signed_{originalDownload.Filename}",
                    Extension = fileExtension,
                    IsNew = true
                };
                await _downloadService.SaveCaseDetailDocument(caseCustomer, signedDownload.DownloadGuid, documentBytes, MimeTypes.ApplicationPdf, fileExtension);
                await _downloadService.InsertDownloadAsync(signedDownload);

                // Update envelope with signed document ID
                envelope.SignedDocumentDownloadId = signedDownload.Id;
                await UpdateEnvelopeAsync(envelope);

                await _logger.InformationAsync($"Signed document downloaded. DownloadId: {signedDownload.Id}");

                return signedDownload.Id;
            }
            catch (Exception ex)
            {
                await _logger.ErrorAsync($"Error downloading signed document: {ex.Message}", ex);
                throw;
            }
        }

        /// <summary>
        /// Process DocuSign webhook event
        /// </summary>
        public virtual async Task ProcessWebhookEventAsync(string webhookData)
        {
            try
            {
                // Parse JSON webhook data
                var json = JObject.Parse(webhookData);

                var eventType = json["event"]?.ToString();
                var envelopeId = json["data"]?["envelopeId"]?.ToString();

                if (string.IsNullOrEmpty(envelopeId))
                {
                    await _logger.WarningAsync($"Received webhook without envelope ID");
                    return;
                }

                // Get envelope from database
                var envelope = await GetEnvelopeByDocuSignIdAsync(envelopeId);
                if (envelope == null)
                {
                    await _logger.WarningAsync($"Received webhook for unknown envelope: {envelopeId}");
                    return;
                }

                // Map event to status
                var newStatus = eventType switch
                {
                    "envelope-sent" => DocuSignEnvelopeStatus.Sent,
                    "envelope-delivered" => DocuSignEnvelopeStatus.Delivered,
                    "envelope-completed" => DocuSignEnvelopeStatus.Completed,
                    "recipient-completed" => DocuSignEnvelopeStatus.Signed,
                    "envelope-declined" => DocuSignEnvelopeStatus.Declined,
                    "envelope-voided" => DocuSignEnvelopeStatus.Voided,
                    _ => envelope.EnvelopeStatus
                };

                envelope.EnvelopeStatus = newStatus;

                // Update dates
                switch (newStatus)
                {
                    case DocuSignEnvelopeStatus.Delivered:
                        envelope.DeliveredDateUtc = DateTime.UtcNow;
                        break;
                    case DocuSignEnvelopeStatus.Signed:          
                        envelope.SignedDateUtc = DateTime.UtcNow;
                        break;
                    case DocuSignEnvelopeStatus.Completed:
                        if (envelope.SignedDateUtc == null)
                            envelope.SignedDateUtc = DateTime.UtcNow;
                        envelope.CompletedDateUtc = DateTime.UtcNow;
                        break;
                    case DocuSignEnvelopeStatus.Declined:
                        envelope.DeclinedDateUtc = DateTime.UtcNow;
                        break;
                    case DocuSignEnvelopeStatus.Voided:
                        envelope.VoidedDateUtc = DateTime.UtcNow;
                        break;
                }

                await UpdateEnvelopeAsync(envelope);

                if ((newStatus == DocuSignEnvelopeStatus.Signed || newStatus == DocuSignEnvelopeStatus.Completed) 
                    && envelope.SignedDocumentDownloadId == null)
                {
                    await DownloadSignedDocumentAsync(envelope);
                }

                await _logger.InformationAsync($"Webhook processed for envelope {envelopeId}. Event: {eventType}");
            }
            catch (Exception ex)
            {
                await _logger.ErrorAsync($"Error processing DocuSign webhook: {ex.Message}", ex);
                throw;
            }
        }

        /// <summary>
        /// Resend envelope for signing
        /// </summary>
        public virtual async Task ResendEnvelopeAsync(int envelopeId)
        {
            try
            {
                var envelope = await GetEnvelopeByIdAsync(envelopeId);
                if (envelope == null)
                    throw new NopException("Envelope not found");

                // Get DocuSign client
                var (docuSignClient, accountId) = await GetDocuSignClientAsync();

                // Resend notification
                var envelopesApi = new EnvelopesApi(docuSignClient);
                var recipientsUpdateSummary = envelopesApi.UpdateRecipientsDocumentVisibility(
                    accountId,
                    envelope.EnvelopeId,
                    new DocumentVisibilityList());

                await _logger.InformationAsync($"Envelope {envelope.EnvelopeId} resent successfully");
            }
            catch (Exception ex)
            {
                await _logger.ErrorAsync($"Error resending envelope: {ex.Message}", ex);
                throw;
            }
        }

        /// <summary>
        /// Void an envelope
        /// </summary>
        public virtual async Task<bool> VoidEnvelopeAsync(int envelopeId, string voidReason)
        {
            try
            {
                var envelope = await GetEnvelopeByIdAsync(envelopeId);
                if (envelope == null)
                    throw new NopException("Envelope not found");

                // Get DocuSign client
                var (docuSignClient, accountId) = await GetDocuSignClientAsync();

                // Void envelope
                var envelopesApi = new EnvelopesApi(docuSignClient);
                var voidEnvelope = new Envelope
                {
                    Status = "voided",
                    VoidedReason = voidReason
                };

                envelopesApi.Update(accountId, envelope.EnvelopeId, voidEnvelope);

                // Update local record
                envelope.EnvelopeStatus = DocuSignEnvelopeStatus.Voided;
                envelope.VoidedDateUtc = DateTime.UtcNow;
                envelope.VoidedReason = voidReason;
                await UpdateEnvelopeAsync(envelope);

                await _logger.InformationAsync($"Envelope {envelope.EnvelopeId} voided. Reason: {voidReason}");
                return true;
            }
            catch (Exception ex)
            {
                await _logger.ErrorAsync($"Error voiding envelope: {ex.Message}", ex);
                return false;
            }
        }

        /// <summary>
        /// Get sender view URL for admin to view envelope on DocuSign
        /// </summary>
        public virtual async Task<string> GetSenderViewUrlAsync(int envelopeId, string returnUrl = "")
        {
            var viewUrl = string.Empty;
            try
            {
                var envelope = await GetEnvelopeByIdAsync(envelopeId);
                if (envelope == null)
                    throw new NopException("Envelope not found");

                if (string.IsNullOrWhiteSpace(returnUrl))
                {
                    returnUrl = !string.IsNullOrWhiteSpace(_docuSignSettings.ReturnUrl) ? _docuSignSettings.ReturnUrl : _webHelper.GetStoreLocation();
                }

                // Get DocuSign client
                var (apiClient, accountId) = await GetDocuSignClientAsync();

                var envelopesApi = new EnvelopesApi(apiClient);

                // Create sender view request (for admin)
                //var viewRequest = new EnvelopeViewRequest
                //{
                //    ReturnUrl = !string.IsNullOrWhiteSpace(_docuSignSettings.ReturnUrl) ? _docuSignSettings.ReturnUrl : _webHelper.GetStoreLocation()
                //};

                //viewUrl = envelopesApi.CreateSenderView(accountId, envelope.EnvelopeId, viewRequest).Url;

                var viewRequest = new ConsoleViewRequest
                {
                    EnvelopeId = envelope.EnvelopeId,  // opens console at this specific envelope
                    ReturnUrl = returnUrl
                };

                viewUrl = (await envelopesApi.CreateConsoleViewAsync(accountId, viewRequest)).Url;
            }
            catch (Exception ex)
            {
                await _logger.ErrorAsync($"Error getting sender view URL for envelopeId: {envelopeId}.", ex);
            }

            return viewUrl;
        }

        /// <summary>
        /// Get recipient view URL for viewing signed document on DocuSign
        /// </summary>
        public virtual async Task<string> GetRecipientViewUrlAsync(int envelopeId, string returnUrl = "")
        {
            var viewUrl = string.Empty;
            try
            {
                var envelope = await GetEnvelopeByIdAsync(envelopeId);
                if (envelope == null)
                    throw new NopException("Envelope not found");

                if (string.IsNullOrWhiteSpace(returnUrl))
                {
                    returnUrl = !string.IsNullOrWhiteSpace(_docuSignSettings.ReturnUrl) ? _docuSignSettings.ReturnUrl : _webHelper.GetStoreLocation();
                }

                // Get DocuSign client
                var (apiClient, accountId) = await GetDocuSignClientAsync();

                var envelopesApi = new EnvelopesApi(apiClient);

                // Create recipient view request
                var viewRequest = new RecipientViewRequest
                {
                    ReturnUrl = returnUrl,
                    AuthenticationMethod = "none",
                    Email = envelope.SignerEmail,
                    UserName = envelope.SignerName,
                    ClientUserId = envelope.SignerEmail, // Use email as client user ID
                    RecipientId = "1"
                };

                viewUrl = (await envelopesApi.CreateRecipientViewAsync(accountId, envelope.EnvelopeId, viewRequest)).Url;
            }
            catch (Exception ex)
            {
                await _logger.ErrorAsync($"Error getting recipient view URL for envelopeId: {envelopeId}.", ex);
            }

            return viewUrl;
        }

        #endregion
    }
}