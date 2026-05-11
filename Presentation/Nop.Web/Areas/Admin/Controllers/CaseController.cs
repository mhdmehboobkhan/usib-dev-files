using DocumentFormat.OpenXml.Wordprocessing;
using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Core.Domain.Blogs;
using Nop.Core.Domain.Cases;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Media;
using Nop.Core.Domain.Messages;
using Nop.Core.Domain.Payments;
using Nop.Core.Events;
using Nop.Core.Extensions;
using Nop.Core.Infrastructure;
using Nop.Services.Cases;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Html;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Media;
using Nop.Services.Messages;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Services.Security;
using Nop.Web.Areas.Admin.Factories;
using Nop.Web.Areas.Admin.Models.Cases;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc;
using Nop.Web.Framework.Mvc.Filters;
using ILogger = Nop.Services.Logging.ILogger;

namespace Nop.Web.Areas.Admin.Controllers
{
    public partial class CaseController : BaseAdminController
    {
        #region Fields

        private readonly ICaseModelFactory _caseModelFactory;
        private readonly ICaseService _caseService;
        private readonly ICaseTemplateService _caseTemplateService;
        private readonly ICustomerActivityService _customerActivityService;
        private readonly IEventPublisher _eventPublisher;
        private readonly ILocalizationService _localizationService;
        private readonly IPermissionService _permissionService;
        private readonly IWorkContext _workContext;
        private readonly INopFileProvider _fileProvider;
        private readonly IDownloadService _downloadService;
        private readonly IPdfService _pdfService;
        private readonly IMessageTemplateService _messageTemplateService;
        private readonly IStoreContext _storeContext;
        private readonly IWorkflowMessageService _workflowMessageService;
        private readonly CaseSettings _caseSettings;
        private readonly IPaymentService _paymentService;
        private readonly IPriceFormatter _priceFormatter;
        private readonly ICustomerService _customerService;
        private readonly INotificationService _notificationService;
        private readonly IHtmlFormatter _htmlFormatter;
        private readonly IPaymentPluginManager _paymentPluginManager;
        private readonly IDocuSignService _docuSignService;
        private readonly DocuSignSettings _docuSignSettings;
        private readonly ILogger _logger;

        #endregion

        #region Ctor

        public CaseController(ICaseModelFactory blogModelFactory,
            ICaseService caseService,
            ICaseTemplateService caseTemplateService,
            ICustomerActivityService customerActivityService,
            IEventPublisher eventPublisher,
            ILocalizationService localizationService,
            IPermissionService permissionService,
            IWorkContext workContext,
            INopFileProvider fileProvider,
            IDownloadService downloadService,
            IPdfService pdfService,
            IMessageTemplateService messageTemplateService,
            IStoreContext storeContext,
            IWorkflowMessageService workflowMessageService,
            CaseSettings caseSettings,
            IPaymentService paymentService,
            IPriceFormatter priceFormatter,
            ICustomerService customerService,
            INotificationService notificationService,
            IHtmlFormatter htmlFormatter,
            IPaymentPluginManager paymentPluginManager,
            IDocuSignService docuSignService,
            DocuSignSettings docuSignSettings,
            ILogger logger)
        {
            _caseModelFactory = blogModelFactory;
            _caseService = caseService;
            _caseTemplateService = caseTemplateService;
            _customerActivityService = customerActivityService;
            _eventPublisher = eventPublisher;
            _localizationService = localizationService;
            _permissionService = permissionService;
            _workContext = workContext;
            _fileProvider = fileProvider;
            _downloadService = downloadService;
            _pdfService = pdfService;
            _messageTemplateService = messageTemplateService;
            _storeContext = storeContext;
            _workflowMessageService = workflowMessageService;
            _caseSettings = caseSettings;
            _paymentService = paymentService;
            _priceFormatter = priceFormatter;
            _customerService = customerService;
            _notificationService = notificationService;
            _htmlFormatter = htmlFormatter;
            _paymentPluginManager = paymentPluginManager;
            _docuSignService = docuSignService;
            _docuSignSettings = docuSignSettings;
            _logger = logger;
        }

        #endregion

        #region Utilities

        protected virtual async Task<CaseDetailDownload> SaveCaseDetailDocument(Customer customer, CaseDetail caseDetail, CaseDetailDocumentModel model,
            byte[] fileBinary, string contentType, string fileName, string fileExtension)
        {
            var download = new Download
            {
                DownloadGuid = Guid.NewGuid(),
                UseDownloadUrl = false,
                DownloadUrl = string.Empty,
                DownloadBinary = null,
                ContentType = contentType,
                //we store filename without extension for downloads
                Filename = _fileProvider.GetFileNameWithoutExtension(fileName),
                Extension = fileExtension,
                IsNew = true
            };
            await _downloadService.SaveCaseDetailDocument(customer, download.DownloadGuid, fileBinary, contentType, fileExtension);
            await _downloadService.InsertDownloadAsync(download);

            var caseDetailDownload = new CaseDetailDownload
            {
                CustomerId = customer.Id,
                CaseDetailId = caseDetail != null ? caseDetail.Id : 0,
                DownloadId = download.Id,
                Displayname = model.Displayname,
                Description = model.Description,
                TemplateId = model.TemplateId,
                Accept = model.Accept,
                DisplayOrder = model.DisplayOrder,
                DocumentUploadTypeId = model.DocumentUploadTypeId
            };
            await _caseService.InsertCaseDetailDownload(caseDetailDownload);

            return caseDetailDownload;
        }

        protected virtual async Task SaveSystemGeneratedNotes(int caseDetailId, string note, bool displayToCustomer)
        {
            var customerCustomer = await _workContext.GetCurrentCustomerAsync();
            await _caseService.InsertCaseDetailNote(new CaseDetailNote
            {
                SystemGenerated = true,
                CaseDetailId = caseDetailId,
                Note = note,
                DisplayToCustomer = displayToCustomer,
                CreatedBy = customerCustomer.Id
            });
        }

        #endregion

        #region Methods

        #region Cases

        public virtual IActionResult Index()
        {
            return RedirectToAction("List");
        }

        [CheckPermission(StandardPermission.Cases.CASES_VIEW)]
        public virtual async Task<IActionResult> List(int caseStatusId = 0)
        {
            //prepare model
            var searchModel = new CaseDetailSearchModel()
            {
                CaseStatusId = caseStatusId
            };
            await _caseModelFactory.PrepareCaseDetailSearchModel(searchModel);

            return View(searchModel);
        }

        [HttpPost]
        [CheckPermission(StandardPermission.Cases.CASES_VIEW)]
        public virtual async Task<IActionResult> List(CaseDetailSearchModel searchModel)
        {
            //prepare model
            var model = await _caseModelFactory.PrepareCaseDetailListModel(searchModel);

            return Json(model);
        }

        [CheckPermission(StandardPermission.Cases.CASES_VIEW)]
        public virtual async Task<IActionResult> Find()
        {
            //prepare model
            var model = new CaseDetailFindModel();

            return View(model);
        }

        [HttpPost]
        [CheckPermission(StandardPermission.Cases.CASES_VIEW)]
        public virtual async Task<IActionResult> GetCaseDetails(string caseNumber)
        {
            if (string.IsNullOrWhiteSpace(caseNumber))
                return Json(new { success = false, message = await _localizationService.GetResourceAsync("Admin.Cases.Find.CaseNumber.Required") });

            var caseDetail = await _caseService.GetCaseDetailByCaseNumber(CommonHelper.GetOnlyAlphanumericString(caseNumber), false);

            if (caseDetail == null)
                return Content("<div class='alert alert-warning'>" + (string.Format(await _localizationService.GetResourceAsync("Admin.Cases.Find.CaseNumber.NotFound"), caseNumber)) + "</div>");

            // Prepare your model
            var model = new CaseDetailModel();
            await _caseModelFactory.PrepareCaseDetailModel(model, caseDetail);

            return PartialView("_CaseDetail", model);
        }

        [CheckPermission(StandardPermission.Cases.CASES_CREATE_EDIT_DELETE)]
        public virtual async Task<IActionResult> Edit(int id)
        {
            //try to get a case detail with the specified id
            var caseDetail = await _caseService.GetCaseDetailById(id);
            if (caseDetail == null || caseDetail.Deleted)
                return RedirectToAction("List");

            //prepare model
            var model = new CaseDetailModel()
            {
                IsEdit = true
            };
            await _caseModelFactory.PrepareCaseDetailModel(model, caseDetail);

            return View(model);
        }

