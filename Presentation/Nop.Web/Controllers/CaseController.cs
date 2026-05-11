using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Nop.Core;
using Nop.Core.Domain.Cases;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Media;
using Nop.Core.Domain.Payments;
using Nop.Core.Infrastructure;
using Nop.Services.Cases;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Media;
using Nop.Services.Messages;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Services.Security;
using Nop.Web.Extensions;
using Nop.Web.Factories;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc;
using Nop.Web.Models.Cases;
using ILogger = Nop.Services.Logging.ILogger;

namespace Nop.Web.Controllers
{
    [AutoValidateAntiforgeryToken]
    public class CaseController : BasePublicController
    {
        private readonly IWorkContext _workContext;
        private readonly ICaseModelFactory _caseModelFactory;
        private readonly ICaseService _caseService;
        private readonly ICaseTemplateService _caseTemplateService;
        private readonly ICustomerService _customerService;
        private readonly CustomerSettings _customerSettings;
        private readonly IStoreContext _storeContext;
        private readonly ICustomerRegistrationService _customerRegistrationService;
        private readonly IGenericAttributeService _genericAttributeService;
        private readonly IWorkflowMessageService _workflowMessageService;
        private readonly ILocalizationService _localizationService;
        private readonly IPaymentService _paymentService;
        private readonly INopFileProvider _fileProvider;
        private readonly IDownloadService _downloadService;
        private readonly IPdfService _pdfService;
        private readonly IAddressService _addressService;
        private readonly IWebHelper _webHelper;
        private readonly CaseSettings _caseSettings;
        private readonly IPriceFormatter _priceFormatter;
        private readonly ILogger _logger;
        private readonly IPaymentPluginManager _paymentPluginManager;
        private readonly INotificationService _notificationService;
        private readonly IDocuSignService _docuSignService;
        private readonly DocuSignSettings _docuSignSettings;
        private readonly IUrlService _urlService;

        public CaseController(IWorkContext workContext,
            ICaseModelFactory caseModelFactory,
            ICaseService caseService,
            ICaseTemplateService caseTemplateService,
            CustomerSettings customerSettings,
            IStoreContext storeContext,
            ICustomerRegistrationService customerRegistrationService,
            IGenericAttributeService genericAttributeService,
            IWorkflowMessageService workflowMessageService,
            ICustomerService customerService,
            ILocalizationService localizationService,
            IPaymentService paymentService,
            INopFileProvider fileProvider,
            IDownloadService downloadService,
            IPdfService pdfService,
            IAddressService addressService,
            IWebHelper webHelper,
            CaseSettings caseSettings,
            IPriceFormatter priceFormatter,
            ILogger logger,
            IPaymentPluginManager paymentPluginManager,
            INotificationService notificationService,
            IDocuSignService docuSignService,
            DocuSignSettings docuSignSettings,
            IUrlService urlService)
        {
            _workContext = workContext;
            _caseModelFactory = caseModelFactory;
            _caseService = caseService;
            _caseTemplateService = caseTemplateService;
            _customerSettings = customerSettings;
            _storeContext = storeContext;
            _customerRegistrationService = customerRegistrationService;
            _genericAttributeService = genericAttributeService;
            _workflowMessageService = workflowMessageService;
            _customerService = customerService;
            _localizationService = localizationService;
            _paymentService = paymentService;
            _fileProvider = fileProvider;
            _downloadService = downloadService;
            _pdfService = pdfService;
            _addressService = addressService;
            _webHelper = webHelper;
            _caseSettings = caseSettings;
            _priceFormatter = priceFormatter;
            _logger = logger;
            _paymentPluginManager = paymentPluginManager;
            _notificationService = notificationService;
            _docuSignService = docuSignService;
            _docuSignSettings = docuSignSettings;
            _urlService = urlService;
        }

        #region Utilities

        protected virtual async Task<IActionResult> RedirectByCaseStepAsync(CaseDetail caseDetail, bool fromCaseDetailEdit = false)
        {
            if (caseDetail == null)
                throw new ArgumentNullException(nameof(caseDetail));

            var caseDetailId = caseDetail.Id;

            if (caseDetail.CaseStepId <= 0)
                return RedirectToRoute("CaseDetailAdd", new { caseDetailId });

            switch ((CaseStep)caseDetail.CaseStepId)
            {
                case CaseStep.CaseNumber:
                    return RedirectToRoute("CaseDefendentInfo", new { caseDetailId });

                case CaseStep.DefendentInfo:
                    return RedirectToRoute("CaseBailBondInfo", new { caseDetailId });

                case CaseStep.BailBondInfo:
                    {
                        var caseCollateralTypes = await _caseService.GetCaseDetailCollateralTypesByCaseDetailId(caseDetailId);
                        if (caseDetail.IsMortgageCollateralType(caseCollateralTypes))
                            return RedirectToRoute("CaseMortgageInfo", new { caseDetailId });

                        return RedirectToRoute("CaseDocumentSigning", new { caseDetailId });
                    }

                case CaseStep.MortgageInfo:
                    return RedirectToRoute("CaseDocumentSigning", new { caseDetailId });

                case CaseStep.DocumentSigning:
                    {
                        var allSigned = await _caseModelFactory.AllRequiredDocumentsSignedAsync(caseDetailId);
                        if (allSigned)
                            return RedirectToRoute("CaseFeeInfo", new { caseDetailId });

                        return RedirectToRoute("CaseDocumentSigning", new { caseDetailId });
                    }

                case CaseStep.Payment:
                    {
                        var allFees = await _caseService.GetAllCaseDetailFees(caseDetailId: caseDetailId);

                        var feeSubmitted = allFees.Any(f =>
                            f.CaseFeeStatusId == (int)CaseFeeStatus.UnderReview ||
                            f.CaseFeeStatusId == (int)CaseFeeStatus.Paid);

                        if (!feeSubmitted)
                            return RedirectToRoute("CaseFeeInfo", new { caseDetailId });

                        // For CashBond/PaymentPlan: full amount (fee + bail) must be submitted via fee
                        var caseCollateralTypes = await _caseService
                            .GetCaseDetailCollateralTypesByCaseDetailId(caseDetailId);

                        if (caseDetail.IsCashBondOrPaymentPlanOnly(caseCollateralTypes))
                        {
                            var paymentOverview = await _caseService.GetCaseDetailPaymentOverview(caseDetailId);
                            var paidBailAmount = paymentOverview?.TotalProofAmount ?? 0;
                            var remainingBailAmount = Math.Max(0, caseDetail.BailAmount - paidBailAmount);

                            var requiredPercentage = await _caseService.CaseServiceFeePercentage(caseDetail);
                            var totalRequiredServiceFee = CommonHelper.CalculateByPercentage(caseDetail.BailAmount, requiredPercentage);
                            var totalPaidServiceFee = allFees.GetPaidServiceFeeAmount();
                            var remainingServiceFee = Math.Max(0, totalRequiredServiceFee - totalPaidServiceFee);

                            if (remainingServiceFee > 0 || remainingBailAmount > 0)
                                return RedirectToRoute("CaseFeeInfo", new { caseDetailId });
                        }

                        if (fromCaseDetailEdit)
                            return new EmptyResult();

                        return RedirectToRoute("CaseDetailEdit", new { caseDetailId });
                    }

                default:
                    if (fromCaseDetailEdit)
                        return new EmptyResult();

                    return RedirectToRoute("CaseDetailEdit", new { caseDetailId });
            }
        }

        protected virtual async Task SaveContactPersonCaseMappings(ContactPerson contactPerson, ContactInformationModel model)
        {
            var existingContactPersonCases = await _caseService.GetAllContactPersonCases(contactPerson.Id);
            var contactPersonCustomer = await _customerService.GetCustomerByIdAsync(contactPerson.CustomerId);

            //delete categories
            foreach (var existingContactPersonCase in existingContactPersonCases)
                if (!model.SelectedCaseIds.Contains(existingContactPersonCase.CaseId))
                    await _caseService.DeleteContactPersonCase(existingContactPersonCase);

            //add categories
            foreach (var caseId in model.SelectedCaseIds)
            {
                var existing = existingContactPersonCases.Where(x => x.CaseId == caseId && x.ContactPersonId == contactPerson.Id).FirstOrDefault();
                if (existing == null)
                {
                    var caseDetail = await _caseService.GetCaseDetailById(caseId);
                    if (caseDetail != null && !caseDetail.Deleted)
                    {
                        await _caseService.InsertContactPersonCase(new ContactPersonCase
                        {
                            CaseId = caseId,
                            ContactPersonId = contactPerson.Id,
                            ContactPersonStatusId = (int)ContactPersonStatus.Pending
                        });

                        var fullName = await _customerService.GetCustomerFullNameAsync(contactPersonCustomer);
                        //add a note
                        await _caseService.InsertCaseDetailNote(new CaseDetailNote
                        {
                            CaseDetailId = caseId,
                            Note = fullName + " " + contactPersonCustomer.Email + " has been invited to case file " + caseDetail.CaseNumber + ".",
                            SystemGenerated = true,
                            DisplayToCustomer = true
                        });
                    }
                }
            }
        }

