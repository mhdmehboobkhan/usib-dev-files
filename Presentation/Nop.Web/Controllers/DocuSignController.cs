using Microsoft.AspNetCore.Mvc;
using Nop.Core.Domain.Cases;
using Nop.Services.Cases;
using Nop.Services.Helpers;
using ILogger = Nop.Services.Logging.ILogger;

namespace Nop.Web.Controllers
{
    /// <summary>
    /// DocuSign controller
    /// </summary>
    public partial class DocuSignController : BasePublicCommonController
    {
        #region Fields

        private readonly IDocuSignService _docuSignService;
        private readonly ILogger _logger;
        private readonly ICaseService _caseService;
        private readonly IUrlService _urlService;

        #endregion

        #region Ctor

        public DocuSignController(IDocuSignService docuSignService,
            ILogger logger,
            ICaseService caseService,
            IUrlService urlService)
        {
            _docuSignService = docuSignService;
            _logger = logger;
            _caseService = caseService;
            _urlService = urlService;
        }

        #endregion

        #region Methods

        public async Task<IActionResult> SignDocument(string envelopeId)
        {
            var envelope = await _docuSignService.GetEnvelopeByDocuSignIdAsync(envelopeId);
            if (envelope == null)
                return InvokeHttp404();

            var caseDetailDownload = await _caseService.GetCaseDetailDownloadById(envelope.CaseDetailDownloadId);
            if (caseDetailDownload == null)
                return InvokeHttp404();

            if (envelope.EnvelopeStatus == DocuSignEnvelopeStatus.Declined ||
                envelope.EnvelopeStatus == DocuSignEnvelopeStatus.Voided)
            {
                return RedirectToRoute(Core.Http.NopRouteNames.General.CUSTOMER_CASEDETAILEDIT,
                    new { caseDetailId = caseDetailDownload.CaseDetailId });
            }

            // Return to wizard signing step if case is still on that step
            var caseDetail = await _caseService.GetCaseDetailById(caseDetailDownload.CaseDetailId);
            var returnRouteName = caseDetail?.CaseStepId == (int)CaseStep.DocumentSigning
                ? Core.Http.NopRouteNames.General.CUSTOMER_CASEDOCUMENTSIGNING
                : Core.Http.NopRouteNames.General.CUSTOMER_CASEDETAILEDIT;

            var returnUrl = await _urlService.BuildUrlAsync(returnRouteName,
                new { caseDetailId = caseDetailDownload.CaseDetailId });

            var signingUrl = await _docuSignService.GetRecipientViewUrlAsync(envelope.Id, returnUrl);
            return Redirect(signingUrl);
        }

        [HttpPost]
        [IgnoreAntiforgeryToken]
        public virtual async Task<IActionResult> Webhook()
        {
            try
            {
                string webhookData;
                using (var reader = new StreamReader(Request.Body))
                {
                    webhookData = await reader.ReadToEndAsync();
                }

                if (string.IsNullOrEmpty(webhookData))
                {
                    return BadRequest("Empty webhook data");
                }
                await _logger.InsertLogAsync(Core.Domain.Logging.LogLevel.Information, $"DocuSign webhook received.", webhookData);

                // Process webhook asynchronously
                await _docuSignService.ProcessWebhookEventAsync(webhookData);

                return Ok();
            }
            catch (Exception ex)
            {
                await _logger.ErrorAsync($"Error processing DocuSign webhook: {ex.Message}", ex);
                return Ok();
            }
        }

        #endregion
    }
}