        [HttpPost, ParameterBasedOnFormName("save-continue", "continueEditing")]
        [CheckPermission(StandardPermission.Cases.CASES_CREATE_EDIT_DELETE)]
        public virtual async Task<IActionResult> Edit(CaseDetailModel model, bool continueEditing)
        {
            //try to get a case detail with the specified id
            var caseDetail = await _caseService.GetCaseDetailById(model.Id);
            if (caseDetail == null || caseDetail.Deleted)
                return RedirectToAction("List");

            var currentCustomer = await _workContext.GetCurrentCustomerAsync();

            var caseDetailPaymentOverview = await _caseService.GetCaseDetailPaymentOverview(caseDetail.Id);
            if (model.BailAmount < caseDetailPaymentOverview.TotalPaidAmount)
            {
                ModelState.AddModelError(nameof(model.BailAmount),
                    string.Format(await _localizationService.GetResourceAsync("Admin.CaseDetail.Fields.BailAmount.GreaterThanAuthorizedAmount"), caseDetailPaymentOverview.TotalAuthorizedAmountWithoutTax));
            }

            var existCaseDetail = await _caseService.GetCaseDetailByCaseNumber(model.CaseNumberDetail);
            if (existCaseDetail != null && !existCaseDetail.Deleted && existCaseDetail.Id != model.Id)
            {
                ModelState.AddModelError(nameof(model.CaseNumberDetail), await _localizationService.GetResourceAsync("Admin.CaseDetail.Fields.CaseNumberDetail.AlreadyExist"));
            }

            if (ModelState.IsValid)
            {
                var note = "Case Detail: ";
                if (model.CaseStatusId != caseDetail.CaseStatusId)
                {
                    note += $"Status changed from {((CaseStatus)caseDetail.CaseStatusId).ToString()} to {((CaseStatus)model.CaseStatusId).ToString()}.";
                }

                if (model.Archived != caseDetail.Archived)
                {
                    note += $"Archived changed from {caseDetail.Archived.ToTrueFalse()} to {model.Archived.ToTrueFalse()}.";
                }

                if (model.Active != caseDetail.Active)
                {
                    note += $"Active changed from {caseDetail.Active.ToTrueFalse()} to {model.Active.ToTrueFalse()}.";
                }

                if (model.BailAmount != caseDetail.BailAmount)
                {
                    note += $"Bail amount changed from {caseDetail.BailAmount} to {model.BailAmount}.";
                }

                await _caseService.InsertCaseDetailNote(new CaseDetailNote
                {
                    CaseDetailId = model.Id,
                    Note = note,
                    SystemGenerated = true,
                    DisplayToCustomer = false,
                    CreatedBy = currentCustomer.Id
                });

                caseDetail.BailAmount = model.BailAmount;
                caseDetail.Archived = model.Archived;
                caseDetail.CaseStatusId = model.CaseStatusId;
                caseDetail.Active = model.Active;

                if (model.CaseStatusId == (int)CaseStatus.closed)
                    caseDetail.ClosedOnUtc = DateTime.UtcNow;

                await _caseService.UpdateCaseDetail(caseDetail);

                //activity log
                await _customerActivityService.InsertActivityAsync("EditCaseDetail",
                    string.Format(await _localizationService.GetResourceAsync("ActivityLog.EditCaseDetail"), caseDetail.Id), caseDetail);

                _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.CaseDetail.Updated"));

                if (!continueEditing)
                    return RedirectToAction("List");

                return RedirectToAction("Edit", new { id = caseDetail.Id });
            }

            //prepare model
            model = await _caseModelFactory.PrepareCaseDetailModel(model, caseDetail);

            //if we got this far, something failed, redisplay form
            return View(model);
        }

        [HttpPost]
        [CheckPermission(StandardPermission.Cases.CASES_CREATE_EDIT_DELETE)]
        public virtual async Task<IActionResult> Delete(int id)
        {
            //try to get a case detail with the specified id
            var caseDetail = await _caseService.GetCaseDetailById(id);
            if (caseDetail == null || caseDetail.Deleted)
                return RedirectToAction("List");

            await _caseService.DeleteCaseDetail(caseDetail);

            //activity log
            await _customerActivityService.InsertActivityAsync("DeleteCaseDetail",
                string.Format(await _localizationService.GetResourceAsync("ActivityLog.DeleteCaseDetail"), caseDetail.Id), caseDetail);

            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.CaseDetail.Deleted"));

            return RedirectToAction("List");
        }

        [HttpPost, ActionName("Edit")]
        [FormValueRequired("capturecase")]
        [CheckPermission(StandardPermission.Cases.CASES_CREATE_EDIT_DELETE)]
        public virtual async Task<IActionResult> CaptureCase(int id)
        {
            //try to get a case detail with the specified id
            var caseDetail = await _caseService.GetCaseDetailById(id);
            if (caseDetail == null || caseDetail.Deleted)
                return RedirectToAction("List");

            try
            {
                //var errors = _caseService.Capture(caseDetail);
                //LogEditOrder(order.Id);

                //prepare model
                var model = await _caseModelFactory.PrepareCaseDetailModel(null, caseDetail);

                //foreach (var error in errors)
                //    ErrorNotification(error, false);

                return View(model);
            }
            catch (Exception exc)
            {
                //prepare model
                var model = await _caseModelFactory.PrepareCaseDetailModel(null, caseDetail);

                await _notificationService.ErrorNotificationAsync(exc, false);
                return View(model);
            }
        }

        [CheckPermission(StandardPermission.Cases.CASES_CREATE_EDIT_DELETE)]
        public virtual async Task<IActionResult> ComposeAnEmailPopup(int id)
        {
            //try to get a case detail with the specified id
            var caseDetail = await _caseService.GetCaseDetailById(id);
            if (caseDetail == null || caseDetail.Deleted)
                return RedirectToAction("List");

            var messageTemplates = (await _messageTemplateService.GetMessageTemplatesByNameAsync(MessageTemplateSystemNames.CaseDetailComposeAnEmailNotification, (await _storeContext.GetCurrentStoreAsync()).Id)).FirstOrDefault();
            if (messageTemplates == null)
                return RedirectToAction("List");

            //prepare model
            var model = await _caseModelFactory.PrepareComposeAnEmail(new ComposeAnEmailModel(), caseDetail, messageTemplates);
            return View(model);
        }

        [HttpPost]
        [FormValueRequired("save")]
        [CheckPermission(StandardPermission.Cases.CASES_CREATE_EDIT_DELETE)]
        public virtual async Task<IActionResult> ComposeAnEmailPopup(ComposeAnEmailModel model)
        {
            //try to get a case detail with the specified id
            var caseDetail = await _caseService.GetCaseDetailById(model.CaseId);
            if (caseDetail == null || caseDetail.Deleted)
                return RedirectToAction("List");

            var currentCustomer = await _workContext.GetCurrentCustomerAsync();

            var messageTemplates = (await _messageTemplateService.GetMessageTemplatesByNameAsync(MessageTemplateSystemNames.CaseDetailComposeAnEmailNotification, (await _storeContext.GetCurrentStoreAsync()).Id)).FirstOrDefault();
            if (messageTemplates == null)
                return RedirectToAction("List");

            var applicant = await _customerService.GetCustomerByIdAsync(caseDetail.CustomerId);

            if (ModelState.IsValid)
            {
                var body = _htmlFormatter.FormatText(model.Body, false, true, false, false, false, false);
                await _workflowMessageService.SendCaseDetailComposeAnEmailApplicantMessage(applicant, caseDetail, body, (await _workContext.GetWorkingLanguageAsync()).Id);

                await _caseService.InsertCaseDetailNote(new CaseDetailNote()
                {
                    CaseDetailId = caseDetail.Id,
                    Note = await _localizationService.GetResourceAsync("Admin.CaseDetail.ComposeAnEmail.systemnote"),
                    SystemGenerated = true,
                    CreatedBy = currentCustomer.Id,
                });

                _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.CaseDetail.ComposeAnEmail.Sent"));
                ViewBag.RefreshPage = true;
            }

            return View(model);
        }

        /// <summary>
        /// Handle case authorize payment at this page
        /// </summary>
        /// <param name="caseDetailId"></param>
        /// <param name="showAddLaterButton">Only true when customer pay one payment</param>
        /// <param name="cardDetailId">Will use for reauthorize payment</param>
        /// <param name="authorizeTransactionId">Will use for reauthorize payment</param>
        /// <param name="authorizedAmount">Will use for reauthorize payment</param>
        /// <returns></returns>
        [CheckPermission(StandardPermission.Cases.CASES_CREATE_EDIT_DELETE)]
        public virtual async Task<IActionResult> CaseCreditCardInfo(int caseDetailId, bool showAddLaterButton = false, int cardDetailId = 0,
            int authorizeTransactionId = 0, decimal authorizedAmount = 0, int merchantAccountId = 0, int authorizedCustomerId = 0)
        {
            var model = new CaseDetailCreditCardModel();

            var caseDetail = await _caseService.GetCaseDetailById(caseDetailId);
            if (caseDetail == null || caseDetail.Deleted)
                return RedirectToRoute("List");

            await _caseModelFactory.PrepareCaseDetailCreditCardModel(model, caseDetail: caseDetail);
            model.AuthorizeTransactionId = authorizeTransactionId;
            model.MerchantAccountId = merchantAccountId;
            model.AuthorizedCustomerId = authorizedCustomerId;
            model.CardDetailId = cardDetailId;
            if (authorizeTransactionId > 0 && authorizedAmount > 0)
            {
                model.AuthorizeAmount = Convert.ToInt32(authorizedAmount);
                model.AuthorizeAmountDetail = await _priceFormatter.FormatPriceAsync(authorizedAmount);

                var caseDetailPaymentOverview = await _caseService.GetCaseDetailPaymentOverview(caseDetail.Id, authorizeTransactionId);
                model.AuthorizedTransactionTax = await _priceFormatter.FormatPriceAsync(caseDetailPaymentOverview.TotalAuthorizedTax);
            }

            return View(model);
        }