        protected virtual async Task<CaseDetailDownload> SaveCaseDetailDownload(CaseDetail caseDetail, CaseDetailDocumentModel model, byte[] fileBinary, string contentType,
            string fileName, string fileExtension)
        {
            var currentCustomer = await _workContext.GetCurrentCustomerAsync();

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
            await _downloadService.SaveCaseDetailDocument(currentCustomer, download.DownloadGuid, fileBinary, contentType, fileExtension);
            await _downloadService.InsertDownloadAsync(download);

            var caseDetailDownload = new CaseDetailDownload
            {
                CustomerId = (await _workContext.GetCurrentCustomerAsync()).Id,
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

        protected virtual Address PrepareDefendantAddress(DefendantInformationModel model)
        {
            var address = new Address()
            {
                FirstName = model.FirstName,
                LastName = model.LastName,
                Email = model.Email,
                PhoneNumber = model.Phone,
                CountryId = model.CountryId,
                StateProvinceId = model.StateProvinceId,
                City = model.City,
                Address1 = model.StreetAddress,
                ZipPostalCode = model.ZipPostalCode,
            };

            //some validation
            if (address.CountryId == 0)
                address.CountryId = null;
            if (address.StateProvinceId == 0)
                address.StateProvinceId = null;

            return address;
        }

        protected virtual async Task SaveCollateralTypeMappings(CaseDetail caseDetail, CaseDetailBailBondModel model)
        {
            var existingCollateralTypes = await _caseService
                .GetCaseDetailCollateralTypesByCaseDetailId(caseDetail.Id);

            var allFees = await _caseService.GetAllCaseDetailFees(caseDetailId: caseDetail.Id);
            var hasPaidFee = allFees.Any(f => f.CaseFeeStatusId == (int)CaseFeeStatus.Paid);

            if (!hasPaidFee)
            {
                foreach (var existingCollateralType in existingCollateralTypes)
                    if (!model.SelectedCollateralTypeIds.Contains(existingCollateralType.CollateralTypeId))
                        await _caseService.DeleteCaseDetailCollateralType(existingCollateralType);
            }

            foreach (var collateralTypeId in model.SelectedCollateralTypeIds)
            {
                if (_caseService.FindCaseDetailCollateralType(existingCollateralTypes, caseDetail.Id, collateralTypeId) == null)
                {
                    await _caseService.InsertCaseDetailCollateralType(new CaseDetailCollateralType
                    {
                        CaseDetailId = caseDetail.Id,
                        CollateralTypeId = collateralTypeId
                    });
                }
            }
        }

        protected virtual async Task GenerateCaseDetailDocumentsByTemplates(CaseDetail caseDetail)
        {
            var currentCustomer = await _workContext.GetCurrentCustomerAsync();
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
                            await _downloadService.SaveCaseDetailDocument(currentCustomer, download.DownloadGuid, pdfBytes, "application/pdf", ".pdf");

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

                            caseDetailDownload = await SaveCaseDetailDownload(caseDetail, model, pdfBytes, "application/pdf", template.Name, ".pdf");

                            if (caseDetailDownload != null && template.IsRequiresSignature && _docuSignSettings.Enabled && _docuSignSettings.AutoSendAfterGeneration)
                            {
                                // Send to DocuSign
                                var docuSignEnvelope = await _docuSignService.SendDocumentForSigningAsync(caseDetailDownload,
                                    currentCustomer,
                                    _docuSignSettings.ReturnUrl);
                                if (docuSignEnvelope != null)
                                {
                                    await _workflowMessageService.SendDocuSignSigningEmailToCustomerMessage(currentCustomer,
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
        }

        #endregion

        #region Case Detail

        public virtual async Task<IActionResult> CaseDetails()
        {
            var customer = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(customer))
                return Challenge();

            var searchModel = new CaseDetailSearchModel();
            searchModel.SetGridPageSize();
            return View(searchModel);
        }

        [HttpPost]
        public virtual async Task<IActionResult> CaseDetailsList(CaseDetailSearchModel searchModel)
        {
            var customer = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(customer))
                return Challenge();

            var model = await _caseModelFactory.PrepareCaseDetailListModel(searchModel);
            return Json(model);
        }

        public virtual async Task<IActionResult> CaseDetailAdd(int caseDetailId = 0)
        {
            var applicant = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(applicant))
                return Challenge();

            var model = new CaseDetailAddModel();
            //find case detail (ensure that it belongs to the current customer)
            var caseDetail = await _caseService.GetCaseDetailById(caseDetailId);
            if (caseDetail != null && !caseDetail.Deleted && applicant.Id == caseDetail.CustomerId)
            {
                await _caseModelFactory.PrepareCaseDetailAddModel(model, caseDetail: caseDetail);
            }
            else
            {
                await _caseModelFactory.PrepareCaseDetailAddModel(model, caseDetail: null);
            }
            model.CaseStepId = (int)CaseStep.CaseNumber;

            return View(model);
        }

        [HttpPost]
        public virtual async Task<IActionResult> CaseDetailAdd(CaseDetailAddModel model, IFormCollection formCollection, int caseDetailId = 0)
        {
            var applicant = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(applicant))
                return Challenge();

            model.AlreadyExist = false;

            var existCaseDetail = await _caseService.GetCaseDetailByCaseNumber(model.CaseNumberDetail);
            if (existCaseDetail != null && !existCaseDetail.Deleted)
            {
                if (model.Id == 0 || existCaseDetail.Id != model.Id)
                {
                    if (existCaseDetail.CustomerId == applicant.Id)
                    {
                        return RedirectToRoute("CaseDetailEdit", new { caseDetailId = existCaseDetail.Id });
                    }

                    model.AlreadyExist = true;
                    model.ExistingCaseDetailId = existCaseDetail.Id;

                    ModelState.AddModelError("", await _localizationService.GetResourceAsync("CaseDetail.Fields.CaseNumberDetail.AlreadyExist"));
                }
            }

            var caseDetail = new CaseDetail();
            if (model.Id > 0)
            {
                caseDetail = await _caseService.GetCaseDetailById(model.Id);
                if (caseDetail == null || caseDetail.Deleted)
                {
                    return RedirectToRoute("CaseDetails");
                }
            }

            if (ModelState.IsValid && ModelState.ErrorCount == 0)
            {
                if (!await _customerService.IsApplicantAsync(applicant))
                {
                    //add to 'applicant' role also
                    var applicantsRole = await _customerService.GetCustomerRoleBySystemNameAsync(NopCustomerDefaults.ApplicantsRoleName);
                    if (applicantsRole != null)
                    {
                        await _customerService.AddCustomerRoleMappingAsync(new CustomerCustomerRoleMapping { CustomerId = applicant.Id, CustomerRoleId = applicantsRole.Id });
                    }
                }

                if (model.Id > 0)
                {
                    caseDetail.CaseNumberDetail = model.CaseNumberDetail;
                    caseDetail.CaseNumber = model.CaseNumberDetail.Replace("-", "");
                    await _caseService.UpdateCaseDetail(caseDetail);
                }
                else
                {
                    caseDetail = new CaseDetail()
                    {
                        CaseStepId = (int)CaseStep.CaseNumber,
                        CustomerId = applicant.Id,
                        CaseNumberDetail = model.CaseNumberDetail,
                        CaseNumber = model.CaseNumberDetail.Replace("-", ""),
                        CaseStatusId = (int)CaseStatus.Opened
                    };

                    await _caseService.InsertCaseDetail(caseDetail);
                }

                //email validation message
                //_genericAttributeService.SaveAttribute(defendantCustomer, NopCustomerDefaults.AccountActivationTokenAttribute, Guid.NewGuid().ToString());
                //_workflowMessageService.SendCustomerEmailValidationMessage(defendantCustomer, _workContext.WorkingLanguage.Id);
                //_genericAttributeService.SaveAttribute(defendantCustomer, NopCustomerDefaults.AccountActivationEmailDateAttribute, DateTime.UtcNow);
                return RedirectToRoute("CaseDefendentInfo", new { caseDetailId = caseDetail.Id });
            }

            //If we got this far, something failed, redisplay form
            await _caseModelFactory.PrepareCaseDetailAddModel(model, caseDetail: null);

            return View(model);
        }

        public virtual async Task<IActionResult> CaseDetailJoin(int caseDetailId)
        {
            var currentCustomer = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(currentCustomer))
                return Challenge();

            //find case detail (ensure that it belongs to the current customer)
            var caseDetail = await _caseService.GetCaseDetailById(caseDetailId);
            if (caseDetail == null || caseDetail.Deleted)
                return RedirectToRoute("CaseDetails");

            if (caseDetail.CustomerId == currentCustomer.Id)
            {
                return RedirectToRoute("CaseDetailEdit", new { caseDetailId = caseDetail.Id });
            }

            var contactPerson = new ContactPerson()
            {
                CustomerId = currentCustomer.Id, // set current customer as contact person
                ApplicantId = caseDetail.CustomerId, // set case owner as applicant
            };
            await _caseService.InsertContactPerson(contactPerson);

            await _caseService.InsertContactPersonCase(new ContactPersonCase
            {
                CaseId = caseDetail.Id,
                ContactPersonId = contactPerson.Id,
                ContactPersonStatusId = (int)ContactPersonStatus.Pending
            });

            currentCustomer.IsContactPersonAccount = true;
            await _customerService.UpdateCustomerAsync(currentCustomer);

            var fullName = await _customerService.GetCustomerFullNameAsync(currentCustomer);
            //add a note
            await _caseService.InsertCaseDetailNote(new CaseDetailNote
            {
                CaseDetailId = caseDetail.Id,
                Note = fullName + " " + currentCustomer.Email + " joined the case file " + caseDetail.CaseNumber + ".",
                SystemGenerated = true,
                DisplayToCustomer = true
            });

            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("CaseDetail.Fields.CaseNumberDetail.JoinSuccess"));

            return RedirectToRoute("CaseDetailEdit", new { caseDetailId });
        }

        public virtual async Task<IActionResult> CaseDefendentInfo(int caseDetailId)
        {
            var applicant = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(applicant))
                return Challenge();

            //find case detail (ensure that it belongs to the current customer)
            var caseDetail = await _caseService.GetCaseDetailById(caseDetailId);
            if (caseDetail == null || caseDetail.Deleted || applicant.Id != caseDetail.CustomerId)
                //address is not found
                return RedirectToRoute("CaseDetails");

            var model = new DefendantInformationModel();
            await _caseModelFactory.PrepareDefendantInformationModel(model, caseDetail: caseDetail);
            model.CaseStepId = (int)CaseStep.DefendentInfo;