        [HttpPost, ActionName("CaseCreditCardInfo")]
        [CheckPermission(StandardPermission.Cases.CASES_CREATE_EDIT_DELETE)]
        public virtual async Task<IActionResult> CaseCreditCardInfo(int caseDetailId, CaseDetailCreditCardModel model, IFormCollection form)
        {
            var caseDetail = await _caseService.GetCaseDetailById(caseDetailId);
            if (caseDetail == null || caseDetail.Deleted)
                return RedirectToRoute("List");

            var currentCustomer = await _workContext.GetCurrentCustomerAsync();

            // if we remove this check then make sure to set case detail customer in payment request to save cards with his id
            //if (model.AuthorizeTransactionId == 0)
            //    ModelState.AddModelError("", await _localizationService.GetResourceAsync("CaseDetail.Fields.AuthorizeTransaction.NotFound"));

            if (caseDetail.BailAmount == 0)
                ModelState.AddModelError("", await _localizationService.GetResourceAsync("CaseDetail.Fields.BailAmount.GreaterThan"));

            if (model.AuthorizeAmount == 0)
                ModelState.AddModelError("", await _localizationService.GetResourceAsync("CaseDetail.Fields.AuthorizeAmount.GreaterThan"));

            var caseDetailPaymentOverview = await _caseService.GetCaseDetailPaymentOverview(caseDetail.Id);
            if (model.AuthorizeAmount > caseDetailPaymentOverview.PendingAmount)
                ModelState.AddModelError("", string.Format(await _localizationService.GetResourceAsync("CaseDetail.Fields.BailAmount.LessThanPending"), caseDetailPaymentOverview.PendingAmount));

            var customerId = model.AuthorizedCustomerId > 0 ? model.AuthorizedCustomerId : caseDetail.CustomerId;
            var authorizedCustomer = await _customerService.GetCustomerByIdAsync(customerId);
            if (authorizedCustomer == null)
                ModelState.AddModelError("", await _localizationService.GetResourceAsync("CaseDetail.Fields.AuthorizedCustomer.NotFound"));

            if (ModelState.IsValid)
            {
                var applicantCustomer = await _customerService.GetCustomerByIdAsync(caseDetail.CustomerId);

                //filter by country
                var paymentMethod = await _paymentPluginManager.LoadPluginBySystemNameAsync(CoreConstants.AuthorizeNetPaymentMethodSystemName);
                if (paymentMethod != null)
                {
                    var warnings = await paymentMethod.ValidatePaymentFormAsync(form);
                    foreach (var warning in warnings)
                        ModelState.AddModelError("", warning);
                    if (ModelState.IsValid)
                    {
                        var transactionTax = CommonHelper.CalculateByPercentage(model.AuthorizeAmount, _caseSettings.TransactionPercentAgeOfFee);
                        var totalAuthorizedAmount = model.AuthorizeAmount + transactionTax;
                        var caseDetailCreditCardPayment = new CaseDetailCreditCardPayment()
                        {
                            CustomerId = authorizedCustomer.Id,
                            CaseDetailId = caseDetail.Id,
                            AuthorizedAmount = totalAuthorizedAmount,
                            AuthorizedAmountWithoutTax = model.AuthorizeAmount,
                            TransactionFeeTax = transactionTax,
                            CreatedOnUtc = DateTime.UtcNow,
                            UpdatedOnUtc = DateTime.UtcNow,
                        };
                        var paymentRequest = await paymentMethod.GetPaymentInfoAsync(form);
                        paymentRequest.CustomerId = authorizedCustomer.Id;
                        paymentRequest.CaseDetail = caseDetail;
                        paymentRequest.OrderGuid = caseDetailCreditCardPayment.CreditCardPaymentGuid;
                        paymentRequest.OrderTotal = totalAuthorizedAmount;
                        paymentRequest.CustomValues.Add(new CustomValue("PaymentTransactionTypeId", ((int)PaymentTransactionType.CreditCardCollateral).ToString()));

                        if (model.AuthorizeTransactionId > 0)
                            paymentRequest.CustomValues.Add(new CustomValue("AuthorizeTransactionId", model.AuthorizeTransactionId.ToString()));

                        //paymentRequest.CustomValues.Add("Plugins.Payments.Square.Fields.Wallet.Key", "true");
                        var processPaymentResult = await paymentMethod.ProcessPaymentAsync(paymentRequest);
                        if (processPaymentResult == null)
                            throw new NopException("processPaymentResult is not available");

                        if (processPaymentResult.Success && (processPaymentResult.NewPaymentStatus == PaymentStatus.Paid || processPaymentResult.NewPaymentStatus == PaymentStatus.Authorized))
                        {
                            caseDetailCreditCardPayment.AuthorizationTransactionId = processPaymentResult.AuthorizationTransactionId;
                            caseDetailCreditCardPayment.AuthorizationTransactionCode = processPaymentResult.AuthorizationTransactionCode;
                            caseDetailCreditCardPayment.AuthorizationTransactionResult = processPaymentResult.AuthorizationTransactionResult;
                            caseDetailCreditCardPayment.CaptureTransactionId = processPaymentResult.CaptureTransactionId;
                            caseDetailCreditCardPayment.CaptureTransactionResult = processPaymentResult.CaptureTransactionResult;
                            caseDetailCreditCardPayment.PaymentMethodSystemName = paymentMethod.PluginDescriptor.SystemName;
                            caseDetailCreditCardPayment.PaymentStatusId = (int)processPaymentResult.NewPaymentStatus;

                            if (!string.IsNullOrEmpty(caseDetailCreditCardPayment.CaptureTransactionId))
                                caseDetailCreditCardPayment.CaptureDateUtc = DateTime.UtcNow;

                            if (!string.IsNullOrEmpty(caseDetailCreditCardPayment.AuthorizationTransactionId))
                                caseDetailCreditCardPayment.AuthorizationDateUtc = DateTime.UtcNow;

                            await _caseService.InsertCaseDetailCreditCardPayment(caseDetailCreditCardPayment);

                            if (processPaymentResult.NewPaymentStatus == PaymentStatus.Paid)
                            {
                                var caseDetailCardPayments = await _caseService.GetAllCaseDetailCreditCardPayments(caseDetailId: caseDetail.Id);
                                if (caseDetailCardPayments.Where(x => x.PaymentStatus == PaymentStatus.Paid).Sum(x => x.AuthorizedAmountWithoutTax) >= caseDetail.BailAmount)
                                {
                                    caseDetail.PaidDateUtc = DateTime.UtcNow;

                                    //add a note
                                    await _caseService.InsertCaseDetailNote(new CaseDetailNote
                                    {
                                        CaseDetailId = caseDetailCreditCardPayment.CaseDetailId,
                                        Note = "Case all payments paid successfully",
                                        SystemGenerated = true,
                                        DisplayToCustomer = true,
                                        CreatedBy = currentCustomer.Id
                                    });
                                }
                            }
                            await _caseService.UpdateCaseDetail(caseDetail);

                            var ccEmails = "";
                            if (authorizedCustomer.Id != caseDetail.CustomerId)
                            {
                                ccEmails = applicantCustomer.Email;
                            }

                            var cardNumber = form["CardNumber"];
                            if (model.AuthorizeTransactionId == 0)
                            {
                                //add a note
                                await _caseService.InsertCaseDetailNote(new CaseDetailNote
                                {
                                    CaseDetailId = caseDetailCreditCardPayment.CaseDetailId,
                                    Note = currentCustomer.Email +
                                    " Authorized an amount of " + await _priceFormatter.FormatPriceAsync(model.AuthorizeAmount) +
                                    " towards Collateral " + await _priceFormatter.FormatPriceAsync(caseDetail.BailAmount) + ", case file " + caseDetail.CaseNumber + ".",
                                    SystemGenerated = true,
                                    DisplayToCustomer = true,
                                    CreatedBy = currentCustomer.Id
                                });

                                if (!string.IsNullOrEmpty(cardNumber))
                                {
                                    await _caseService.InsertCaseDetailNote(new CaseDetailNote
                                    {
                                        CaseDetailId = caseDetailCreditCardPayment.CaseDetailId,
                                        Note = currentCustomer.Email + " added card " + cardNumber.ToString().Substring(cardNumber.ToString().Length - 4) + " towards Collateral to case file " + caseDetail.CaseNumber + ".",
                                        SystemGenerated = true,
                                        DisplayToCustomer = true
                                    });
                                }

                                await _workflowMessageService.SendCaseDetailCreditCardPaymentAuthorizeByAdminToCustomerMessage(authorizedCustomer,
                                    caseDetailCreditCardPayment, caseDetail, (await _workContext.GetWorkingLanguageAsync()).Id, ccEmails);

                                _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Cases.transactions.Authorized"), true);
                            }
                            else
                            {
                                //add a note
                                await _caseService.InsertCaseDetailNote(new CaseDetailNote
                                {
                                    CaseDetailId = caseDetailCreditCardPayment.CaseDetailId,
                                    Note = currentCustomer.Email +
                                    " re-authorized an amount of " + await _priceFormatter.FormatPriceAsync(model.AuthorizeAmount),
                                    SystemGenerated = true,
                                    DisplayToCustomer = true,
                                    CreatedBy = currentCustomer.Id
                                });

                                await _workflowMessageService.SendCaseDetailCreditCardPaymentReAuthorizeByAdminToCustomerMessage(authorizedCustomer,
                                    caseDetailCreditCardPayment, caseDetail, (await _workContext.GetWorkingLanguageAsync()).Id, ccEmails);

                                _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Cases.transactions.ReAuthorized"), true);
                            }

                            return RedirectToAction("Edit", new { id = caseDetail.Id });
                        }
                        else
                        {
                            var maskedCardNumber = CommonHelper.GetLastFourDigitsOfCard(paymentRequest.CreditCardNumber);
                            await _workflowMessageService.SendCaseDetailCreditCardPaymentDeclineAdminMessage(authorizedCustomer, caseDetailCreditCardPayment,
                                caseDetail, (await _workContext.GetWorkingLanguageAsync()).Id, maskedCardNumber);
                            await _workflowMessageService.SendCaseDetailCreditCardPaymentDeclineContactPersonMessage(authorizedCustomer, caseDetailCreditCardPayment,
                                caseDetail, (await _workContext.GetWorkingLanguageAsync()).Id, maskedCardNumber);

                            var errors = string.Join(",", processPaymentResult.Errors);
                            _notificationService.ErrorNotification(errors);
                        }
                    }
                }
            }

            await _caseModelFactory.PrepareCaseDetailCreditCardModel(model, caseDetail: caseDetail);
            return View(model);
        }

        [CheckPermission(StandardPermission.Cases.CASES_CREATE_EDIT_DELETE)]
        public virtual async Task<IActionResult> VoidCaseCreditCardPayment(int caseDetailId, int authorizeTransactionId)
        {
            var caseDetail = await _caseService.GetCaseDetailById(caseDetailId);
            if (caseDetail == null || caseDetail.Deleted)
                return RedirectToRoute("List");

            try
            {
                var paymentMethod = await _paymentPluginManager.LoadPluginBySystemNameAsync(CoreConstants.AuthorizeNetPaymentMethodSystemName);
                if (paymentMethod == null)
                    throw new NopException("Payment method could not be loaded");

                var voidPaymentResult = await paymentMethod.VoidAsync(new VoidPaymentRequest()
                {
                    CustomerAuthorizeTranscationId = authorizeTransactionId
                });

                if (voidPaymentResult.Errors.Count > 0)
                {
                    _notificationService.ErrorNotification(string.Join(", ", voidPaymentResult.Errors), true);
                }
                else
                {
                    _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Cases.transactions.Voided"));
                }
            }
            catch (Exception exc)
            {
                await _notificationService.ErrorNotificationAsync(exc, true);
            }

            return RedirectToAction("Edit", new { id = caseDetail.Id });
        }

        #endregion

        #region Payment proof

        [HttpPost]
        [CheckPermission(StandardPermission.Cases.CASES_CREATE_EDIT_DELETE)]
        public virtual async Task<IActionResult> CasePaymentProofInfoList(CaseDetailPaymentProofSearchModel searchModel)
        {
            var model = await _caseModelFactory.PrepareCaseDetailPaymentProofListModel(searchModel);
            return Json(model);
        }

        [CheckPermission(StandardPermission.Cases.CASES_CREATE_EDIT_DELETE)]
        public virtual async Task<IActionResult> CasePaymentProofInfo(int caseDetailId, int paymentProofId = 0)
        {
            var caseDetail = await _caseService.GetCaseDetailById(caseDetailId);
            if (caseDetail == null || caseDetail.Deleted)
                return RedirectToAction("List");

            var applicant = await _customerService.GetCustomerByIdAsync(caseDetail.CustomerId);

            var caseCollateralTypes = await _caseService.GetCaseDetailCollateralTypesByCaseDetailId(caseDetail.Id);
            if (!caseDetail.AllowedCasePaymentProofTypes(caseCollateralTypes).Any())
            {
                return RedirectToAction("Edit", new { id = caseDetail.Id });
            }

            var casePaymentProof = await _caseService.GetCaseDetailPaymentProofById(paymentProofId);
            var model = new CaseDetailPaymentProofModel()
            {
                Id = paymentProofId,
            };
            await _caseModelFactory.PrepareCaseDetailPaymentProofModel(model, caseDetail: caseDetail, casePaymentProof: casePaymentProof);
            return View(model);
        }

        [HttpPost]
        [CheckPermission(StandardPermission.Cases.CASES_CREATE_EDIT_DELETE)]
        public virtual async Task<IActionResult> CasePaymentProofInfo(int caseDetailId, CaseDetailPaymentProofModel model)
        {
            var caseDetail = await _caseService.GetCaseDetailById(caseDetailId);
            if (caseDetail == null || caseDetail.Deleted)
                return RedirectToAction("List");

            var applicant = await _customerService.GetCustomerByIdAsync(caseDetail.CustomerId);

            var caseCollateralTypes = await _caseService.GetCaseDetailCollateralTypesByCaseDetailId(caseDetail.Id);
            if (!caseDetail.AllowedCasePaymentProofTypes(caseCollateralTypes).Any())
            {
                return RedirectToAction("Edit", new { id = caseDetail.Id });
            }

            if (caseDetail.BailAmount == 0)
            {
                ModelState.AddModelError("", await _localizationService.GetResourceAsync("CaseDetail.Fields.BailAmount.GreaterThan"));
            }

            var httpPostedFile = Request.Form.Files.FirstOrDefault();
            if (httpPostedFile == null && model.CaseDetailDownloadId == 0)
            {
                ModelState.AddModelError("", "No file uploaded");
            }

            var currentCustomer = await _workContext.GetCurrentCustomerAsync();
            CaseDetailPaymentProof casePayProof = null;
            try
            {
                if (ModelState.IsValid)
                {
                    var previousStatusId = (int)CasePaymentProofStatus.Pending;
                    var casePaymentProof = await _caseService.GetCaseDetailPaymentProofById(model.Id);
                    if (casePaymentProof == null)
                    {
                        casePaymentProof = new CaseDetailPaymentProof()
                        {
                            CustomerId = currentCustomer.Id,
                            CaseDetailId = caseDetail.Id,
                        };
                    }
                    else
                    {
                        previousStatusId = casePaymentProof.CasePaymentProofStatusId;
                    }

                    if (httpPostedFile != null)
                    {
                        var fileBinary = await _downloadService.GetDownloadBitsAsync(httpPostedFile);
                        var contentType = httpPostedFile.ContentType;
                        var fileName = httpPostedFile.FileName;

                        var fileExtension = _fileProvider.GetFileExtension(fileName);
                        if (!string.IsNullOrEmpty(fileExtension))
                            fileExtension = fileExtension.ToLowerInvariant();

                        var download = new Download
                        {
                            DownloadGuid = Guid.NewGuid(),
                            UseDownloadUrl = false,
                            DownloadUrl = string.Empty,
                            DownloadBinary = null,
                            ContentType = contentType,
                            //we store filename without extension for downloads
                            Filename = _fileProvider.GetFileNameWithoutExtension(fileName),
                            Extension = fileExtension,
                            IsNew = true
                        };

                        await _downloadService.SaveCaseDetailDocument(applicant, download.DownloadGuid, fileBinary, contentType, fileExtension);
                        await _downloadService.InsertDownloadAsync(download);

                        var caseDetailDownload = new CaseDetailDownload
                        {
                            CustomerId = caseDetail.CustomerId,
                            CaseDetailId = caseDetail.Id,
                            DownloadId = download.Id,
                            Displayname = fileName,
                            Description = "",
                            Accept = true,
                            DisplayOrder = 0,
                            TemplateId = 0,
                            DocumentUploadTypeId = (int)DocumentUploadType.ProofOfPayment
                        };
                        await _caseService.InsertCaseDetailDownload(caseDetailDownload);

                        if (casePaymentProof.CaseDetailDownloadId > 0)
                        {
                            var caseDetailDocument = await _caseService.GetCaseDetailDownloadById(casePaymentProof.CaseDetailDownloadId);
                            if (caseDetailDocument != null)
                            {
                                var caseDetailDocumentCus = await _customerService.GetCustomerByIdAsync(caseDetailDocument.CustomerId);
                                var caseDetailDocumentDownload = await _downloadService.GetDownloadByIdAsync(caseDetailDocument.DownloadId);
                                var deleteFilePath = _fileProvider.MapPath(string.Format(NopCasesDefaults.DefaultDocumentFilesPath, caseDetailDocumentCus.CustomerGuid));
                                var deleteDileName = caseDetailDocumentDownload.DownloadGuid + caseDetailDocumentDownload.Extension;
                                deleteFilePath = _fileProvider.Combine(deleteFilePath, deleteDileName);

                                if (_fileProvider.FileExists(deleteFilePath))
                                    _fileProvider.DeleteFile(deleteFilePath);
                                await _caseService.DeleteCaseDetailDownload(caseDetailDocument);
                            }
                        }
                        casePaymentProof.CaseDetailDownloadId = caseDetailDownload.Id;
                    }

                    casePaymentProof.CasePaymentProofTypeId = model.CasePaymentProofTypeId;
                    casePaymentProof.PaymentAmount = model.PaymentAmount;
                    casePaymentProof.CasePaymentProofStatusId = model.CasePaymentProofStatusId;

                    var message = string.Empty;
                    if (casePaymentProof.Id == 0)
                    {
                        message = await _localizationService.GetResourceAsync("Admin.CaseDetail.CaseDetails.CasePaymentProofUploaded");
                        var caseDetailNote = new CaseDetailNote()
                        {
                            CaseDetailId = caseDetail.Id,
                            Note = message,
                            SystemGenerated = true,
                            DisplayToCustomer = true,
                            CreatedBy = currentCustomer.Id
                        };
                        await _caseService.InsertCaseDetailNote(caseDetailNote);

                        await _caseService.InsertCaseDetailPaymentProof(casePaymentProof);

                        _notificationService.WarningNotification(message);
                    }
                    else
                    {
                        if (previousStatusId != (int)CasePaymentProofStatus.Approved && casePaymentProof.CasePaymentProofStatusId == (int)CasePaymentProofStatus.Approved)
                        {
                            message = await _localizationService.GetResourceAsync("Admin.CaseDetail.CaseDetails.CasePaymentProofApproved");
                            var caseDetailNote = new CaseDetailNote()
                            {
                                CaseDetailId = caseDetail.Id,
                                Note = message,
                                SystemGenerated = true,
                                DisplayToCustomer = true,
                                CreatedBy = currentCustomer.Id
                            };
                            await _caseService.InsertCaseDetailNote(caseDetailNote);

                            // update linked case fee status to approved when payment proof approved
                            var caseDetailFee = (await _caseService.GetAllCaseDetailFees(caseDetailDownloadId: casePaymentProof.CaseDetailDownloadId)).FirstOrDefault();
                            if (caseDetailFee != null)
                            {
                                caseDetailFee.CaseFeeStatusId = (int)CaseFeeStatus.Approved;
                                await _caseService.UpdateCaseDetailFee(caseDetailFee);
                            }

                            _notificationService.WarningNotification(message);
                        }
                        if (previousStatusId != (int)CasePaymentProofStatus.Rejected && casePaymentProof.CasePaymentProofStatusId == (int)CasePaymentProofStatus.Rejected)
                        {
                            message = await _localizationService.GetResourceAsync("Admin.CaseDetail.CaseDetails.CasePaymentProofRejected");
                            var caseDetailNote = new CaseDetailNote()
                            {
                                CaseDetailId = caseDetail.Id,
                                Note = message,
                                SystemGenerated = true,
                                DisplayToCustomer = true,
                                CreatedBy = currentCustomer.Id
                            };
                            await _caseService.InsertCaseDetailNote(caseDetailNote);

                            // update linked case fee status to rejected when payment proof rejected
                            var caseDetailFee = (await _caseService.GetAllCaseDetailFees(caseDetailDownloadId: casePaymentProof.CaseDetailDownloadId)).FirstOrDefault();
                            if (caseDetailFee != null)
                            {
                                caseDetailFee.CaseFeeStatusId = (int)CaseFeeStatus.Rejected;
                                await _caseService.UpdateCaseDetailFee(caseDetailFee);
                            }

                            _notificationService.WarningNotification(message);
                        }

                        await _caseService.UpdateCaseDetailPaymentProof(casePaymentProof);
                    }

                    casePayProof = casePaymentProof;
                    await _caseService.UpdateCaseDetail(caseDetail);
                }
            }
            catch (Exception ex)
            {

            }

            await _caseModelFactory.PrepareCaseDetailPaymentProofModel(model, caseDetail: caseDetail, casePaymentProof: casePayProof);
            return View(model);
        }