            return View(model);
        }

        [HttpPost]
        public virtual async Task<IActionResult> CaseDefendentInfo(int caseDetailId, DefendantInformationModel model, IFormCollection formCollection)
        {
            var applicant = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(applicant))
                return Challenge();

            //find case detail (ensure that it belongs to the current customer)
            var caseDetail = await _caseService.GetCaseDetailById(model.CaseDetailId);
            if (caseDetail == null || caseDetail.Deleted || applicant.Id != caseDetail.CustomerId)
                //address is not found
                return RedirectToRoute("CaseDetails");

            if (string.IsNullOrEmpty(model.Email))
            {
                Uri url = new Uri(_webHelper.GetStoreLocation());
                var host = url.Host.Contains('.') ? url.Host : url.Host + ".info";
                if (host.StartsWith("www."))
                    host = host.Substring(4);

                model.Email = caseDetail.CaseNumber + "@" + host;
            }

            if (ModelState.IsValid)
            {
                Customer defendantCustomer = null;
                var defendantInfo = await _caseService.GetDefendantInformationByCaseDetailId(caseDetail.Id);
                if (defendantInfo != null)
                {
                    defendantInfo.DetnetionCenter = model.DetnetionCenter;
                    defendantInfo.BirthCountryId = model.BirthCountryId;
                    await _caseService.UpdateDefendantInformation(defendantInfo);

                    defendantCustomer = await _customerService.GetCustomerByIdAsync(defendantInfo.CustomerId);
                }

                if (defendantCustomer == null)
                {
                    defendantCustomer = await _customerService.GetCustomerByEmailAsync(model.Email);
                }


                if (defendantCustomer != null)
                {
                    defendantCustomer.FirstName = model.FirstName;
                    defendantCustomer.LastName = model.LastName;
                    defendantCustomer.Phone = model.Phone;
                    defendantCustomer.StreetAddress = model.StreetAddress;
                    defendantCustomer.CountryId = model.CountryId;
                    defendantCustomer.StateProvinceId = model.StateProvinceId;
                    defendantCustomer.City = model.City;
                    defendantCustomer.DateOfBirth = model.ParseDateOfBirth();
                    defendantCustomer.ZipPostalCode = model.ZipPostalCode;
                    //change email
                    var requireValidation = _customerSettings.UserRegistrationType == UserRegistrationType.EmailValidation;
                    await _customerRegistrationService.SetEmailAsync(defendantCustomer, model.Email.Trim(), requireValidation);

                    var defendantsRole = await _customerService.GetCustomerRoleBySystemNameAsync(NopCustomerDefaults.DefendantsRoleName);
                    if (!await _customerService.IsInCustomerRoleAsync(defendantCustomer, NopCustomerDefaults.DefendantsRoleName))
                    {
                        await _customerService.AddCustomerRoleMappingAsync(new CustomerCustomerRoleMapping { CustomerId = defendantCustomer.Id, CustomerRoleId = defendantsRole.Id });
                    }

                    //try to find an address with the same values (don't duplicate records)
                    var addresses = await _customerService.GetAddressesByCustomerIdAsync(defendantCustomer.Id);

                    var address = PrepareDefendantAddress(model);
                    var existAddress = _addressService.FindAddress(addresses.ToList(),
                        address.FirstName, address.LastName, address.PhoneNumber,
                        address.Email, "", "", address.Address1, "", address.City,
                        "", address.StateProvinceId, address.ZipPostalCode,
                        address.CountryId, null);

                    if (existAddress == null)
                    {
                        await _addressService.InsertAddressAsync(address);

                        await _customerService.InsertCustomerAddressAsync(defendantCustomer, address);
                    }

                    // saving other phone numbers of defendantInfo
                    var otherPhoneIds = CommonHelper.ConvertToString(formCollection["OtherPhoneId"]).Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(id => CommonHelper.ConvertToInteger(id))
                        .Where(id => id > 0)
                        .ToList();

                    var otherPhoneNumbers = CommonHelper.ConvertToString(formCollection["OtherPhone"]).Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(p => p.Trim())
                        .Where(p => !string.IsNullOrEmpty(p))
                        .ToList();

                    if (otherPhoneNumbers.Any())
                    {
                        var existingPhones = (await _customerService.GetCustomerPhoneNmuberByCustomerId(defendantCustomer.Id)).ToList();
                        var existingPhoneMap = existingPhones.ToDictionary(p => p.Id);

                        // Delete removed phone numbers
                        foreach (var phone in existingPhones)
                        {
                            if (!otherPhoneIds.Contains(phone.Id))
                                await _customerService.DeleteCustomerPhoneNmuber(phone);
                        }

                        // Update existing / insert new
                        for (int i = 0; i < otherPhoneNumbers.Count; i++)
                        {
                            var phoneValue = otherPhoneNumbers[i];

                            if (i < otherPhoneIds.Count &&
                                existingPhoneMap.TryGetValue(otherPhoneIds[i], out var existingPhone))
                            {
                                existingPhone.PhoneNumber = phoneValue;
                                await _customerService.UpdateCustomerPhoneNmuber(existingPhone);
                            }
                            else
                            {
                                await _customerService.InsertCustomerPhoneNmuber(new CustomerPhoneNmuber
                                {
                                    CustomerId = defendantCustomer.Id,
                                    PhoneNumber = phoneValue
                                });
                            }
                        }
                    }

                    // saving case step
                    caseDetail.CaseStepId = (int)CaseStep.DefendentInfo;
                    await _caseService.UpdateCaseDetail(caseDetail);
                }
                else
                {
                    defendantCustomer = await _customerService.InsertGuestCustomerAsync();

                    bool isApproved = false;
                    var registrationRequest = new CustomerRegistrationRequest(defendantCustomer,
                        model.Email,
                        _customerSettings.UsernamesEnabled ? model.Email : model.Email,
                        model.FirstName,
                        _customerSettings.DefaultPasswordFormat,
                        (await _storeContext.GetCurrentStoreAsync()).Id,
                        isApproved);
                    var registrationResult = await _customerRegistrationService.RegisterCustomerAsync(registrationRequest);
                    if (registrationResult.Success)
                    {
                        defendantCustomer.FirstName = model.FirstName;
                        defendantCustomer.LastName = model.LastName;
                        defendantCustomer.Phone = model.Phone;
                        defendantCustomer.CountryId = model.CountryId;
                        defendantCustomer.StateProvinceId = model.StateProvinceId;
                        defendantCustomer.City = model.City;
                        defendantCustomer.StreetAddress = model.StreetAddress;
                        defendantCustomer.ZipPostalCode = model.ZipPostalCode;
                        defendantCustomer.DateOfBirth = model.ParseDateOfBirth();

                        var address = PrepareDefendantAddress(model);
                        await _addressService.InsertAddressAsync(address);
                        await _customerService.InsertCustomerAddressAsync(defendantCustomer, address);

                        defendantCustomer.BillingAddressId = address.Id;
                        defendantCustomer.ShippingAddressId = address.Id;
                        await _customerService.UpdateCustomerAsync(defendantCustomer);

                        var defendantsRole = await _customerService.GetCustomerRoleBySystemNameAsync(NopCustomerDefaults.DefendantsRoleName);
                        if (!await _customerService.IsInCustomerRoleAsync(defendantCustomer, NopCustomerDefaults.DefendantsRoleName))
                        {
                            await _customerService.AddCustomerRoleMappingAsync(new CustomerCustomerRoleMapping { CustomerId = defendantCustomer.Id, CustomerRoleId = defendantsRole.Id });
                        }

                        // record for defendent information
                        var defendantInformation = new DefendantInformation()
                        {
                            CustomerId = defendantCustomer.Id,
                            DetnetionCenter = model.DetnetionCenter,
                            BirthCountryId = model.BirthCountryId
                        };
                        await _caseService.InsertDefendantInformation(defendantInformation);

                        //saving other phone numbers of defendant
                        var otherPhoneNumbers = formCollection["OtherPhone"];
                        if (!string.IsNullOrEmpty(otherPhoneNumbers))
                        {
                            foreach (var phone in otherPhoneNumbers.ToString().Split(','))
                            {
                                if (!string.IsNullOrEmpty(phone.Trim()))
                                {
                                    await _customerService.InsertCustomerPhoneNmuber(new CustomerPhoneNmuber()
                                    {
                                        CustomerId = defendantCustomer.Id,
                                        PhoneNumber = phone.Trim()
                                    });
                                }
                            }
                        }

                        // record for assigned case to defendent
                        var defendantCase = new DefendantCase()
                        {
                            DefendantId = defendantCustomer.Id,
                            CaseDetailId = caseDetail.Id,
                        };
                        await _caseService.InsertDefendantCase(defendantCase);

                        // saving case step
                        caseDetail.CaseStepId = (int)CaseStep.DefendentInfo;
                        await _caseService.UpdateCaseDetail(caseDetail);
                    }
                    else
                    {
                        //errors
                        foreach (var error in registrationResult.Errors)
                            ModelState.AddModelError("", error);
                    }
                }

                //email validation message
                //_genericAttributeService.SaveAttribute(defendantCustomer, NopCustomerDefaults.AccountActivationTokenAttribute, Guid.NewGuid().ToString());
                //_workflowMessageService.SendCustomerEmailValidationMessage(defendantCustomer, _workContext.WorkingLanguage.Id);
                //_genericAttributeService.SaveAttribute(defendantCustomer, NopCustomerDefaults.AccountActivationEmailDateAttribute, DateTime.UtcNow);

                if (ModelState.ErrorCount == 0)
                    return RedirectToRoute("CaseBailBondInfo", new { caseDetailId = caseDetail.Id });
            }

            //If we got this far, something failed, redisplay form
            await _caseModelFactory.PrepareDefendantInformationModel(model, caseDetail: caseDetail);

            return View(model);
        }

        public virtual async Task<IActionResult> CaseBailBondInfo(int caseDetailId)
        {
            var applicant = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(applicant))
                return Challenge();

            //find case detail (ensure that it belongs to the current customer)
            var caseDetail = await _caseService.GetCaseDetailById(caseDetailId);
            if (caseDetail == null || caseDetail.Deleted || applicant.Id != caseDetail.CustomerId)
                //address is not found
                return RedirectToRoute("CaseDetails");

            var model = new CaseDetailBailBondModel()
            {
                ValidateCollateralTypes = true,
            };
            await _caseModelFactory.PrepareCaseDetailBailBondModel(model, caseDetail: caseDetail);
            model.CaseStepId = (int)CaseStep.BailBondInfo;

            return View(model);
        }

        [HttpPost]
        public virtual async Task<IActionResult> CaseBailBondInfo(int caseDetailId, CaseDetailBailBondModel model, IFormCollection formCollection)
        {
            var applicant = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(applicant))
                return Challenge();

            //find case detail (ensure that it belongs to the current customer)
            var caseDetail = await _caseService.GetCaseDetailById(model.CaseDetailId);
            if (caseDetail == null || caseDetail.Deleted || applicant.Id != caseDetail.CustomerId)
                //address is not found
                return RedirectToRoute("CaseDetails");

            if (model.BailAmount == 0)
            {
                ModelState.AddModelError("", await _localizationService.GetResourceAsync("CaseDetail.Fields.BailAmount.GreaterThan"));
            }

            if (ModelState.IsValid)
            {
                caseDetail.BailAmount = model.BailAmount;
                caseDetail.CaseStepId = (int)CaseStep.BailBondInfo;
                await _caseService.UpdateCaseDetail(caseDetail);

                await SaveCollateralTypeMappings(caseDetail, model);

                var caseCollateralTypes = await _caseService.GetCaseDetailCollateralTypesByCaseDetailId(caseDetailId);
                if (!caseDetail.IsMortgageCollateralType(caseCollateralTypes))
                {
                    // generate documents
                    await GenerateCaseDetailDocumentsByTemplates(caseDetail);
                }

                //email validation message
                //_genericAttributeService.SaveAttribute(defendantCustomer, NopCustomerDefaults.AccountActivationTokenAttribute, Guid.NewGuid().ToString());
                //_workflowMessageService.SendCustomerEmailValidationMessage(defendantCustomer, _workContext.WorkingLanguage.Id);
                //_genericAttributeService.SaveAttribute(defendantCustomer, NopCustomerDefaults.AccountActivationEmailDateAttribute, DateTime.UtcNow);

                return await RedirectByCaseStepAsync(caseDetail);
            }

            //If we got this far, something failed, redisplay form
            await _caseModelFactory.PrepareCaseDetailBailBondModel(model, caseDetail: caseDetail);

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
        public virtual async Task<IActionResult> CaseCreditCardInfo(int caseDetailId, bool showAddLaterButton = false, int cardDetailId = 0,
            int authorizeTransactionId = 0, decimal authorizedAmount = 0)
        {
            var applicant = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(applicant))
                return Challenge();

            var model = new CaseDetailBailBondModel();

            //find case detail (ensure that it belongs to the current customer)
            var caseDetail = await _caseService.GetCaseDetailById(caseDetailId);
            if (caseDetail == null || caseDetail.Deleted)
                return RedirectToRoute("CaseDetails");

            if (applicant.Id != caseDetail.CustomerId)
            {
                if (applicant.IsContactPersonAccount)
                {
                    var contactPerson = await _caseService.GetAllContactPersons(caseDetailId: caseDetail.Id,
                        customerId: applicant.Id, getOnlyTotalCount: true);
                    if (contactPerson.TotalCount > 0)
                        model.ContactPerson = true;
                    else
                        return RedirectToRoute("CaseDetails");
                }
                else
                    return RedirectToRoute("CaseDetails");
            }

            await _caseModelFactory.PrepareCaseDetailCreditCardModel(model, caseDetail: caseDetail);
            model.CaseStepId = (int)CaseStep.Payment;
            model.AuthorizeTransactionId = authorizeTransactionId;
            model.CardDetailId = cardDetailId;
            if (authorizeTransactionId > 0 && authorizedAmount > 0)
            {
                model.AuthorizeAmount = Convert.ToInt32(authorizedAmount);
                model.AuthorizeAmountDetail = await _priceFormatter.FormatPriceAsync(authorizedAmount);

                var caseDetailPaymentOverview = await _caseService.GetCaseDetailPaymentOverview(caseDetail.Id, authorizeTransactionId);
                model.AuthorizedTransactionTax = await _priceFormatter.FormatPriceAsync(caseDetailPaymentOverview.TotalAuthorizedTax);
            }

            ViewBag.ShowAddLaterButton = showAddLaterButton;

            return View(model);
        }

        [HttpPost]
        public virtual async Task<IActionResult> CaseCreditCardInfo(int caseDetailId, CaseDetailBailBondModel model, IFormCollection form)
        {
            var currentCustomer = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(currentCustomer))
                return Challenge();

            var isAllowedToUseAnyAmount = await _customerService.IsAdminAsync(currentCustomer);
            if (!isAllowedToUseAnyAmount)
            {
                var impersonateCustomer = _workContext.OriginalCustomerIfImpersonated;
                if (impersonateCustomer != null && await _customerService.IsAdminAsync(impersonateCustomer))
                    isAllowedToUseAnyAmount = true;
            }

            //find case detail (ensure that it belongs to the current customer)
            var caseDetail = await _caseService.GetCaseDetailById(caseDetailId);
            if (caseDetail == null || caseDetail.Deleted)
                return RedirectToRoute("CaseDetails");

            if (currentCustomer.Id != caseDetail.CustomerId)
            {
                if (currentCustomer.IsContactPersonAccount)
                {
                    var contactPerson = await _caseService.GetAllContactPersons(caseDetailId: caseDetail.Id,
                        customerId: currentCustomer.Id, getOnlyTotalCount: true);
                    if (contactPerson.TotalCount > 0)
                        model.ContactPerson = true;
                    else
                        return RedirectToRoute("CaseDetails");
                }
                else
                    return RedirectToRoute("CaseDetails");
            }

            var caseCollateralTypes = await _caseService.GetCaseDetailCollateralTypesByCaseDetailId(caseDetail.Id);
            if (!caseDetail.IsCreditCardCollateralType(caseCollateralTypes))
            {
                return RedirectToRoute("CaseDetailEdit", new { caseDetailId = caseDetail.Id });
            }

            if (caseDetail.BailAmount == 0)
                ModelState.AddModelError("", await _localizationService.GetResourceAsync("CaseDetail.Fields.BailAmount.GreaterThan"));

            var requiredAmount = CommonHelper.CalculateByPercentage(caseDetail.BailAmount, _caseSettings.CardMinimumAmountPercentage);
            if (!isAllowedToUseAnyAmount && model.AuthorizeAmount < requiredAmount)
            {
                ModelState.AddModelError("",
                    string.Format(await _localizationService.GetResourceAsync("CaseDetail.Fields.BailAmount.GreaterThanPercent")
                    , _caseSettings.CardMinimumAmountPercentage
                    , await _priceFormatter.FormatPriceAsync(requiredAmount)));
            }

            if (model.AuthorizeAmount == 0)
                ModelState.AddModelError("", await _localizationService.GetResourceAsync("CaseDetail.Fields.AuthorizeAmount.GreaterThan"));

            var caseDetailPaymentOverview = await _caseService.GetCaseDetailPaymentOverview(caseDetail.Id);
            if (model.AuthorizeAmount > caseDetailPaymentOverview.PendingAmount)
                ModelState.AddModelError("", string.Format(await _localizationService.GetResourceAsync("CaseDetail.Fields.BailAmount.LessThanPending"), caseDetailPaymentOverview.PendingAmount));

            var applicant = await _customerService.GetCustomerByIdAsync(caseDetail.CustomerId);

            try
            {
                if (ModelState.IsValid)
                {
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
                                CustomerId = (await _workContext.GetCurrentCustomerAsync()).Id,
                                CaseDetailId = caseDetail.Id,
                                AuthorizedAmount = totalAuthorizedAmount,
                                AuthorizedAmountWithoutTax = model.AuthorizeAmount,
                                TransactionFeeTax = transactionTax,
                                CreatedOnUtc = DateTime.UtcNow,
                                UpdatedOnUtc = DateTime.UtcNow,
                            };
                            var paymentRequest = await paymentMethod.GetPaymentInfoAsync(form);
                            paymentRequest.CustomerId = (await _workContext.GetCurrentCustomerAsync()).Id;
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
                                            DisplayToCustomer = true
                                        });
                                    }
                                }
                                caseDetail.CaseStepId = (int)CaseStep.Payment;
                                await _caseService.UpdateCaseDetail(caseDetail);

                                var cardNumber = form["CardNumber"];
                                if (model.AuthorizeTransactionId == 0)
                                {
                                    //add a note
                                    await _caseService.InsertCaseDetailNote(new CaseDetailNote
                                    {
                                        CaseDetailId = caseDetailCreditCardPayment.CaseDetailId,
                                        Note = (await _workContext.GetCurrentCustomerAsync()).Email +
                                        " Authorized an amount of " + await _priceFormatter.FormatPriceAsync(model.AuthorizeAmount) +
                                        " towards Collateral " + await _priceFormatter.FormatPriceAsync(caseDetail.BailAmount) + ", case file " + caseDetail.CaseNumber + ".",
                                        SystemGenerated = true,
                                        DisplayToCustomer = true
                                    });

                                    if (!string.IsNullOrEmpty(cardNumber))
                                    {
                                        await _caseService.InsertCaseDetailNote(new CaseDetailNote
                                        {
                                            CaseDetailId = caseDetailCreditCardPayment.CaseDetailId,
                                            Note = (await _workContext.GetCurrentCustomerAsync()).Email + " added card " + cardNumber.ToString().Substring(cardNumber.ToString().Length - 4) + " towards Collateral to case file " + caseDetail.CaseNumber + ".",
                                            SystemGenerated = true,
                                            DisplayToCustomer = true
                                        });
                                    }

                                    await _workflowMessageService.SendCaseDetailCreditCardPaymentContactPersonMessage(await _workContext.GetCurrentCustomerAsync(),
                                        caseDetailCreditCardPayment, caseDetail, (await _workContext.GetWorkingLanguageAsync()).Id);

                                    await _workflowMessageService.SendCaseDetailCreditCardPaymentAuthorizeAdminMessage(await _workContext.GetCurrentCustomerAsync(),
                                        caseDetailCreditCardPayment, caseDetail, (await _workContext.GetWorkingLanguageAsync()).Id);

                                    _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("CaseDetail.AuthorizeSuccessfully"), true);
                                }
                                else
                                {
                                    //add a note
                                    await _caseService.InsertCaseDetailNote(new CaseDetailNote
                                    {
                                        CaseDetailId = caseDetailCreditCardPayment.CaseDetailId,
                                        Note = (await _workContext.GetCurrentCustomerAsync()).Email +
                                        " re-authorized an amount of " + await _priceFormatter.FormatPriceAsync(model.AuthorizeAmount),
                                        SystemGenerated = true,
                                        DisplayToCustomer = true
                                    });

                                    await _workflowMessageService.SendCaseDetailCreditCardPaymentReAuthorizeMessage((await _workContext.GetCurrentCustomerAsync()),
                                        caseDetailCreditCardPayment, caseDetail, (await _workContext.GetWorkingLanguageAsync()).Id);

                                    if (model.ContactPerson) // check if contact person then send to applicant too
                                    {
                                        await _workflowMessageService.SendCaseDetailCreditCardPaymentReAuthorizeMessage(applicant,
                                            caseDetailCreditCardPayment, caseDetail, (await _workContext.GetWorkingLanguageAsync()).Id);
                                    }

                                    await _workflowMessageService.SendCaseDetailCreditCardPaymentReAuthorizeAdminMessage((await _workContext.GetCurrentCustomerAsync()),
                                        caseDetailCreditCardPayment, caseDetail, (await _workContext.GetWorkingLanguageAsync()).Id);

                                    _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("CaseDetail.ReAuthorizeSuccessfully"), true);
                                }

                                if (model.ContactPerson)
                                {
                                    var fullName = await _customerService.GetCustomerFullNameAsync(currentCustomer);
                                    //add a note
                                    await _caseService.InsertCaseDetailNote(new CaseDetailNote
                                    {
                                        CaseDetailId = caseDetailCreditCardPayment.CaseDetailId,
                                        Note = fullName + " " + currentCustomer.Email + " has joined the case file " + caseDetail.CaseNumber + ".",
                                        SystemGenerated = true,
                                    });
                                }

                                caseDetailPaymentOverview = await _caseService.GetCaseDetailPaymentOverview(caseDetail.Id);
                                if (caseDetailPaymentOverview.PendingAmount > 0)
                                {
                                    return RedirectToRoute("CaseCreditCardInfo", new { caseDetailId = caseDetail.Id, showAddLaterButton = true });
                                }
                                else
                                    return RedirectToRoute("CaseDetailEdit", new { caseDetailId = caseDetail.Id });
                            }
                            else
                            {
                                var maskedCardNumber = CommonHelper.GetLastFourDigitsOfCard(paymentRequest.CreditCardNumber);
                                await _workflowMessageService.SendCaseDetailCreditCardPaymentDeclineAdminMessage(currentCustomer, caseDetailCreditCardPayment,
                                    caseDetail, (await _workContext.GetWorkingLanguageAsync()).Id, maskedCardNumber);
                                await _workflowMessageService.SendCaseDetailCreditCardPaymentDeclineContactPersonMessage(currentCustomer, caseDetailCreditCardPayment,
                                    caseDetail, (await _workContext.GetWorkingLanguageAsync()).Id, maskedCardNumber);

                                var errors = string.Join(",", processPaymentResult.Errors);
                                _notificationService.ErrorNotification(errors);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _notificationService.ErrorNotification(ex.Message);
                await _logger.ErrorAsync("Authorize or Re-Authorize amount page error.", ex);
            }

            await _caseModelFactory.PrepareCaseDetailCreditCardModel(model, caseDetail: caseDetail);

            return View(model);
        }

        public virtual async Task<IActionResult> CaseMortgageInfo(int caseDetailId)
        {
            var applicant = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(applicant))
                return Challenge();

            //find case detail (ensure that it belongs to the current customer)
            var caseDetail = await _caseService.GetCaseDetailById(caseDetailId);
            if (caseDetail == null || caseDetail.Deleted || applicant.Id != caseDetail.CustomerId)
                //address is not found
                return RedirectToRoute("CaseDetails");

            var caseCollateralTypes = await _caseService.GetCaseDetailCollateralTypesByCaseDetailId(caseDetail.Id);
            if (!caseDetail.IsMortgageCollateralType(caseCollateralTypes))
            {
                return RedirectToRoute("CaseDetailEdit", new { caseDetailId = caseDetail.Id });
            }

            var model = new CaseDetailMortgageDetailModel();
            await _caseModelFactory.PrepareCaseDetailMortgageDetailModel(model, caseDetail: caseDetail);
            model.CaseStepId = (int)CaseStep.MortgageInfo;

            return View(model);
        }

        [HttpPost]
        public virtual async Task<IActionResult> CaseMortgageInfo(int caseDetailId, CaseDetailMortgageDetailModel model)
        {
            var applicant = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(applicant))
                return Challenge();

            //find case detail (ensure that it belongs to the current customer)
            var caseDetail = await _caseService.GetCaseDetailById(model.CaseDetailId);
            if (caseDetail == null || caseDetail.Deleted || applicant.Id != caseDetail.CustomerId)
                //address is not found
                return RedirectToRoute("CaseDetails");

            var caseCollateralTypes = await _caseService.GetCaseDetailCollateralTypesByCaseDetailId(caseDetail.Id);
            if (!caseDetail.IsMortgageCollateralType(caseCollateralTypes))
            {
                return RedirectToRoute("CaseDetailEdit", new { caseDetailId = caseDetail.Id });
            }

            if (caseDetail.BailAmount == 0)
            {
                ModelState.AddModelError("", await _localizationService.GetResourceAsync("CaseDetail.Fields.BailAmount.GreaterThan"));
            }

            if (ModelState.IsValid)
            {
                var mortgageDetail = await _caseService.GetMortgageDetailByCaseDetailId(caseDetail.Id);
                if (mortgageDetail != null)
                {
                    mortgageDetail.StreetAddress = model.StreetAddress;
                    mortgageDetail.StateId = model.StateId;
                    mortgageDetail.City = model.City;
                    mortgageDetail.County = model.County;
                    mortgageDetail.ZipPostalCode = model.ZipPostalCode;
                    mortgageDetail.IndemnitorOne = model.IndemnitorOne;
                    mortgageDetail.IndemnitorTwo = model.IndemnitorTwo;
                    mortgageDetail.NameOnMortgage = model.NameOnMortgage;
                    mortgageDetail.CurrentBalance = model.CurrentBalance;

                    await _caseService.UpdateMortgageDetail(mortgageDetail);
                }
                else
                {
                    mortgageDetail = new MortgageDetail()
                    {
                        CaseDetailId = caseDetail.Id,
                        CustomerId = caseDetail.CustomerId,
                        StreetAddress = model.StreetAddress,
                        StateId = model.StateId,
                        City = model.City,
                        County = model.County,
                        ZipPostalCode = model.ZipPostalCode,
                        IndemnitorOne = model.IndemnitorOne,
                        IndemnitorTwo = model.IndemnitorTwo,
                        NameOnMortgage = model.NameOnMortgage,
                        CurrentBalance = model.CurrentBalance
                    };
                    await _caseService.InsertMortgageDetail(mortgageDetail);
                }

                // set case step
                caseDetail.CaseStepId = (int)CaseStep.MortgageInfo;
                await _caseService.UpdateCaseDetail(caseDetail);

                // generate documents
                await GenerateCaseDetailDocumentsByTemplates(caseDetail);

                return await RedirectByCaseStepAsync(caseDetail);
            }

            await _caseModelFactory.PrepareCaseDetailMortgageDetailModel(model, caseDetail: caseDetail);
            return View(model);
        }

        [HttpPost]
        public virtual async Task<IActionResult> CasePaymentProofInfoList(CaseDetailPaymentProofSearchModel searchModel)
        {
            var applicant = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(applicant))
                return Challenge();

            var model = await _caseModelFactory.PrepareCaseDetailPaymentProofListModel(searchModel);
            return Json(model);
        }

        public virtual async Task<IActionResult> CasePaymentProofInfo(int caseDetailId, int paymentProofId = 0)
        {
            var applicant = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(applicant))
                return Challenge();

            //find case detail (ensure that it belongs to the current customer)
            var caseDetail = await _caseService.GetCaseDetailById(caseDetailId);
            if (caseDetail == null || caseDetail.Deleted || applicant.Id != caseDetail.CustomerId)
                //address is not found
                return RedirectToRoute("CaseDetails");

            var caseCollateralTypes = await _caseService.GetCaseDetailCollateralTypesByCaseDetailId(caseDetail.Id);
            if (!caseDetail.AllowedCasePaymentProofTypes(caseCollateralTypes).Any())
            {
                return RedirectToRoute("CaseDetailEdit", new { caseDetailId = caseDetail.Id });
            }

            var model = new CaseDetailPaymentProofModel()
            {
                Id = paymentProofId,
            };

            CaseDetailPaymentProof casePaymentProof = null;
            if (paymentProofId > 0)
            {
                casePaymentProof = await _caseService.GetCaseDetailPaymentProofById(paymentProofId);
            }
            await _caseModelFactory.PrepareCaseDetailPaymentProofModel(model, caseDetail: caseDetail, casePaymentProof: casePaymentProof);
            model.CaseStepId = (int)CaseStep.Payment;

            return View(model);
        }

        [HttpPost]
        public virtual async Task<IActionResult> CasePaymentProofInfo(int caseDetailId, CaseDetailPaymentProofModel model)
        {
            var applicant = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(applicant))
                return Challenge();

            //find case detail (ensure that it belongs to the current customer)
            var caseDetail = await _caseService.GetCaseDetailById(model.CaseDetailId);
            if (caseDetail == null || caseDetail.Deleted || applicant.Id != caseDetail.CustomerId)
                //address is not found
                return RedirectToRoute("CaseDetails");

            var caseCollateralTypes = await _caseService.GetCaseDetailCollateralTypesByCaseDetailId(caseDetail.Id);
            if (!caseDetail.AllowedCasePaymentProofTypes(caseCollateralTypes).Any())
            {
                return RedirectToRoute("CaseDetailEdit", new { caseDetailId = caseDetail.Id });
            }

            if (caseDetail.BailAmount == 0)
            {
                ModelState.AddModelError("", await _localizationService.GetResourceAsync("CaseDetail.Fields.BailAmount.GreaterThan"));
            }


            var isAllowedToUseAnyAmount = await _customerService.IsAdminAsync(applicant);
            if (!isAllowedToUseAnyAmount)
            {
                var impersonateCustomer = _workContext.OriginalCustomerIfImpersonated;
                if (impersonateCustomer != null && await _customerService.IsAdminAsync(impersonateCustomer))
                    isAllowedToUseAnyAmount = true;
            }

            var requiredAmount = CommonHelper.CalculateByPercentage(caseDetail.BailAmount, _caseSettings.PaymentPlanMinimumAmountPercentage);
            if (!isAllowedToUseAnyAmount && model.PaymentAmount < requiredAmount)
            {
                ModelState.AddModelError("",
                    string.Format(await _localizationService.GetResourceAsync("CaseDetail.Fields.BailAmount.GreaterThanPercent")
                    , _caseSettings.PaymentPlanMinimumAmountPercentage
                    , await _priceFormatter.FormatPriceAsync(requiredAmount)));
            }

            var httpPostedFile = Request.Form.Files.FirstOrDefault();
            if (httpPostedFile == null && model.CaseDetailDownloadId == 0)
            {
                ModelState.AddModelError("", await _localizationService.GetResourceAsync("Common.FileMissing"));
            }

            try
            {
                if (ModelState.IsValid)
                {
                    var casePaymentProof = await _caseService.GetCaseDetailPaymentProofById(model.Id);
                    if (casePaymentProof == null)
                    {
                        casePaymentProof = new CaseDetailPaymentProof()
                        {
                            CustomerId = caseDetail.CustomerId,
                            CaseDetailId = caseDetail.Id,
                        };
                    }

                    if (httpPostedFile != null)
                    {
                        var fileBinary = await _downloadService.GetDownloadBitsAsync(httpPostedFile);
                        var contentType = httpPostedFile.ContentType;
                        var fileName = httpPostedFile.FileName;

                        var fileExtension = _fileProvider.GetFileExtension(fileName);
                        if (!string.IsNullOrEmpty(fileExtension))
                            fileExtension = fileExtension.ToLowerInvariant();

                        var caseDetailDocumentModel = new CaseDetailDocumentModel()
                        {
                            Displayname = fileName,
                            DocumentUploadTypeId = (int)DocumentUploadType.ProofOfPayment
                        };
                        var caseDetailDownload = await SaveCaseDetailDownload(caseDetail, caseDetailDocumentModel, fileBinary, contentType, fileName, fileExtension);


                        if (casePaymentProof.CaseDetailDownloadId > 0)
                        {
                            var caseDetailDocument = await _caseService.GetCaseDetailDownloadById(casePaymentProof.CaseDetailDownloadId);
                            if (caseDetailDocument != null)
                            {
                                var download = await _downloadService.GetDownloadByIdAsync(caseDetailDocument.DownloadId);
                                var deleteFilePath = _fileProvider.MapPath(string.Format(NopCasesDefaults.DefaultDocumentFilesPath, applicant.CustomerGuid));
                                var deleteDileName = download.DownloadGuid + download.Extension;
                                deleteFilePath = _fileProvider.Combine(deleteFilePath, deleteDileName);

                                if (_fileProvider.FileExists(deleteFilePath))
                                    _fileProvider.DeleteFile(deleteFilePath);
                                await _caseService.DeleteCaseDetailDownload(caseDetailDocument);
                            }
                        }
                        casePaymentProof.CaseDetailDownloadId = caseDetailDownload.Id;
                    }

                    if (caseDetail.IsCashBondOrPaymentPlanOnly(caseCollateralTypes))
                    {
                        var allFees = await _caseService.GetAllCaseDetailFees(caseDetailId: caseDetail.Id);
                        var requiredPercentage = await _caseService.CaseServiceFeePercentage(caseDetail);
                        var totalRequiredServiceFee = CommonHelper.CalculateByPercentage(caseDetail.BailAmount, requiredPercentage);
                        var totalPaidServiceFee = allFees.GetPaidServiceFeeAmount();
                        var remainingServiceFee = Math.Max(0, totalRequiredServiceFee - totalPaidServiceFee);

                        var fillingFeeDue = 0;
                        if (allFees.HasActiveFilingFee())
                        {
                            fillingFeeDue = Math.Max(0, _caseSettings.CaseFillingFee - allFees.GetPaidCaseFilingFee());
                        }
                        else
                        {
                            fillingFeeDue = _caseSettings.CaseFillingFee;
                        }
                        var totalRemainingFee = remainingServiceFee + fillingFeeDue;

                        // Only create a fee record if there's still outstanding fee
                        if (totalRemainingFee > 0)
                        {
                            // Cap fee portion at what's actually remaining
                            var feePortion = Math.Min(model.PaymentAmount, totalRemainingFee);
                            // Reduce payment amount by fee portion so that it won't be counted towards bail amount if customer entered an amount greater than remaining fee
                            //model.PaymentAmount = Math.Max(0, model.PaymentAmount - feePortion); 

                            var caseDetailFee = new CaseDetailFee
                            {
                                CaseDetailId = caseDetail.Id,
                                BailAmount = caseDetail.BailAmount,
                                PercentAgeOfFee = (int)Math.Round((feePortion - fillingFeeDue) / caseDetail.BailAmount * 100),
                                CaseFillingFee = fillingFeeDue,
                                TransactionFee = feePortion,
                                CaseFeePayTypeId = (int)CaseFeePayType.UploadProof,
                                CaseFeeStatusId = (int)CaseFeeStatus.UnderReview,
                                CaseDetailDownloadId = casePaymentProof.CaseDetailDownloadId
                            };
                            await _caseService.InsertCaseDetailFee(caseDetailFee);
                        }
                    }

                    casePaymentProof.PaymentAmount = model.PaymentAmount;
                    casePaymentProof.CasePaymentProofTypeId = model.CasePaymentProofTypeId;
                    casePaymentProof.CasePaymentProofStatusId = (int)CasePaymentProofStatus.Pending;

                    if (casePaymentProof.Id == 0)
                    {
                        await _caseService.InsertCaseDetailPaymentProof(casePaymentProof);
                    }
                    else
                    {
                        await _caseService.UpdateCaseDetailPaymentProof(casePaymentProof);
                    }

                    // set case step
                    caseDetail.CaseStepId = (int)CaseStep.Payment;
                    await _caseService.UpdateCaseDetail(caseDetail);

                    _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("CaseDetail.CaseDetails.CasePaymentProofUploaded"));

                    var caseFeeExists = await _caseService.GetCaseDetailFeeByCaseDetailId(caseDetail.Id);
                    if (caseFeeExists == null)
                        return RedirectToRoute("CaseFeeInfo", new { caseDetailId = caseDetail.Id });
                    else
                        return RedirectToRoute("CaseDetailEdit", new { caseDetailId = caseDetail.Id });
                }
            }
            catch (Exception ex)
            {

            }

            await _caseModelFactory.PrepareCaseDetailPaymentProofModel(model, caseDetail: caseDetail, casePaymentProof: null);
            return View(model);
        }

        public virtual async Task<IActionResult> CaseDetailSummary(int caseDetailId)
        {
            var applicant = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(applicant))
                return Challenge();

            //find case detail (ensure that it belongs to the current customer)
            var caseDetail = await _caseService.GetCaseDetailById(caseDetailId);
            if (caseDetail == null || applicant.Id != caseDetail.CustomerId)
                //address is not found
                return RedirectToRoute("CaseDetails");

            var model = new CaseDetailModel();
            await _caseModelFactory.PrepareCaseDetailModel(model, caseDetail: caseDetail);

            return View(model);
        }

        public virtual async Task<IActionResult> CaseDetailEdit(int caseDetailId)
        {
            var applicant = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(applicant))
                return Challenge();

            //find case detail (ensure that it belongs to the current customer)
            var caseDetail = await _caseService.GetCaseDetailById(caseDetailId);
            if (caseDetail == null || caseDetail.Deleted)
                return RedirectToRoute("CaseDetails");

            if (applicant.Id != caseDetail.CustomerId)
            {
                if (applicant.IsContactPersonAccount)
                {
                    var contactPerson = await _caseService.GetAllContactPersons(caseDetailId: caseDetail.Id,
                        customerId: applicant.Id, getOnlyTotalCount: true);
                    if (contactPerson.TotalCount == 0)
                        return RedirectToRoute("CaseDetails");
                }
                else
                    return RedirectToRoute("CaseDetails");
            }

            var redirectResult = await RedirectByCaseStepAsync(caseDetail, true);
            if (!(redirectResult is EmptyResult))
                return redirectResult;

            var model = new CaseDetailModel();
            await _caseModelFactory.PrepareCaseDetailModel(model, caseDetail: caseDetail);

            return View(model);
        }

        [HttpPost]
        public virtual async Task<IActionResult> CaseDetailEdit(CaseDetailModel model, int caseDetailId, IFormCollection formCollection)
        {
            var applicant = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(applicant))
                return Challenge();

            var existCaseDetail = await _caseService.GetCaseDetailByCaseNumber(model.CaseNumberDetail);
            if (existCaseDetail != null && !existCaseDetail.Deleted && existCaseDetail.Id != model.Id)
            {
                ModelState.AddModelError("", await _localizationService.GetResourceAsync("CaseDetail.Fields.CaseNumberDetail.AlreadyExistNotJoin"));
            }

            //find case detail (ensure that it belongs to the current customer)
            var caseDetail = await _caseService.GetCaseDetailById(model.Id);
            if (caseDetail == null || caseDetail.Deleted || applicant.Id != caseDetail.CustomerId)
                //address is not found
                return RedirectToRoute("CaseDetails");

            var redirectResult = await RedirectByCaseStepAsync(caseDetail, true);
            if (!(redirectResult is EmptyResult))
                return redirectResult;

            if (ModelState.IsValid && ModelState.ErrorCount == 0)
            {
                // case number info
                caseDetail.CaseNumberDetail = model.CaseNumberDetail;
                caseDetail.CaseNumber = model.CaseNumberDetail.Replace("-", "");

                // bail bond info
                //caseDetail.CollateralTypeId = model.BailBondInfo.CollateralTypeId;
                //caseDetail.BailAmount = model.BailBondInfo.BailAmount;

                await _caseService.UpdateCaseDetail(caseDetail);

                var defendantInfo = await _caseService.GetDefendantInformationByCaseDetailId(caseDetail.Id);
                if (defendantInfo != null)
                {
                    //defendent info
                    var defendantCustomer = await _customerService.GetCustomerByIdAsync(defendantInfo.CustomerId);
                    defendantCustomer.FirstName = model.DefendantInfo.FirstName;
                    defendantCustomer.LastName = model.DefendantInfo.LastName;
                    defendantCustomer.Phone = model.DefendantInfo.Phone;
                    defendantCustomer.StreetAddress = model.DefendantInfo.StreetAddress;
                    defendantCustomer.CountryId = model.DefendantInfo.CountryId;
                    defendantCustomer.StateProvinceId = model.DefendantInfo.StateProvinceId;
                    defendantCustomer.City = model.DefendantInfo.City;
                    defendantCustomer.DateOfBirth = model.DefendantInfo.ParseDateOfBirth();
                    defendantCustomer.ZipPostalCode = model.DefendantInfo.ZipPostalCode;
                    await _customerService.UpdateCustomerAsync(defendantCustomer);

                    defendantInfo.DetnetionCenter = model.DefendantInfo.DetnetionCenter;
                    defendantInfo.BirthCountryId = model.DefendantInfo.BirthCountryId;
                    await _caseService.UpdateDefendantInformation(defendantInfo);

                    var defendantsRole = await _customerService.GetCustomerRoleBySystemNameAsync(NopCustomerDefaults.DefendantsRoleName);
                    if (!await _customerService.IsInCustomerRoleAsync(defendantCustomer, NopCustomerDefaults.DefendantsRoleName))
                    {
                        await _customerService.AddCustomerRoleMappingAsync(new CustomerCustomerRoleMapping { CustomerId = defendantCustomer.Id, CustomerRoleId = defendantsRole.Id });
                    }

                    //saving other phone numbers of defendantInfo
                    // Save other phone numbers
                    var otherPhoneIds = CommonHelper.ConvertToString(formCollection["OtherPhoneId"]).Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(id => CommonHelper.ConvertToInteger(id))
                    .Where(id => id > 0)
                    .ToList();

                    var otherPhoneNumbers = CommonHelper.ConvertToString(formCollection["OtherPhone"]).Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(p => p.Trim())
                    .Where(p => !string.IsNullOrEmpty(p))
                    .ToList();

                    if (otherPhoneNumbers.Any())
                    {
                        var existingPhones =
                            (await _customerService.GetCustomerPhoneNmuberByCustomerId(defendantCustomer.Id))
                            .ToList();

                        var existingPhoneMap = existingPhones.ToDictionary(p => p.Id);

                        // Delete removed phone numbers
                        foreach (var phone in existingPhones)
                        {
                            if (!otherPhoneIds.Contains(phone.Id))
                                await _customerService.DeleteCustomerPhoneNmuber(phone);
                        }

                        // Update existing / insert new
                        for (int i = 0; i < otherPhoneNumbers.Count; i++)
                        {
                            var phoneValue = otherPhoneNumbers[i];

                            if (i < otherPhoneIds.Count &&
                                existingPhoneMap.TryGetValue(otherPhoneIds[i], out var existingPhone))
                            {
                                existingPhone.PhoneNumber = phoneValue;
                                await _customerService.UpdateCustomerPhoneNmuber(existingPhone);
                            }
                            else
                            {
                                await _customerService.InsertCustomerPhoneNmuber(new CustomerPhoneNmuber
                                {
                                    CustomerId = defendantCustomer.Id,
                                    PhoneNumber = phoneValue
                                });
                            }
                        }
                    }

                    //email validation message
                    //_genericAttributeService.SaveAttribute(defendantCustomer, NopCustomerDefaults.AccountActivationTokenAttribute, Guid.NewGuid().ToString());
                    //_workflowMessageService.SendCustomerEmailValidationMessage(defendantCustomer, _workContext.WorkingLanguage.Id);
                    //_genericAttributeService.SaveAttribute(defendantCustomer, NopCustomerDefaults.AccountActivationEmailDateAttribute, DateTime.UtcNow);
                }

                await SaveCollateralTypeMappings(caseDetail, model.BailBondInfo);

                var caseCollateralTypes = await _caseService.GetCaseDetailCollateralTypesByCaseDetailId(caseDetail.Id);
                if (caseDetail.IsMortgageCollateralType(caseCollateralTypes))
                {
                    var mortgageDetail = await _caseService.GetMortgageDetailByCaseDetailId(caseDetail.Id);
                    if (mortgageDetail != null)
                    {
                        mortgageDetail.StreetAddress = model.MortgageDetail.StreetAddress;
                        mortgageDetail.StateId = model.MortgageDetail.StateId;
                        mortgageDetail.City = model.MortgageDetail.City;
                        mortgageDetail.County = model.MortgageDetail.County;
                        mortgageDetail.ZipPostalCode = model.MortgageDetail.ZipPostalCode;
                        mortgageDetail.IndemnitorOne = model.MortgageDetail.IndemnitorOne;
                        mortgageDetail.IndemnitorTwo = model.MortgageDetail.IndemnitorTwo;
                        mortgageDetail.NameOnMortgage = model.MortgageDetail.NameOnMortgage;
                        mortgageDetail.CurrentBalance = model.MortgageDetail.CurrentBalance;

                        await _caseService.UpdateMortgageDetail(mortgageDetail);
                    }
                    else
                    {
                        mortgageDetail = new MortgageDetail()
                        {
                            CaseDetailId = caseDetail.Id,
                            CustomerId = caseDetail.CustomerId,
                            StreetAddress = model.MortgageDetail.StreetAddress,
                            StateId = model.MortgageDetail.StateId,
                            City = model.MortgageDetail.City,
                            County = model.MortgageDetail.County,
                            ZipPostalCode = model.MortgageDetail.ZipPostalCode,
                            IndemnitorOne = model.MortgageDetail.IndemnitorOne,
                            IndemnitorTwo = model.MortgageDetail.IndemnitorTwo,
                            NameOnMortgage = model.MortgageDetail.NameOnMortgage,
                            CurrentBalance = model.MortgageDetail.CurrentBalance
                        };
                        await _caseService.InsertMortgageDetail(mortgageDetail);
                    }
                }

                _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("CaseDetail.CaseDetails.Updated"));

                return RedirectToRoute("CaseDetailEdit", new { caseDetailId = caseDetail.Id });
            }

            //If we got this far, something failed, redisplay form
            await _caseModelFactory.PrepareCaseDetailModel(model, caseDetail: caseDetail);

            return View(model);
        }

        [HttpPost]
        public virtual async Task<IActionResult> CaseDetailDelete(int caseDetailId)
        {
            var applicant = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(applicant))
                return Challenge();

            //find case detail (ensure that it belongs to the current customer)
            var caseDetail = await _caseService.GetCaseDetailById(caseDetailId);
            if (caseDetail == null || caseDetail.Deleted || applicant.Id != caseDetail.CustomerId)
                //address is not found
                return RedirectToRoute("CaseDetails");

            //case detail.Deleted = true;
            caseDetail.Deleted = true;
            await _caseService.UpdateCaseDetail(caseDetail);

            //redirect to the case details list page
            return Json(new
            {
                redirect = Url.RouteUrl("CaseDetails"),
            });
        }

        public virtual async Task<IActionResult> CaseFeeInfo(int caseDetailId)
        {
            var applicant = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(applicant))
                return Challenge();

            //find case detail (ensure that it belongs to the current customer)
            var caseDetail = await _caseService.GetCaseDetailById(caseDetailId);
            if (caseDetail == null || caseDetail.Deleted || applicant.Id != caseDetail.CustomerId)
                //address is not found
                return RedirectToRoute("CaseDetails");

            var model = new CaseDetailFeeModel();
            await _caseModelFactory.PrepareCaseDetailFeeModel(model, caseDetail: caseDetail);
            return View(model);
        }

        public virtual async Task<IActionResult> CaseDetailFeeOptions(int caseDetailId)
        {
            var applicant = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(applicant))
                return Challenge();

            //find case detail (ensure that it belongs to the current customer)
            var caseDetail = await _caseService.GetCaseDetailById(caseDetailId);
            if (caseDetail == null || caseDetail.Deleted || applicant.Id != caseDetail.CustomerId)
                return RedirectToRoute("CaseDetails");

            var model = new CaseDetailFeeModel();
            await _caseModelFactory.PrepareCaseDetailFeeModel(model, caseDetail: caseDetail);

            return View(model);
        }

        public virtual async Task<IActionResult> CaseDetailFeeManage(int caseDetailId, int caseFeePayTypeId)
        {
            var applicant = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(applicant))
                return Challenge();

            var caseDetail = await _caseService.GetCaseDetailById(caseDetailId);
            if (caseDetail == null || caseDetail.Deleted || applicant.Id != caseDetail.CustomerId)
                return RedirectToRoute("CaseDetails");

            var model = new CaseDetailFeeModel();
            await _caseModelFactory.PrepareCaseDetailFeeModel(model, caseDetail);

            // No remaining fee — nothing left to pay
            if (!model.HasPendingRemainingFee)
            {
                var latestFee = (await _caseService.GetAllCaseDetailFees(caseDetailId: caseDetail.Id)).FirstOrDefault();
                if (latestFee?.CaseFeePayTypeId == (int)CaseFeePayType.PayOnline)
                    _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("CaseDetail.CaseDetails.CaseFeeApprovedExist"), true);
                else
                    _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("CaseDetail.CaseDetails.CaseFeeProofUploadedExist"), true);

                return RedirectToRoute("CaseDetailEdit", new { caseDetailId = caseDetail.Id });
            }

            model.CaseFeePayTypeId = caseFeePayTypeId;
            return View(model);
        }

        [HttpPost]
        public virtual async Task<IActionResult> CaseDetailFeeManage(int caseDetailId, CaseDetailFeeModel model, IFormCollection form)
        {
            var applicant = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(applicant))
                return Challenge();

            //find case detail (ensure that it belongs to the current customer)
            var caseDetail = await _caseService.GetCaseDetailById(caseDetailId);
            if (caseDetail == null || caseDetail.Deleted || applicant.Id != caseDetail.CustomerId)
                //address is not found
                return RedirectToRoute("CaseDetails");

            var httpPostedFile = Request.Form.Files.FirstOrDefault();
            if (httpPostedFile == null && model.CaseFeePayTypeId == (int)CaseFeePayType.UploadProof)
            {
                ModelState.AddModelError("", await _localizationService.GetResourceAsync("Common.FileMissing"));
            }

            var caseCollateralTypes = await _caseService.GetCaseDetailCollateralTypesByCaseDetailId(caseDetail.Id);
            var isCashBondOrPaymentPlanOnly = caseDetail.IsCashBondOrPaymentPlanOnly(caseCollateralTypes);

            var allFees = await _caseService.GetAllCaseDetailFees(caseDetailId: caseDetail.Id);
            var requiredPercentage = await _caseService.CaseServiceFeePercentage(caseDetail);
            var totalRequiredServiceFee = CommonHelper.CalculateByPercentage(caseDetail.BailAmount, requiredPercentage);
            var totalPaidServiceFee = allFees.GetPaidServiceFeeAmount();

            var fillingFeeDue = 0;
            if (allFees.HasActiveFilingFee())
            {
                fillingFeeDue = Math.Max(0, _caseSettings.CaseFillingFee - allFees.GetPaidCaseFilingFee());
            }
            else
            {
                fillingFeeDue = _caseSettings.CaseFillingFee;
            }

            var remainingServiceFee = Math.Max(0, totalRequiredServiceFee - totalPaidServiceFee);
            var maxPayable = remainingServiceFee + fillingFeeDue;
            if (model.FeeAmount > maxPayable && !isCashBondOrPaymentPlanOnly)
            {
                ModelState.AddModelError("", string.Format(await _localizationService.GetResourceAsync("CaseDetail.Fields.FeeAmount.MaxPayable"), $"{maxPayable:C}"));
            }

            if (ModelState.IsValid)
            {
                var feeAmount = Math.Min(model.FeeAmount, maxPayable);

                // Calculate percentage based on actual service fee amount paid (excluding filing fee)
                var serviceFeePortionPaid = feeAmount - fillingFeeDue;
                var feePercentage = (int)Math.Round(serviceFeePortionPaid / caseDetail.BailAmount * 100);

                var caseDetailFee = new CaseDetailFee
                {
                    CaseDetailId = caseDetail.Id,
                    BailAmount = caseDetail.BailAmount,
                    PercentAgeOfFee = feePercentage,
                    CaseFillingFee = fillingFeeDue,
                    TransactionFee = feeAmount,
                    CaseFeePayTypeId = model.CaseFeePayTypeId,
                    CaseFeeStatusId = (int)CaseFeeStatus.Pending
                };

                bool isPaymentProcessed = false;
                if (model.CaseFeePayTypeId == (int)CaseFeePayType.UploadProof)
                {
                    var fileBinary = await _downloadService.GetDownloadBitsAsync(httpPostedFile);
                    var contentType = httpPostedFile.ContentType;
                    var fileName = httpPostedFile.FileName;

                    var fileExtension = _fileProvider.GetFileExtension(fileName);
                    if (!string.IsNullOrEmpty(fileExtension))
                        fileExtension = fileExtension.ToLowerInvariant();

                    var caseDetailDocumentModel = new CaseDetailDocumentModel()
                    {
                        Displayname = fileName,
                        DocumentUploadTypeId = (int)DocumentUploadType.ProofOfFee
                    };
                    var caseDetailDownload = await SaveCaseDetailDownload(caseDetail, caseDetailDocumentModel, fileBinary, contentType, fileName, fileExtension);

                    caseDetailFee.CaseFeePayTypeId = (int)CaseFeePayType.UploadProof;
                    caseDetailFee.CaseFeeStatusId = (int)CaseFeeStatus.UnderReview;
                    caseDetailFee.CaseDetailDownloadId = caseDetailDownload.Id;
                    await _caseService.InsertCaseDetailFee(caseDetailFee);

                    var caseDetailNote = new CaseDetailNote()
                    {
                        CaseDetailId = caseDetail.Id,
                        Note = await _localizationService.GetResourceAsync("CaseDetail.CaseDetails.CaseFeeProofUploaded"),
                        SystemGenerated = true,
                        DisplayToCustomer = true
                    };
                    await _caseService.InsertCaseDetailNote(caseDetailNote);

                    await _workflowMessageService.SendUploadProofAdminNotification(caseDetail, (await _workContext.GetWorkingLanguageAsync()).Id);
                    await _workflowMessageService.SendUploadProofApplicantNotification(caseDetail, (await _workContext.GetWorkingLanguageAsync()).Id);

                    _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("CaseDetail.CaseDetails.CaseFeeProofUploaded"));

                    isPaymentProcessed = true;
                }
                else
                {
                    var paymentMethod = await _paymentPluginManager.LoadPluginBySystemNameAsync(CoreConstants.AuthorizeNetPaymentMethodSystemName);
                    if (paymentMethod != null)
                    {
                        var warnings = await paymentMethod.ValidatePaymentFormAsync(form);
                        foreach (var warning in warnings)
                            ModelState.AddModelError("", warning);
                        if (ModelState.IsValid)
                        {
                            var paymentRequest = await paymentMethod.GetPaymentInfoAsync(form);
                            paymentRequest.CustomerId = applicant.Id;
                            paymentRequest.CaseDetail = caseDetail;
                            paymentRequest.OrderGuid = caseDetailFee.CaseDetailFeeGuid;
                            paymentRequest.OrderTotal = caseDetailFee.TransactionFee + CommonHelper.CalculateByPercentage(caseDetailFee.TransactionFee, _caseSettings.TransactionPercentAgeOfFee);
                            paymentRequest.CustomValues.Add(new CustomValue("PaymentTransactionTypeId", ((int)PaymentTransactionType.ServiceFee).ToString()));

                            //paymentRequest.CustomValues.Add("Plugins.Payments.Square.Fields.Wallet.Key", "true");
                            var processPaymentResult = await paymentMethod.ProcessPaymentAsync(paymentRequest);
                            if (processPaymentResult == null)
                                throw new NopException("processPaymentResult is not available");

                            if (processPaymentResult.Success && (processPaymentResult.NewPaymentStatus == PaymentStatus.Paid))
                            {
                                caseDetailFee.CaseFeePayTypeId = (int)CaseFeePayType.PayOnline;
                                if (processPaymentResult.NewPaymentStatus == PaymentStatus.Paid)
                                {
                                    caseDetailFee.CaseFeeStatusId = (int)CaseFeeStatus.Paid;
                                    caseDetailFee.PaidDateUtc = DateTime.UtcNow;
                                }
                                await _caseService.InsertCaseDetailFee(caseDetailFee);

                                var caseDetailNote = new CaseDetailNote()
                                {
                                    CaseDetailId = caseDetail.Id,
                                    Note = await _localizationService.GetResourceAsync("CaseDetail.CaseDetails.CaseFeeApproved"),
                                    SystemGenerated = true,
                                    DisplayToCustomer = true
                                };
                                await _caseService.InsertCaseDetailNote(caseDetailNote);
                                caseDetail.Active = true;
                                await _caseService.UpdateCaseDetail(caseDetail);

                                await _workflowMessageService.SendPayFeeOnlineAdminNotification(caseDetail, (await _workContext.GetWorkingLanguageAsync()).Id);
                                await _workflowMessageService.SendPayFeeOnlineApplicantNotification(caseDetail, (await _workContext.GetWorkingLanguageAsync()).Id);

                                _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("CaseDetail.CaseDetails.CaseFeeProofUploaded"));

                                isPaymentProcessed = true;
                            }
                            else
                            {
                                var errors = string.Join(",", processPaymentResult.Errors);
                                _notificationService.ErrorNotification(errors);
                            }
                        }
                    }
                }

                if (isPaymentProcessed)
                {
                    if (isCashBondOrPaymentPlanOnly) // doing fee split for cash bond or payment plan only case
                    {
                        // Split submitted amount
                        var feePortionPaid = Math.Min(model.FeeAmount, maxPayable);
                        var bailPortionPaid = Math.Max(0, model.FeeAmount - feePortionPaid);
                        if (bailPortionPaid > 0)
                        {
                            await _caseService.InsertCaseDetailPaymentProof(new CaseDetailPaymentProof
                            {
                                CaseDetailId = caseDetail.Id,
                                CaseDetailFeeId = caseDetailFee.Id,
                                PaymentAmount = bailPortionPaid,
                                CasePaymentProofTypeId = (int)CasePaymentProofType.FeeSplit,
                                CasePaymentProofStatusId = caseDetailFee.CaseFeeStatus == CaseFeeStatus.Paid ? (int)CasePaymentProofStatus.Approved : (int)CasePaymentProofStatus.UnderReview
                            });
                        }
                    }

                    if (caseDetail.CaseStepId < (int)CaseStep.Payment)
                    {
                        caseDetail.CaseStepId = (int)CaseStep.Payment;
                        await _caseService.UpdateCaseDetail(caseDetail);
                    }

                    return RedirectToRoute("CaseDetailEdit", new { caseDetailId = caseDetail.Id });
                }
            }

            await _caseModelFactory.PrepareCaseDetailFeeModel(model, caseDetail: caseDetail);

            return View(model);
        }

        #endregion

        #region ContactInformations

        public virtual async Task<IActionResult> ContactInformations()
        {
            var customer = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(customer))
                return Challenge();

            var searchModel = new ContactInformationSearchModel();
            searchModel.SetGridPageSize();
            return View(searchModel);
        }

        [HttpPost]
        public virtual async Task<IActionResult> ContactInformationsList(ContactInformationSearchModel searchModel)
        {
            var customer = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(customer))
                return Challenge();

            var model = await _caseModelFactory.PrepareContactInformationListModel(searchModel);
            return Json(model);
        }

        [HttpPost]
        public virtual async Task<IActionResult> ContactInformationDelete(int contactInformationId)
        {
            var customer = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(customer))
                return Challenge();

            //find contact persons last will not be delete
            var contactInformation = await _caseService.GetContactPersonById(contactInformationId);
            if (contactInformation != null)
            {
                await _caseService.DeleteContactPerson(contactInformation);
            }

            //redirect to the contact persons list page
            return Json(new
            {
                redirect = Url.RouteUrl("ContactInformations"),
            });
        }

        public virtual async Task<IActionResult> ContactInformationAdd(int caseDetailId = 0)
        {
            var customer = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(customer))
                return Challenge();

            var model = new ContactInformationModel()
            {
                CaseDetailId = caseDetailId
            };
            await _caseModelFactory.PrepareContactInformationModel(model, contactInformation: null);

            return View(model);
        }

        [HttpPost]
        public virtual async Task<IActionResult> ContactInformationAdd(ContactInformationModel model, IFormCollection form)
        {
            var applicant = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(applicant))
                return Challenge();

            if (ModelState.IsValid)
            {
                ContactPerson contactPerson = null;
                var sendActivationMessage = false;
                var customer = await _customerService.GetCustomerByEmailAsync(model.Email);
                if (customer == null)
                {
                    customer = new Customer
                    {
                        CustomerGuid = Guid.NewGuid(),
                        Active = false,
                        CreatedOnUtc = DateTime.UtcNow,
                        LastActivityDateUtc = DateTime.UtcNow,
                    };
                    await _customerService.InsertCustomerAsync(customer);

                    bool isApproved = false;
                    var registrationRequest = new CustomerRegistrationRequest(customer,
                        model.Email,
                        _customerSettings.UsernamesEnabled ? model.Email : model.Email,
                        model.FirstName,
                        _customerSettings.DefaultPasswordFormat,
                        (await _storeContext.GetCurrentStoreAsync()).Id,
                        isApproved);
                    var registrationResult = await _customerRegistrationService.RegisterCustomerAsync(registrationRequest);
                    if (registrationResult.Success)
                    {
                        sendActivationMessage = true;

                        customer.FirstName = model.FirstName;
                        customer.LastName = model.LastName;
                        customer.Phone = model.Phone;

                        contactPerson = new ContactPerson()
                        {
                            CustomerId = customer.Id,
                            ApplicantId = applicant.Id,
                        };
                        await _caseService.InsertContactPerson(contactPerson);

                        customer.IsContactPersonAccount = true;
                        await _customerService.UpdateCustomerAsync(customer);
                    }
                    else
                    {
                        //errors
                        foreach (var error in registrationResult.Errors)
                            ModelState.AddModelError("", error);
                    }
                }
                else
                {
                    contactPerson = (await _caseService.GetAllContactPersons(applicantId: applicant.Id, customerId: customer.Id)).FirstOrDefault();
                    if (contactPerson == null)
                    {
                        contactPerson = new ContactPerson()
                        {
                            CustomerId = customer.Id,
                            ApplicantId = applicant.Id,
                        };
                        await _caseService.InsertContactPerson(contactPerson);
                    }

                    if (customer.Deleted)
                    {
                        sendActivationMessage = true;
                        customer.Deleted = false;
                    }
                    customer.IsContactPersonAccount = true;
                    await _customerService.UpdateCustomerAsync(customer);
                }

                if (contactPerson != null)
                {
                    await SaveContactPersonCaseMappings(contactPerson, model);

                    if (sendActivationMessage)
                    {
                        //email validation message
                        await _genericAttributeService.SaveAttributeAsync(customer, NopCustomerDefaults.AccountActivationTokenAttribute, Guid.NewGuid().ToString());
                        await _genericAttributeService.SaveAttributeAsync(customer, NopCustomerDefaults.AccountActivationEmailDateAttribute, DateTime.UtcNow);
                        await _workflowMessageService.SendContactPersonInviteEmailMessage(customer, (await _workContext.GetWorkingLanguageAsync()).Id);
                    }
                }

                return RedirectToRoute("ContactInformationEdit", new { contactInformationId = 0 });
            }

            //If we got this far, something failed, redisplay form
            await _caseModelFactory.PrepareContactInformationModel(model, contactInformation: null);

            return View(model);
        }

        public virtual async Task<IActionResult> ContactInformationEdit(int contactInformationId)
        {
            var applicant = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(applicant))
                return Challenge();

            //find contact person (ensure that it belongs to the current customer)
            var contactInformation = await _caseService.GetContactPersonById(contactInformationId);
            if (contactInformation == null || applicant.Id != contactInformation.ApplicantId)
                //address is not found
                return RedirectToRoute("ContactInformations");

            var model = new ContactInformationModel();
            await _caseModelFactory.PrepareContactInformationModel(model, contactInformation: contactInformation);

            return View(model);
        }

        [HttpPost]
        public virtual async Task<IActionResult> ContactInformationEdit(ContactInformationModel model, int contactInformationId, IFormCollection form)
        {
            var applicant = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(applicant))
                return Challenge();

            //find contact person (ensure that it belongs to the current customer)
            var contactInformation = await _caseService.GetContactPersonById(contactInformationId);
            if (contactInformation == null || applicant.Id != contactInformation.ApplicantId)
                //address is not found
                return RedirectToRoute("ContactInformations");

            if (ModelState.IsValid)
            {
                //contactInformation.Customer.Active = model.Active;
                //_caseService.UpdateContactPerson(contactInformation);

                await SaveContactPersonCaseMappings(contactInformation, model);
                return RedirectToRoute("ContactInformationEdit", new { contactInformationId = contactInformationId });
            }

            //If we got this far, something failed, redisplay form
            await _caseModelFactory.PrepareContactInformationModel(model, contactInformation: contactInformation);
            return View(model);
        }

        public virtual async Task<IActionResult> ReSendContactPersonInviteEmail(int contactInformationId)
        {
            var applicant = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(applicant))
                return Challenge();

            //find contact person (ensure that it belongs to the current customer)
            var contactInformation = await _caseService.GetContactPersonById(contactInformationId);
            if (contactInformation == null || applicant.Id != contactInformation.ApplicantId)
                //address is not found
                return RedirectToRoute("ContactInformations");

            var contactPersonCustomer = await _customerService.GetCustomerByIdAsync(contactInformation.CustomerId);

            //email validation message
            await _genericAttributeService.SaveAttributeAsync(contactPersonCustomer, NopCustomerDefaults.AccountActivationTokenAttribute, Guid.NewGuid().ToString());
            await _genericAttributeService.SaveAttributeAsync(contactPersonCustomer, NopCustomerDefaults.AccountActivationEmailDateAttribute, DateTime.UtcNow);
            await _workflowMessageService.SendContactPersonInviteEmailMessage(contactPersonCustomer, (await _workContext.GetWorkingLanguageAsync()).Id);

            return RedirectToRoute("ContactInformationEdit", new { contactInformationId = contactInformationId });
        }

        #endregion

        #region Case Payments

        public virtual async Task<IActionResult> CasePayments()
        {
            var applicant = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(applicant))
                return Challenge();

            //var model = _caseModelFactory.PrepareContactInformationListModel(command);
            return View();
        }

        #endregion

        #region CaseDetail Documents

        public virtual async Task<IActionResult> CaseDocumentSigning(int caseDetailId)
        {
            var applicant = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(applicant))
                return Challenge();

            var caseDetail = await _caseService.GetCaseDetailById(caseDetailId);
            if (caseDetail == null || caseDetail.Deleted || applicant.Id != caseDetail.CustomerId)
                return RedirectToRoute("CaseDetails");

            var model = new CaseDocumentSigningModel();
            await _caseModelFactory.PrepareCaseDocumentSigningModel(model, caseDetail);
            model.CaseStepId = (int)CaseStep.DocumentSigning;

            return View(model);
        }

        [HttpPost]
        public virtual async Task<IActionResult> CaseDocumentSigning(int caseDetailId, CaseDocumentSigningModel model)
        {
            var applicant = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(applicant))
                return Challenge();

            var caseDetail = await _caseService.GetCaseDetailById(caseDetailId);
            if (caseDetail == null || caseDetail.Deleted || applicant.Id != caseDetail.CustomerId)
                return RedirectToRoute("CaseDetails");

            // Validate at least one customer-uploaded document
            var customerDocs = await _caseService.GetAllCaseDetailDownloads(
                caseDetailId: caseDetailId,
                documentTypes: new[] { (int)DocumentUploadType.CustomerUploaded });

            if (!customerDocs.Any())
            {
                ModelState.AddModelError("", await _localizationService
                    .GetResourceAsync("CaseDetail.DocumentSigning.AtLeastOneDocumentRequired"));
                await _caseModelFactory.PrepareCaseDocumentSigningModel(model, caseDetail);
                return View(model);
            }

            // Validate all required documents are signed
            var allSigned = await _caseModelFactory.AllRequiredDocumentsSignedAsync(caseDetailId);
            if (!allSigned)
            {
                ModelState.AddModelError("", await _localizationService
                    .GetResourceAsync("CaseDetail.DocumentSigning.PendingSignatures"));
                await _caseModelFactory.PrepareCaseDocumentSigningModel(model, caseDetail);
                return View(model);
            }

            caseDetail.CaseStepId = (int)CaseStep.DocumentSigning;
            await _caseService.UpdateCaseDetail(caseDetail);

            return await RedirectByCaseStepAsync(caseDetail);
        }

        public virtual async Task<IActionResult> CaseDetailDocuments(int caseDetailId)
        {
            var applicant = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(applicant))
                return Challenge();

            var caseDetail = await _caseService.GetCaseDetailById(caseDetailId);
            if (caseDetail != null && caseDetail.CustomerId != applicant.Id)
                return RedirectToRoute("CaseDetails");

            var searchModel = new CaseDetailDocumentSearchModel();
            searchModel.CaseDetailDocumentModel.CaseDetailId = caseDetailId;
            if (caseDetail != null)
                searchModel.CaseDetailDocumentModel.CaseNumberDetail = caseDetail.CaseNumberDetail;

            return View(searchModel);
        }

        [HttpPost]
        public virtual async Task<IActionResult> CaseDetailDocumentList(CaseDetailDocumentSearchModel searchModel)
        {
            var applicant = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(applicant))
                return Challenge();

            //prepare model
            var model = await _caseModelFactory.PrepareCaseDetailDocumentsListModel(searchModel);
            return Json(model);
        }

        [HttpPost]
        public virtual async Task<IActionResult> CaseDetailDocumentAdd(CaseDetailDocumentModel model)
        {
            var applicant = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(applicant))
                return Challenge();

            //try to get a case with the specified id
            var caseDetail = await _caseService.GetCaseDetailById(model.CaseDetailId);

            var httpPostedFile = Request.Form.Files.FirstOrDefault();
            if (httpPostedFile == null)
            {
                return Json(new
                {
                    success = false,
                    message = "Please select a File to upload First",
                    downloadGuid = Guid.Empty
                });
            }

            var fileBinary = await _downloadService.GetDownloadBitsAsync(httpPostedFile);
            var contentType = httpPostedFile.ContentType;
            var fileName = httpPostedFile.FileName;

            var fileExtension = _fileProvider.GetFileExtension(fileName);
            if (!string.IsNullOrEmpty(fileExtension))
                fileExtension = fileExtension.ToLowerInvariant();

            model.DocumentUploadTypeId = (int)DocumentUploadType.CustomerUploaded;
            await SaveCaseDetailDownload(caseDetail, model, fileBinary, contentType, fileName, fileExtension);

            return Json(new { Result = true });
        }

        [HttpPost]
        public virtual async Task<IActionResult> CaseDetailDocumentUpdate(CaseDetailDocumentModel model)
        {
            var applicant = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(applicant))
                return Challenge();

            //try to get a case with the specified id
            var caseDetailDownload = await _caseService.GetCaseDetailDownloadById(model.Id)
                ?? throw new ArgumentException("No document found with the specified id");

            //caseDetailDownload.Displayname = model.Displayname;
            //caseDetailDownload.Description = model.Description;
            //caseDetailDownload.Accept = model.Accept;
            caseDetailDownload.DisplayOrder = model.DisplayOrder;
            await _caseService.UpdateCaseDetailDownload(caseDetailDownload);

            return Json(new { Result = true });
        }

        [HttpPost]
        public virtual async Task<IActionResult> CaseDetailDocumentDelete(int id)
        {
            var applicant = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(applicant))
                return Challenge();

            var caseDetailDocument = await _caseService.GetCaseDetailDownloadById(id);
            if (caseDetailDocument == null)
                return ErrorJson("No document found with the specified id.");

            if (caseDetailDocument.Accept)
                return ErrorJson("You cannot delete document which is accepted by admin.");

            var caseDetailDocumentDownload = await _downloadService.GetDownloadByIdAsync(caseDetailDocument.DownloadId);
            var filePath = _fileProvider.MapPath(string.Format(NopCasesDefaults.DefaultDocumentFilesPath, applicant.CustomerGuid));
            var fileName = caseDetailDocumentDownload.DownloadGuid + caseDetailDocumentDownload.Extension;
            filePath = _fileProvider.Combine(filePath, fileName);

            if (_fileProvider.FileExists(filePath))
                _fileProvider.DeleteFile(filePath);
            await _caseService.DeleteCaseDetailDownload(caseDetailDocument);
            await _downloadService.DeleteDownloadAsync(caseDetailDocumentDownload);

            if (caseDetailDocument.DocumentUploadTypeId == (int)DocumentUploadType.ProofOfFee) // to make the case fee status pending if the proof document deleted
            {
                var caseDetailFee = (await _caseService.GetAllCaseDetailFees(caseDetailDownloadId: caseDetailDocument.Id)).FirstOrDefault();
                if (caseDetailFee != null)
                {
                    await _caseService.DeleteCaseDetailFee(caseDetailFee);

                    await _caseService.InsertCaseDetailNote(new CaseDetailNote
                    {
                        CaseDetailId = caseDetailDocument.CaseDetailId,
                        Note = "Case fee proof deleted by customer.",
                        DisplayToCustomer = true,
                        CreatedBy = applicant.Id,
                    });
                }
            }

            return new NullJsonResult();
        }

        public virtual async Task<IActionResult> DownloadCaseDetailDocumentFile(int id)
        {
            var currentCustomer = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(currentCustomer))
                return Challenge();

            var caseDetailDocument = await _caseService.GetCaseDetailDownloadById(id);
            if (caseDetailDocument == null || caseDetailDocument.CustomerId != currentCustomer.Id)
                return Content("No document found with the specified id.");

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

            var filePath = _fileProvider.MapPath(string.Format(NopCasesDefaults.DefaultDocumentFilesPath, currentCustomer.CustomerGuid));
            var fileName = download.DownloadGuid + download.Extension;
            filePath = _fileProvider.Combine(filePath, fileName);

            if (!_fileProvider.FileExists(filePath))
                return Content("No document found with the specified path.");

            var fileBinary = await _fileProvider.ReadAllBytesAsync(filePath);
            var contentType = !string.IsNullOrWhiteSpace(download.ContentType) ? download.ContentType : MimeTypes.ApplicationOctetStream;

            var downloadedName = (!string.IsNullOrEmpty(caseDetailDocument.Displayname) ? caseDetailDocument.Displayname : download.Filename)
                + download.Extension;
            return new FileContentResult(fileBinary, contentType)
            {
                FileDownloadName = downloadedName
            };
        }

        public virtual async Task<IActionResult> GenerateCaseDetailDocuments(int id)
        {
            var caseDetail = await _caseService.GetCaseDetailById(id);
            if (caseDetail == null)
                return Content("No case found with the specified id.");

            var currentCustomer = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(currentCustomer) || caseDetail.CustomerId != currentCustomer.Id)
                return Challenge();

            await GenerateCaseDetailDocumentsByTemplates(caseDetail);

            return await this.RedirectToRouteWithFragmentAsync(_urlService, "CaseDetailEdit", "#tab-documents", new { caseDetailId = id });
        }

        public virtual async Task<IActionResult> ReGenerateCaseDetailDocument(int id)
        {
            var caseDetailDownload = await _caseService.GetCaseDetailDownloadById(id);
            if (caseDetailDownload == null)
                return Content("No download found with the specified id.");

            var customer = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(customer) || caseDetailDownload.CustomerId != customer.Id)
                return Content("Document is not related to your account.");

            var caseTemplate = await _caseTemplateService.GetCaseTemplateById(caseDetailDownload.TemplateId);
            if (caseTemplate != null)
            {
                var caseDetail = await _caseService.GetCaseDetailById(caseDetailDownload.CaseDetailId);
                var templateBody = await _caseTemplateService.MapDataWithVariablesOfCaseTemplate(caseTemplate, caseDetail);
                var pdfBytes = await _pdfService.HtmlToBytesForPDFUsingItextSharp(templateBody, (await _storeContext.GetCurrentStoreAsync()).Id);

                if (pdfBytes.Length > 0)
                {
                    var download = await _downloadService.GetDownloadByIdAsync(caseDetailDownload.DownloadId);
                    caseDetailDownload.Displayname = caseTemplate.Name;
                    caseDetailDownload.Accept = true;
                    await _downloadService.SaveCaseDetailDocument(customer, download.DownloadGuid, pdfBytes, "application/pdf", ".pdf");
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
                        customer,
                        _docuSignSettings.ReturnUrl);
                        if (docuSignEnvelope != null)
                        {
                            await _workflowMessageService.SendDocuSignSigningEmailToCustomerMessage(customer,
                                caseDetail, caseDetailDownload, docuSignEnvelope, (await _workContext.GetWorkingLanguageAsync()).Id);
                        }
                    }
                }
            }

            return Json(true);
        }

        #endregion

        #region Case Notes

        [HttpPost]
        public virtual async Task<IActionResult> CaseDetailNoteList(CaseDetailNoteSearchModel searchModel)
        {
            var customer = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(customer))
                return await AccessDeniedJsonAsync();

            //try to get a case with the specified id
            var caseDetail = await _caseService.GetCaseDetailById(searchModel.CaseDetailId)
                ?? throw new ArgumentException("No case found with the specified id");

            //prepare model
            var model = await _caseModelFactory.PrepareCaseDetailNoteListModel(searchModel);

            return Json(model);
        }

        #endregion

    }
}