        #endregion

        #region Payment proof

        [CheckPermission(StandardPermission.Cases.CASES_CREATE_EDIT_DELETE)]
        public virtual async Task<IActionResult> CaseFeeEdit(int id)
        {
            var caseDetailFee = await _caseService.GetCaseDetailFeeById(id);
            if (caseDetailFee == null)
                return RedirectToAction("List");

            var caseDetail = await _caseService.GetCaseDetailById(caseDetailFee.CaseDetailId);
            if (caseDetail == null || caseDetail.Deleted)
                return RedirectToAction("List");

            var model = new CaseDetailFeeMainModel();
            await _caseModelFactory.PrepareCaseDetailFeeMainModel(model, fee: caseDetailFee, caseDetail: caseDetail);
            return View(model);
        }

        [HttpPost]
        [CheckPermission(StandardPermission.Cases.CASES_CREATE_EDIT_DELETE)]
        public virtual async Task<IActionResult> CaseFeeEdit(CaseDetailFeeMainModel model)
        {
            var caseDetailFee = await _caseService.GetCaseDetailFeeById(model.Id);
            if (caseDetailFee == null)
                return RedirectToAction("List");

            var caseDetail = await _caseService.GetCaseDetailById(caseDetailFee.CaseDetailId);
            if (caseDetail == null || caseDetail.Deleted)
                return RedirectToAction("List");

            var currentCustomer = await _workContext.GetCurrentCustomerAsync();

            if (ModelState.IsValid)
            {
                var previousStatusId = caseDetailFee.CaseFeeStatusId;
                caseDetailFee.CaseFeeStatusId = model.StatusId;
                await _caseService.UpdateCaseDetailFee(caseDetailFee);

                if (previousStatusId != caseDetailFee.CaseFeeStatusId)
                {
                    var caseDetailNote = new CaseDetailNote()
                    {
                        CaseDetailId = caseDetail.Id,
                        Note = $"Fee status has been updated from {(CaseFeeStatus)previousStatusId} to {caseDetailFee.CaseFeeStatus}.",
                        SystemGenerated = true,
                        DisplayToCustomer = true,
                        CreatedBy = currentCustomer.Id
                    };
                    await _caseService.InsertCaseDetailNote(caseDetailNote);
                }

                if (previousStatusId != (int)CaseFeeStatus.Approved && 
                    caseDetailFee.CaseFeeStatusId == (int)CaseFeeStatus.Approved)
                {
                    var linkedProof = await _caseService.GetCaseDetailPaymentProofByFeeIdAsync(caseDetailFee.Id);
                    if (linkedProof != null)
                    {
                        linkedProof.CasePaymentProofStatusId = (int)CasePaymentProofStatus.Approved;
                        await _caseService.UpdateCaseDetailPaymentProof(linkedProof);
                    }
                }

                _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Cases.Fee.Updated"));

                return RedirectToAction("Edit", new { id = caseDetail.Id });
            }

            //prepare model
            await _caseModelFactory.PrepareCaseDetailFeeMainModel(model, fee: caseDetailFee, caseDetail: caseDetail);

            return View(model);
        }

        #endregion

        #region CaseDetail note

        [HttpPost]
        [CheckPermission(StandardPermission.Cases.CASES_CREATE_EDIT_DELETE)]
        public virtual async Task<IActionResult> CaseDetailNoteAdd(CaseDetailNoteModel model)
        {
            //try to get a case with the specified id
            var caseDetail = await _caseService.GetCaseDetailById(model.CaseDetailId)
                ?? throw new ArgumentException("No case found with the specified id");

            var caseDetailNote = await _caseService.GetCaseDetailNoteByNote(model.Note, model.CaseDetailId);
            if (caseDetailNote != null)
                return Content("Note already exist for this case.");

            await _caseService.InsertCaseDetailNote(new CaseDetailNote
            {
                CaseDetailId = model.CaseDetailId,
                Note = model.Note,
                DisplayToCustomer = model.DisplayToCustomer,
                CreatedBy = (await _workContext.GetCurrentCustomerAsync()).Id
            });

            return Json(new { Result = true });
        }

        [HttpPost]
        [CheckPermission(StandardPermission.Cases.CASES_CREATE_EDIT_DELETE)]
        public virtual async Task<IActionResult> CaseDetailNoteList(CaseDetailNoteSearchModel searchModel)
        {
            //try to get a case with the specified id
            var caseDetail = _caseService.GetCaseDetailById(searchModel.CaseDetailId)
                ?? throw new ArgumentException("No case found with the specified id");

            //prepare model
            var model = await _caseModelFactory.PrepareCaseDetailNoteListModel(searchModel);

            return Json(model);
        }

        [HttpPost]
        [CheckPermission(StandardPermission.Cases.CASES_CREATE_EDIT_DELETE)]
        public virtual async Task<IActionResult> CaseDetailNoteUpdate(CaseDetailNoteModel model)
        {
            //try to get a case with the specified id
            var caseDetail = await _caseService.GetCaseDetailById(model.CaseDetailId)
                ?? throw new ArgumentException("No case found with the specified id");

            var caseDetailNote = await _caseService.GetCaseDetailNoteById(model.Id);
            if (caseDetailNote == null)
                return Content("No note found with the specified id.");

            caseDetailNote.DisplayToCustomer = model.DisplayToCustomer;
            await _caseService.UpdateCaseDetailNote(caseDetailNote);

            return new NullJsonResult();
        }

        [HttpPost]
        [CheckPermission(StandardPermission.Cases.CASES_CREATE_EDIT_DELETE)]
        public virtual async Task<IActionResult> CaseDetailNoteDelete(int id)
        {
            var caseDetailNote = await _caseService.GetCaseDetailNoteById(id);
            if (caseDetailNote == null || caseDetailNote.Deleted)
                return Content("No note found with the specified id.");

            await _caseService.DeleteCaseDetailNote(caseDetailNote);

            return new NullJsonResult();
        }

        #endregion

        #region CaseDetail additional contact

        [HttpPost]
        [CheckPermission(StandardPermission.Cases.CASES_CREATE_EDIT_DELETE)]
        public virtual async Task<IActionResult> CaseDetailAdditionalContactsList(CaseDetailContactSearchModel searchModel)
        {
            //prepare model
            var model = await _caseModelFactory.PrepareCaseDetailContactListModel(searchModel);

            return Json(model);
        }

        #endregion

        #region CaseDetail Documents

        [HttpPost]
        [CheckPermission(StandardPermission.Cases.CASES_CREATE_EDIT_DELETE)]
        public virtual async Task<IActionResult> CaseDetailDocumentList(CaseDetailDocumentSearchModel searchModel)
        {
            //try to get a case with the specified id
            var caseDetail = await _caseService.GetCaseDetailById(searchModel.CaseDetailId)
                ?? throw new ArgumentException("No case found with the specified id");

            //prepare model
            var model = await _caseModelFactory.PrepareCaseDetailDocumentsListModel(searchModel);

            return Json(model);
        }

        [CheckPermission(StandardPermission.Cases.CASES_CREATE_EDIT_DELETE)]
        public virtual async Task<IActionResult> CaseDetailDocumentCreatePopup(int caseDetailId, bool createByTemplate = false)
        {
            var model = new CaseDetailDocumentModel()
            {
                CaseDetailId = caseDetailId,
                CreateByTemplate = createByTemplate,
                Accept = true
            };
            await _caseModelFactory.PrepareCaseDetailDocumentModel(model, null);
            return View(model);
        }

        [HttpPost]
        [FormValueRequired("save")]
        [CheckPermission(StandardPermission.Cases.CASES_CREATE_EDIT_DELETE)]
        public virtual async Task<IActionResult> CaseDetailDocumentCreatePopup(CaseDetailDocumentModel model)
        {
            //try to get a case with the specified id
            var caseDetail = await _caseService.GetCaseDetailById(model.CaseDetailId);
            if (caseDetail == null)
                ModelState.AddModelError("", "No case found with the specified id");

            var httpPostedFile = Request.Form.Files.FirstOrDefault();
            if (httpPostedFile == null && !model.CreateByTemplate)
            {
                ModelState.AddModelError("", "No file uploaded");
            }

            var applicant = await _customerService.GetCustomerByIdAsync(caseDetail.CustomerId);
            var store = await _storeContext.GetCurrentStoreAsync();

            if (ModelState.IsValid)
            {
                var contentType = "";
                var fileName = "";
                var fileBinary = new byte[0];
                var fileExtension = "";

                if (model.CreateByTemplate)
                {
                    var template = await _caseTemplateService.GetCaseTemplateById(model.CaseTemplateId);
                    var templateBody = await _caseTemplateService.MapDataWithVariablesOfCaseTemplate(template, caseDetail);
                    fileBinary = await _pdfService.HtmlToBytesForPDFUsingItextSharp(templateBody, store.Id);
                    contentType = "application/pdf";
                    fileName = template.Name;
                    fileExtension = ".pdf";
                }
                else
                {
                    fileBinary = await _downloadService.GetDownloadBitsAsync(httpPostedFile);
                    contentType = httpPostedFile.ContentType;
                    fileName = httpPostedFile.FileName;

                    fileExtension = _fileProvider.GetFileExtension(fileName);
                    if (!string.IsNullOrEmpty(fileExtension))
                        fileExtension = fileExtension.ToLowerInvariant();
                }

                var download = new Download
                {
                    DownloadGuid = Guid.NewGuid(),
                    UseDownloadUrl = false,
                    DownloadUrl = string.Empty,
                    DownloadBinary = null,
                    ContentType = contentType,
                    //we store filename without extension for downloads
                    Filename = _fileProvider.GetFileNameWithoutExtension(fileName),
                    Extension = fileExtension,
                    IsNew = true
                };
                await _downloadService.SaveCaseDetailDocument(applicant, download.DownloadGuid, fileBinary, contentType, fileExtension);
                await _downloadService.InsertDownloadAsync(download);

                await _caseService.InsertCaseDetailDownload(new CaseDetailDownload
                {
                    CustomerId = caseDetail.CustomerId,
                    CaseDetailId = caseDetail.Id,
                    DownloadId = download.Id,
                    Displayname = model.Displayname,
                    Description = model.Description,
                    Accept = model.Accept,
                    DisplayOrder = model.DisplayOrder,
                    TemplateId = model.CreateByTemplate ? model.CaseTemplateId : 0,
                    DocumentUploadTypeId = (int)DocumentUploadType.AdminUploaded
                });

                await SaveSystemGeneratedNotes(caseDetail.Id, string.Format("Admin created document {0} for Case {1}", model.Displayname, caseDetail.CaseNumberDetail), false);
                await SaveSystemGeneratedNotes(caseDetail.Id, string.Format("Document {0} has been added to your case file, please review", model.Displayname), true);

                ViewBag.RefreshPage = true;
                return View(model);
            }

            //if we got this far, something failed, redisplay form
            await _caseModelFactory.PrepareCaseDetailDocumentModel(model, null);
            return View(model);
        }

        [CheckPermission(StandardPermission.Cases.CASES_CREATE_EDIT_DELETE)]
        public virtual async Task<IActionResult> CaseDetailDocumentEditPopup(int id)
        {
            //try to get a case with the specified id
            var caseDetailDocument = await _caseService.GetCaseDetailDownloadById(id);
            if (caseDetailDocument == null)
                throw new ArgumentException("No case document found with the specified id");

            //prepare model
            var model = new CaseDetailDocumentModel();
            await _caseModelFactory.PrepareCaseDetailDocumentModel(model, caseDetailDocument);
            return View(model);
        }

        [HttpPost]
        [CheckPermission(StandardPermission.Cases.CASES_CREATE_EDIT_DELETE)]
        public virtual async Task<IActionResult> CaseDetailDocumentEditPopup(CaseDetailDocumentModel model)
        {
            //try to get a case with the specified id
            var caseDetailDocument = await _caseService.GetCaseDetailDownloadById(model.Id);
            if (caseDetailDocument == null)
                throw new ArgumentException("No case document found with the specified id");

            //try to get a case with the specified id
            var caseDetail = await _caseService.GetCaseDetailById(model.CaseDetailId);
            if (caseDetail == null)
                ModelState.AddModelError("", "No case found with the specified id");

            var httpPostedFile = Request.Form.Files.FirstOrDefault();

            if (ModelState.IsValid)
            {
                var applicant = await _customerService.GetCustomerByIdAsync(caseDetail.CustomerId);
                var caseDetailDocumentDownload = await _downloadService.GetDownloadByIdAsync(caseDetailDocument.DownloadId);
                if (httpPostedFile != null)
                {
                    var fileBinary = await _downloadService.GetDownloadBitsAsync(httpPostedFile);
                    var contentType = httpPostedFile.ContentType;
                    var fileName = httpPostedFile.FileName;

                    var fileExtension = _fileProvider.GetFileExtension(fileName);
                    if (!string.IsNullOrEmpty(fileExtension))
                        fileExtension = fileExtension.ToLowerInvariant();

                    await _downloadService.SaveCaseDetailDocument(applicant, caseDetailDocumentDownload.DownloadGuid, fileBinary, contentType, fileExtension);

                    caseDetailDocumentDownload.Filename = _fileProvider.GetFileNameWithoutExtension(fileName);
                    caseDetailDocumentDownload.Extension = fileExtension;
                    caseDetailDocumentDownload.ContentType = contentType;
                }

                caseDetailDocument.Displayname = model.Displayname;
                caseDetailDocument.Description = model.Description;
                caseDetailDocument.Accept = model.Accept;
                caseDetailDocument.DisplayOrder = model.DisplayOrder;

                var caseDetailFee = (await _caseService.GetAllCaseDetailFees(caseDetailDownloadId: caseDetailDocument.Id)).FirstOrDefault();
                if (caseDetailFee != null)
                {
                    if (model.Accept)
                        caseDetailFee.CaseFeeStatusId = (int)CaseFeeStatus.Approved;
                    else
                        caseDetailFee.CaseFeeStatusId = (int)CaseFeeStatus.UnderReview;

                    await _caseService.UpdateCaseDetailFee(caseDetailFee);
                }

                await _caseService.UpdateCaseDetailDownload(caseDetailDocument);
                ViewBag.RefreshPage = true;

                return View(model);
            }

            //if we got this far, something failed, redisplay form
            await _caseModelFactory.PrepareCaseDetailDocumentModel(model, caseDetailDocument);
            return View(model);
        }

        [HttpPost]
        [CheckPermission(StandardPermission.Cases.CASES_CREATE_EDIT_DELETE)]
        public virtual async Task<IActionResult> CaseDetailDocumentDelete(int id)
        {
            var caseDetailDocument = await _caseService.GetCaseDetailDownloadById(id);
            if (caseDetailDocument == null)
                return ErrorForKendoGridJson("No document found with the specified id.");

            var currentCustomer = await _workContext.GetCurrentCustomerAsync();

            if (caseDetailDocument.DocumentUploadTypeId == (int)DocumentUploadType.SystemGenerated) // to make the docuSign envelope void if the system generated document deleted
            {
                // check for linked envelope
                var caseDetailDocuSignEnvelope = await _docuSignService.GetEnvelopeByCaseDetailDownloadIdAsync(caseDetailDocument.Id);
                if (caseDetailDocuSignEnvelope != null)
                {
                    if (caseDetailDocuSignEnvelope.EnvelopeStatus != DocuSignEnvelopeStatus.Sent &&
                        caseDetailDocuSignEnvelope.EnvelopeStatus != DocuSignEnvelopeStatus.Delivered)
                        return ErrorForKendoGridJson("Document cannot be deleted as it has an active DocuSign envelope.");

                    var voided = await _docuSignService.VoidEnvelopeAsync(caseDetailDocuSignEnvelope.Id, "Document deleted by administrator");
                    if (!voided)
                        return ErrorForKendoGridJson("Document has an active DocuSign envelope that could not be voided. Please try again.");
                }
            }

            var caseDetailDocumentDownload = await _downloadService.GetDownloadByIdAsync(caseDetailDocument.DownloadId);
            var caseDetailDocumentCus = await _customerService.GetCustomerByIdAsync(caseDetailDocument.CustomerId);

            var filePath = _fileProvider.MapPath(string.Format(NopCasesDefaults.DefaultDocumentFilesPath, caseDetailDocumentCus.CustomerGuid));
            var fileName = caseDetailDocumentDownload.DownloadGuid + caseDetailDocumentDownload.Extension;
            filePath = _fileProvider.Combine(filePath, fileName);

            if (_fileProvider.FileExists(filePath))
                _fileProvider.DeleteFile(filePath);
            await _caseService.DeleteCaseDetailDownload(caseDetailDocument);
            await _downloadService.DeleteDownloadAsync(caseDetailDocumentDownload);

            if (caseDetailDocument.DocumentUploadTypeId == (int)DocumentUploadType.ProofOfFee) // to make the case fee status pending if the proof document deleted
            {
                var caseDetailFee = (await _caseService.GetAllCaseDetailFees(caseDetailDownloadId: caseDetailDocument.Id)).FirstOrDefault();
                if (caseDetailFee != null && caseDetailFee.CaseFeePayTypeId == (int)CaseFeePayType.UploadProof)
                {
                    await _caseService.DeleteCaseDetailFee(caseDetailFee);

                    await _caseService.InsertCaseDetailNote(new CaseDetailNote
                    {
                        CaseDetailId = caseDetailDocument.CaseDetailId,
                        Note = "Case fee proof deleted by admin.",
                        DisplayToCustomer = true,
                        CreatedBy = currentCustomer.Id,
                    });
                }
            }
            else if (caseDetailDocument.DocumentUploadTypeId == (int)DocumentUploadType.SystemGenerated) // to make the docuSign envelope void if the system generated document deleted
            {
                var caseDetailDocuSignEnvelope = await _docuSignService.GetEnvelopeByCaseDetailDownloadIdAsync(caseDetailDocument.Id);
                if (caseDetailDocuSignEnvelope != null)
                {
                    await _docuSignService.DeleteEnvelopeAsync(caseDetailDocuSignEnvelope);
                }
            }
            else if (caseDetailDocument.DocumentUploadTypeId == (int)DocumentUploadType.ProofOfPayment)
            {
                var casePaymentProof = await _caseService.GetCaseDetailPaymentProofByDownloadId(caseDetailDocument.Id);
                if (casePaymentProof != null)
                {
                    casePaymentProof.ApprovedDateUtc = null;
                    casePaymentProof.CasePaymentProofStatusId = (int)CasePaymentProofStatus.Rejected;
                    await _caseService.UpdateCaseDetailPaymentProof(casePaymentProof);
                }
            }

            return new NullJsonResult();
        }

        [CheckPermission(StandardPermission.Cases.CASES_CREATE_EDIT_DELETE)]
        public virtual async Task<IActionResult> DownloadCaseDetailDocumentFile(int id)
        {
            var caseDetailDocument = await _caseService.GetCaseDetailDownloadById(id);
            if (caseDetailDocument == null)
                return Content("No document found with the specified id.");

            var caseDetailDocumentCus = await _customerService.GetCustomerByIdAsync(caseDetailDocument.CustomerId);

            Download download = null;
            var envelop = await _docuSignService.GetEnvelopeByCaseDetailDownloadIdAsync(caseDetailDocument.Id);
            if (envelop != null && envelop.SignedDocumentDownloadId.HasValue && envelop.SignedDocumentDownloadId.Value > 0)
            {
                download = await _downloadService.GetDownloadByIdAsync(envelop.SignedDocumentDownloadId.Value);
            }

            if (download == null)
            {
                download = await _downloadService.GetDownloadByIdAsync(caseDetailDocument.DownloadId);
                if (download == null)
                    return Content("No document found with the specified id.");
            }

            var filePath = _fileProvider.MapPath(string.Format(NopCasesDefaults.DefaultDocumentFilesPath, caseDetailDocumentCus.CustomerGuid));
            var fileName = download.DownloadGuid + download.Extension;
            filePath = _fileProvider.Combine(filePath, fileName);

            if (!_fileProvider.FileExists(filePath))
                return Content("No document found with the specified path.");

            var fileBinary = await _fileProvider.ReadAllBytesAsync(filePath);
            var contentType = !string.IsNullOrWhiteSpace(download.ContentType)
                ? download.ContentType
                : MimeTypes.ApplicationOctetStream;

            var downloadedName = (!string.IsNullOrEmpty(caseDetailDocument.Displayname) ? caseDetailDocument.Displayname : download.Filename)
                + download.Extension;
            return new FileContentResult(fileBinary, contentType)
            {
                FileDownloadName = downloadedName
            };
        }

        [CheckPermission(StandardPermission.Cases.CASES_CREATE_EDIT_DELETE)]
        public virtual async Task<IActionResult> ReGenerateCaseDetailDocument(int id)
        {
            var caseDetailDownload = await _caseService.GetCaseDetailDownloadById(id);
            if (caseDetailDownload == null)
                return Content("No download found with the specified id.");

            var store = await _storeContext.GetCurrentStoreAsync();
            var caseTemplate = await _caseTemplateService.GetCaseTemplateById(caseDetailDownload.TemplateId);
            if (caseTemplate != null)
            {
                var caseDetail = await _caseService.GetCaseDetailById(caseDetailDownload.CaseDetailId);
                var caseDetailDocumentCus = await _customerService.GetCustomerByIdAsync(caseDetailDownload.CustomerId);
                var caseDetailDocumentDownload = await _downloadService.GetDownloadByIdAsync(caseDetailDownload.DownloadId);
                var templateBody = await _caseTemplateService.MapDataWithVariablesOfCaseTemplate(caseTemplate, caseDetail);
                var pdfBytes = await _pdfService.HtmlToBytesForPDFUsingItextSharp(templateBody, store.Id);

                if (pdfBytes.Length > 0)
                {
                    caseDetailDownload.Displayname = caseTemplate.Name;
                    caseDetailDownload.Accept = true;
                    await _downloadService.SaveCaseDetailDocument(caseDetailDocumentCus, caseDetailDocumentDownload.DownloadGuid, pdfBytes, MimeTypes.ApplicationPdf, ".pdf");
                    await _caseService.UpdateCaseDetailDownload(caseDetailDownload);

                    // Send to DocuSign if the template requires signature and auto send enabled
                    if (caseTemplate.IsRequiresSignature && _docuSignSettings.Enabled && _docuSignSettings.AutoSendAfterGeneration)
                    {
                        var existingDocuSignEnevlope = await _docuSignService.GetEnvelopeByCaseDetailDownloadIdAsync(caseDetailDownload.Id);
                        if (existingDocuSignEnevlope != null)
                        {
                            await _docuSignService.DeleteEnvelopeAsync(existingDocuSignEnevlope);
                        }

                        // Send to DocuSign
                        var docuSignEnvelope = await _docuSignService.SendDocumentForSigningAsync(caseDetailDownload,
                            caseDetailDocumentCus,
                            _docuSignSettings.ReturnUrl);
                        if (docuSignEnvelope != null)
                        {
                            await _workflowMessageService.SendDocuSignSigningEmailToCustomerMessage(caseDetailDocumentCus,
                                caseDetail, caseDetailDownload, docuSignEnvelope, (await _workContext.GetWorkingLanguageAsync()).Id);
                        }
                    }
                }
            }

            return Json(true);
        }

        [CheckPermission(StandardPermission.Cases.CASES_CREATE_EDIT_DELETE)]
        public virtual async Task<IActionResult> GenerateCaseDetailDocuments(int id)
        {
            var caseDetail = await _caseService.GetCaseDetailById(id);
            if (caseDetail == null || caseDetail.Deleted)
                return Content("No case found with the specified id.");

            var caseDetailDocumentCus = await _customerService.GetCustomerByIdAsync(caseDetail.CustomerId);
            var caseCollateralTypes = await _caseService.GetCaseDetailCollateralTypesByCaseDetailId(caseDetail.Id);

            //defendant information
            var stateId = 0;
            if (caseDetail.IsMortgageCollateralType(caseCollateralTypes)) // as per client he said we will use mortgage state
            {
                var mortgageDetail = await _caseService.GetMortgageDetailByCaseDetailId(caseDetail.Id);
                if (mortgageDetail != null)
                {
                    stateId = mortgageDetail.StateId;
                }
            }

            var documentTypeIds = caseDetail.GetDocumentTypesByCaseCollateralTypes(caseCollateralTypes);
            var caseTemplates = await _caseTemplateService.GetAllCaseTemplatesForGenerate(stateId: stateId,
                documentTypeIds: documentTypeIds,
                isActive: true);

            var documentUploadType = new List<int>() { (int)DocumentUploadType.SystemGenerated };
            var existingDocuments = await _caseService.GetAllCaseDetailDownloads(caseDetailId: caseDetail.Id, documentTypes: documentUploadType.ToArray());

            foreach (var template in caseTemplates)
            {
                var templateBody = await _caseTemplateService.MapDataWithVariablesOfCaseTemplate(template, caseDetail);
                var pdfBytes = await _pdfService.HtmlToBytesForPDFUsingItextSharp(templateBody, (await _storeContext.GetCurrentStoreAsync()).Id);

                try
                {
                    if (pdfBytes.Length > 0)
                    {
                        var caseDetailDownload = existingDocuments.Where(x => x.TemplateId == template.Id).FirstOrDefault();
                        if (caseDetailDownload != null)
                        {
                            var download = await _downloadService.GetDownloadByIdAsync(caseDetailDownload.DownloadId);
                            caseDetailDownload.Displayname = template.Name;
                            await _downloadService.SaveCaseDetailDocument(caseDetailDocumentCus, download.DownloadGuid, pdfBytes, MimeTypes.ApplicationPdf, ".pdf");

                            await _caseService.UpdateCaseDetailDownload(caseDetailDownload);
                        }
                        else
                        {
                            var model = new CaseDetailDocumentModel()
                            {
                                Displayname = template.Name,
                                Accept = true,
                                TemplateId = template.Id,
                                DocumentUploadTypeId = (int)DocumentUploadType.SystemGenerated
                            };

                            caseDetailDownload = await SaveCaseDetailDocument(caseDetailDocumentCus, caseDetail, model,
                                pdfBytes, "application/pdf", template.Name, ".pdf");

                            if (caseDetailDownload != null && template.IsRequiresSignature && _docuSignSettings.Enabled && _docuSignSettings.AutoSendAfterGeneration)
                            {
                                // Send to DocuSign
                                var docuSignEnvelope = await _docuSignService.SendDocumentForSigningAsync(caseDetailDownload,
                                    caseDetailDocumentCus,
                                    _docuSignSettings.ReturnUrl);

                                if (docuSignEnvelope != null)
                                {
                                    await _workflowMessageService.SendDocuSignSigningEmailToCustomerMessage(caseDetailDocumentCus,
                                        caseDetail, caseDetailDownload, docuSignEnvelope, (await _workContext.GetWorkingLanguageAsync()).Id);
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    await _logger.ErrorAsync($"Exception occurred during PDF generation for case detail id: {caseDetail.Id}, template id: {template.Id}", ex);
                }
            }

            return Json(new { Result = true });
        }

        #endregion

        #region DocuSign

        //[HttpPost]
        [CheckPermission(StandardPermission.Cases.CASES_CREATE_EDIT_DELETE)]
        public virtual async Task<IActionResult> SendToDocuSign(int caseDetailDownloadId)
        {
            try
            {
                var caseDetailDownload = await _caseService.GetCaseDetailDownloadById(caseDetailDownloadId);
                if (caseDetailDownload == null)
                    return Json(new { success = false, message = "No document found with the specified id." });

                if (!_docuSignSettings.Enabled)
                {
                    return Json(new { success = false, message = await _localizationService.GetResourceAsync("Admin.Cases.DocuSign.NotEnabled") });
                }

                var customer = await _customerService.GetCustomerByIdAsync(caseDetailDownload.CustomerId);
                if (string.IsNullOrEmpty(customer.Email))
                {
                    return Json(new { success = false, message = await _localizationService.GetResourceAsync("Admin.Cases.DocuSign.EmailRequired") });
                }

                // Send to DocuSign
                var envelope = await _docuSignService.SendDocumentForSigningAsync(caseDetailDownload,
                    customer,
                    _docuSignSettings.ReturnUrl);

                _notificationService.SuccessNotification(
                    await _localizationService.GetResourceAsync("Admin.Cases.DocuSign.SentSuccessfully"));

                await _logger.InformationAsync($"Document sent to DocuSign. CaseDetailDownloadId: {caseDetailDownloadId}, EnvelopeId: {envelope.EnvelopeId}");

                return Json(new
                {
                    success = true,
                    message = "Document sent for signing successfully",
                    envelopeId = envelope.EnvelopeId,
                    status = envelope.EnvelopeStatus.ToString()
                });
            }
            catch (Exception ex)
            {
                await _logger.ErrorAsync($"Error sending document to DocuSign: {ex.Message}", ex);

                _notificationService.ErrorNotification(
                    await _localizationService.GetResourceAsync("Admin.Cases.DocuSign.SendFailed"));

                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpGet]
        [CheckPermission(StandardPermission.Cases.CASES_CREATE_EDIT_DELETE)]
        public virtual async Task<IActionResult> GetDocuSignStatus(int caseDetailDownloadId)
        {
            try
            {
                var envelope = await _docuSignService.GetEnvelopeByCaseDetailDownloadIdAsync(caseDetailDownloadId);

                if (envelope == null)
                {
                    return Json(new
                    {
                        success = true,
                        hasEnvelope = false,
                        status = "Not Sent"
                    });
                }

                return Json(new
                {
                    success = true,
                    hasEnvelope = true,
                    envelopeId = envelope.EnvelopeId,
                    status = envelope.EnvelopeStatus.ToString(),
                    sentDate = envelope.SentDateUtc?.ToString("g"),
                    deliveredDate = envelope.DeliveredDateUtc?.ToString("g"),
                    signedDate = envelope.SignedDateUtc?.ToString("g"),
                    completedDate = envelope.CompletedDateUtc?.ToString("g"),
                    hasSignedDocument = envelope.SignedDocumentDownloadId.HasValue
                });
            }
            catch (Exception ex)
            {
                await _logger.ErrorAsync($"Error getting DocuSign status: {ex.Message}", ex);
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        [CheckPermission(StandardPermission.Cases.CASES_CREATE_EDIT_DELETE)]
        public virtual async Task<IActionResult> RefreshDocuSignStatus(int envelopeId)
        {
            try
            {
                var envelope = await _docuSignService.UpdateEnvelopeStatusAsync(envelopeId);

                _notificationService.SuccessNotification(
                    await _localizationService.GetResourceAsync("Admin.Cases.DocuSign.StatusRefreshed"));

                return Json(new
                {
                    success = true,
                    status = envelope.EnvelopeStatus.ToString(),
                    completedDate = envelope.CompletedDateUtc?.ToString("g"),
                    hasSignedDocument = envelope.SignedDocumentDownloadId.HasValue
                });
            }
            catch (Exception ex)
            {
                await _logger.ErrorAsync($"Error refreshing DocuSign status: {ex.Message}", ex);
                _notificationService.ErrorNotification(ex.Message);
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        [CheckPermission(StandardPermission.Cases.CASES_CREATE_EDIT_DELETE)]
        public virtual async Task<IActionResult> ResendDocuSign(int envelopeId)
        {
            try
            {
                await _docuSignService.ResendEnvelopeAsync(envelopeId);

                _notificationService.SuccessNotification(
                    await _localizationService.GetResourceAsync("Admin.Cases.DocuSign.ResentSuccessfully"));

                return Json(new { success = true, message = "Envelope resent successfully" });
            }
            catch (Exception ex)
            {
                await _logger.ErrorAsync($"Error resending DocuSign envelope: {ex.Message}", ex);
                _notificationService.ErrorNotification(ex.Message);
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        [CheckPermission(StandardPermission.Cases.CASES_CREATE_EDIT_DELETE)]
        public virtual async Task<IActionResult> VoidDocuSign(int envelopeId, string reason)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(reason))
                    reason = "Voided by administrator";

                await _docuSignService.VoidEnvelopeAsync(envelopeId, reason);

                _notificationService.SuccessNotification(
                    await _localizationService.GetResourceAsync("Admin.Cases.DocuSign.VoidedSuccessfully"));

                return Json(new { success = true, message = "Envelope voided successfully" });
            }
            catch (Exception ex)
            {
                await _logger.ErrorAsync($"Error voiding DocuSign envelope: {ex.Message}", ex);
                _notificationService.ErrorNotification(ex.Message);
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpGet]
        public virtual async Task<IActionResult> DownloadSignedDocument(int envelopeId)
        {
            try
            {
                var envelope = await _docuSignService.GetEnvelopeByIdAsync(envelopeId);

                if (envelope == null)
                {
                    _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Admin.Cases.DocuSign.NotFound"));
                    return RedirectToAction("Index");
                }

                if (!envelope.SignedDocumentDownloadId.HasValue)
                {
                    // Try to download if completed but not yet downloaded
                    if (envelope.EnvelopeStatus == DocuSignEnvelopeStatus.Completed)
                    {
                        await _docuSignService.DownloadSignedDocumentAsync(envelope);
                        envelope = await _docuSignService.GetEnvelopeByIdAsync(envelopeId);
                    }
                    else
                    {
                        _notificationService.WarningNotification(
                            await _localizationService.GetResourceAsync("Admin.Cases.DocuSign.NotYetSigned"));
                        return RedirectToAction("Index");
                    }
                }

                // Redirect to download action with the signed document ID
                return RedirectToAction("GetFileUpload", "Download",
                    new { downloadId = envelope.SignedDocumentDownloadId.Value });
            }
            catch (Exception ex)
            {
                await _logger.ErrorAsync($"Error downloading signed document: {ex.Message}", ex);
                _notificationService.ErrorNotification(ex.Message);
                return RedirectToAction("Index");
            }
        }

        #endregion

        #endregion
    }
}