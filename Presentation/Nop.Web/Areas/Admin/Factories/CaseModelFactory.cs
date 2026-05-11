using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Core;
using Nop.Core.Domain.Cases;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Messages;
using Nop.Services;
using Nop.Services.Cases;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Directory;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Media;
using Nop.Services.Messages;
using Nop.Services.Payments;
using Nop.Services.Stores;
using Nop.Web.Areas.Admin.Infrastructure.Mapper.Extensions;
using Nop.Web.Areas.Admin.Models.Cases;
using Nop.Web.Framework.Extensions;
using Nop.Web.Framework.Factories;

namespace Nop.Web.Areas.Admin.Factories
{
    /// <summary>
    /// Represents the case model factory implementation
    /// </summary>
    public partial class CaseModelFactory : ICaseModelFactory
    {
        #region Fields

        private readonly IBaseAdminModelFactory _baseAdminModelFactory;
        private readonly ICaseService _caseService;
        private readonly ICaseTemplateService _caseTemplateService;
        private readonly INoteTemplateService _noteTemplateService;
        private readonly IDateTimeHelper _dateTimeHelper;
        private readonly ICustomerService _customerService;
        private readonly IGenericAttributeService _genericAttributeService;
        private readonly ILocalizationService _localizationService;
        private readonly ICountryService _countryService;
        private readonly IStoreService _storeService;
        private readonly IStoreMappingSupportedModelFactory _storeMappingSupportedModelFactory;
        private readonly ILocalizedModelFactory _localizedModelFactory;
        private readonly IMessageTokenProvider _messageTokenProvider;
        private readonly IStateProvinceService _stateProvinceService;
        private readonly IWorkContext _workContext;
        private readonly CaseSettings _caseSettings;
        private readonly IPriceFormatter _priceFormatter;
        private readonly IStoreContext _storeContext;
        private readonly IPaymentService _paymentService;
        private readonly IPaymentPluginManager _paymentPluginManager;
        private readonly IDownloadService _downloadService;
        private readonly IDocuSignService _docuSignService;
        private readonly IUrlService _urlService;

        #endregion

        #region Ctor

        public CaseModelFactory(IBaseAdminModelFactory baseAdminModelFactory,
            ICaseService caseService,
            ICaseTemplateService caseTemplateService,
            INoteTemplateService noteTemplateService,
            IDateTimeHelper dateTimeHelper,
            ICustomerService customerService,
            IGenericAttributeService genericAttributeService,
            ILocalizationService localizationService,
            ICountryService countryService,
            IStoreService storeService,
            IStoreMappingSupportedModelFactory storeMappingSupportedModelFactory,
            ILocalizedModelFactory localizedModelFactory,
            IMessageTokenProvider messageTokenProvider,
            IStateProvinceService stateProvinceService,
            IWorkContext workContext,
            CaseSettings caseSettings,
            IPriceFormatter priceFormatter,
            IStoreContext storeContext,
            IPaymentService paymentService,
            IPaymentPluginManager paymentPluginManager,
            IDownloadService downloadService,
            IDocuSignService docuSignService,
            IUrlService urlService)
        {
            _baseAdminModelFactory = baseAdminModelFactory;
            _caseService = caseService;
            _caseTemplateService = caseTemplateService;
            _noteTemplateService = noteTemplateService;
            _dateTimeHelper = dateTimeHelper;
            _customerService = customerService;
            _genericAttributeService = genericAttributeService;
            _localizationService = localizationService;
            _countryService = countryService;
            _storeService = storeService;
            _storeMappingSupportedModelFactory = storeMappingSupportedModelFactory;
            _localizedModelFactory = localizedModelFactory;
            _messageTokenProvider = messageTokenProvider;
            _stateProvinceService = stateProvinceService;
            _workContext = workContext;
            _caseSettings = caseSettings;
            _priceFormatter = priceFormatter;
            _storeContext = storeContext;
            _paymentService = paymentService;
            _paymentPluginManager = paymentPluginManager;
            _downloadService = downloadService;
            _docuSignService = docuSignService;
            _urlService = urlService;
        }

        #endregion

        #region Utilities

        /// <summary>
        /// Prepare Case detail fee detail model
        /// </summary>
        /// <param name="model">Case Detail fee model</param>
        /// <param name="caseDetail">Case detail entity</param>
        /// <param name="excludeProperties">Whether to exclude populating of some properties of model</param>
        protected virtual async Task PrepareCaseDetailFeeModel(CaseDetailFeeModel model, CaseDetail caseDetail)
        {
            if (model == null)
                throw new ArgumentNullException("model");
            if (caseDetail == null)
                throw new ArgumentNullException("caseDetail");

            var allFees = await _caseService.GetAllCaseDetailFees(caseDetailId: caseDetail.Id);

            // Build fee rows from existing records
            foreach (var fee in allFees)
            {
                var row = new CaseDetailFeeMainModel
                {
                    Id = fee.Id,
                    Percentage = fee.PercentAgeOfFee,
                    Amount = await _priceFormatter.FormatPriceAsync(fee.TransactionFee),
                    Status = await _localizationService.GetLocalizedEnumAsync(fee.CaseFeeStatus),
                    FeeStatusColor = fee.CaseFeeStatus.GetFeeStatusColorClass(),
                    PayType = await _localizationService.GetLocalizedEnumAsync(fee.CaseFeePayType),
                    CaseDetailDownloadId = fee.CaseDetailDownloadId
                };

                if (fee.CaseFeePayTypeId == (int)CaseFeePayType.UploadProof && fee.CaseDetailDownloadId > 0)
                {
                    var doc = await _caseService.GetCaseDetailDownloadById(fee.CaseDetailDownloadId);
                    if (doc != null)
                        row.DisplayName = doc.Displayname;
                }

                model.FeeList.Add(row);
            }

            var requiredPercentage = await _caseService.CaseServiceFeePercentage(caseDetail);
            model.ServiceFee = await _priceFormatter.FormatPriceAsync(CommonHelper.CalculateByPercentage(caseDetail.BailAmount, requiredPercentage));
            model.FillingFee = await _priceFormatter.FormatPriceAsync(_caseSettings.CaseFillingFee);
            model.TotalFee = await _priceFormatter.FormatPriceAsync(_caseSettings.CaseFillingFee + CommonHelper.CalculateByPercentage(caseDetail.BailAmount, requiredPercentage));
            model.TotalFeePaid = await _priceFormatter.FormatPriceAsync(allFees.GetTotalPaidServiceFeeAmount());

            var totalRequiredServiceFee = CommonHelper.CalculateByPercentage(caseDetail.BailAmount, requiredPercentage);
            var totalPaidServiceFee = allFees.GetPaidServiceFeeAmount();
            var remainingServiceFee = Math.Max(0, totalRequiredServiceFee - totalPaidServiceFee);
            model.RemainingServiceFee = await _priceFormatter.FormatPriceAsync(remainingServiceFee);

            // Pending row if remaining fee is due
            var paidPercentage = allFees.GetPaidPercentage();
            var remainingPercentage = Math.Max(0, requiredPercentage - paidPercentage);
            if (remainingPercentage > 0)
            {
                var remainingAmount = CommonHelper.CalculateByPercentage(caseDetail.BailAmount, remainingPercentage);
                if (!allFees.HasActiveFilingFee())
                {
                    remainingAmount += _caseSettings.CaseFillingFee;
                }

                model.FeeList.Add(new CaseDetailFeeMainModel
                {
                    Percentage = remainingPercentage,
                    Amount = await _priceFormatter.FormatPriceAsync(remainingAmount),
                    Status = await _localizationService.GetLocalizedEnumAsync(CaseFeeStatus.Pending, null),
                    FeeStatusColor = CaseFeeStatus.Pending.GetFeeStatusColorClass(),
                    PayType = string.Empty
                });
            }

            // Status display — based on latest record
            var overallStatus = allFees.GetOverallFeeStatus(remainingPercentage);
            model.FeeStatusId = (int)overallStatus;
            model.FeeStatus = await _localizationService.GetLocalizedEnumAsync(overallStatus, null);
        }

        /// <summary>
        /// Prepare Case detail fee detail model
        /// </summary>
        /// <param name="model">Case Detail fee model</param>
        /// <param name="caseDetail">Case detail entity</param>
        protected virtual async Task PrepareCaseDetailFeeBasicModel(CaseDetailFeeModel model, CaseDetail caseDetail)
        {
            if (model == null)
                throw new ArgumentNullException("model");
            if (caseDetail == null)
                throw new ArgumentNullException("caseDetail");

            var allFees = await _caseService.GetAllCaseDetailFees(caseDetailId: caseDetail.Id);
            var requiredPercentage = await _caseService.CaseServiceFeePercentage(caseDetail);
            var paidPercentage = allFees.GetPaidPercentage();
            var remainingPercentage = Math.Max(0, requiredPercentage - paidPercentage);

            model.TotalFee = await _priceFormatter.FormatPriceAsync(_caseSettings.CaseFillingFee + CommonHelper.CalculateByPercentage(caseDetail.BailAmount, requiredPercentage));
            model.TotalFeePaid = await _priceFormatter.FormatPriceAsync(allFees.GetTotalPaidServiceFeeAmount());

            // Status display — based on latest record
            var overallStatus = allFees.GetOverallFeeStatus(remainingPercentage);
            model.FeeStatusId = (int)overallStatus;
            model.FeeStatus = await _localizationService.GetLocalizedEnumAsync(overallStatus, null);
        }

        #endregion

        #region Methods

        /// <summary>
        /// Prepare case detail search model
        /// </summary>
        /// <param name="searchModel">Case detail search model</param>
        /// <returns>Case detail search model</returns>
        public virtual async Task<CaseDetailSearchModel> PrepareCaseDetailSearchModel(CaseDetailSearchModel searchModel)
        {
            if (searchModel == null)
                throw new ArgumentNullException(nameof(searchModel));

            await _baseAdminModelFactory.PrepareStatusOptions(searchModel.AvailableActiveOptions);

            //prepare "archived" filter (0 - all; 1 - archived only; 2 - unarchived only)
            searchModel.AvailableArchivedOptions.Add(new SelectListItem
            {
                Value = "0",
                Text = await _localizationService.GetResourceAsync("Admin.CaseDetail.List.SearchArchived.All")
            });
            searchModel.AvailableArchivedOptions.Add(new SelectListItem
            {
                Value = "1",
                Text = await _localizationService.GetResourceAsync("Admin.CaseDetail.List.SearchArchived.ArchivedOnly")
            });
            searchModel.AvailableArchivedOptions.Add(new SelectListItem
            {
                Value = "2",
                Text = await _localizationService.GetResourceAsync("Admin.CaseDetail.List.SearchArchived.UnArchivedOnly")
            });

            await _baseAdminModelFactory.PrepareCaseStatuses(searchModel.AvailableCaseStatuses);

            //prepare page parameters
            searchModel.SetGridPageSize();

            return searchModel;
        }

        /// <summary>
        /// Prepare paged case detail list model
        /// </summary>
        /// <param name="searchModel">Case detail search model</param>
        /// <returns>Case detail list model</returns>
        public virtual async Task<CaseDetailListModel> PrepareCaseDetailListModel(CaseDetailSearchModel searchModel)
        {
            if (searchModel == null)
                throw new ArgumentNullException(nameof(searchModel));

            var startDateValue = !searchModel.CreatedFromUtc.HasValue ? null
                : (DateTime?)_dateTimeHelper.ConvertToUtcTime(searchModel.CreatedFromUtc.Value, await _dateTimeHelper.GetCurrentTimeZoneAsync());
            var endDateValue = !searchModel.CreatedToUtc.HasValue ? null
                : (DateTime?)_dateTimeHelper.ConvertToUtcTime(searchModel.CreatedToUtc.Value, await _dateTimeHelper.GetCurrentTimeZoneAsync()).AddDays(1);

            //var customerRole = _customerService.GetCustomerRoleBySystemName(NopCustomerDefaults.DefendantsRoleName);
            //var overrideArchived = searchModel.ArchivedId == 0 ? null : (bool?)(searchModel.ArchivedId == 1);
            var overrideActive = searchModel.ActiveId == 0 ? null : (bool?)(searchModel.ActiveId == 1);

            var contactPersonId = 0;
            if (searchModel.ApplicantId > 0)
            {
                var applicant = await _customerService.GetCustomerByIdAsync(searchModel.ApplicantId);
                if (applicant.IsContactPersonAccount)
                {
                    contactPersonId = applicant.Id;
                }
            }

            var allLocalizedCollateralTypes = await CaseDetailExtensions.GetAllLocalizedCollateralTypesAsync(_localizationService);

            //get case detail list
            var caseDetails = await _caseService.GetAllCaseDetails(
                applicantId: searchModel.ApplicantId,
                applicantName: searchModel.ApplicantName,
                defendantName: searchModel.DefendantName,
                createdFromUtc: startDateValue,
                createdToUtc: endDateValue,
                archived: searchModel.Archived,
                active: overrideActive,
                caseStatusId: searchModel.CaseStatusId,
                pageIndex: searchModel.Page - 1,
                pageSize: searchModel.PageSize,
                contactPersonCustomerId: contactPersonId,
                caseNumber: CommonHelper.GetOnlyAlphanumericString(searchModel.CaseNumber));

            //prepare list model
            var model = new CaseDetailListModel
            {
                Data = await caseDetails.SelectAwait(async caseDetail =>
                {
                    var applicant = await _customerService.GetCustomerByIdAsync(caseDetail.CustomerId);
                    var caseDetailModel = new CaseDetailModel()
                    {
                        Id = caseDetail.Id,
                        CaseNumberDetail = caseDetail.CaseNumberDetail,
                        CaseNumber = caseDetail.CaseNumber,
                        BailAmountValue = await _priceFormatter.FormatPriceAsync(caseDetail.BailAmount),
                        CustomerId = caseDetail.CustomerId,
                        Active = caseDetail.Active,
                        CreatedOnUtc = caseDetail.CreatedOnUtc,
                        ClosedOnUtc = caseDetail.ClosedOnUtc,
                    };

                    var caseCollateralTypes = await _caseService.GetCaseDetailCollateralTypesByCaseDetailId(caseDetail.Id);
                    caseDetailModel.CollateralType = caseDetail.GetCollateralTypesText(caseCollateralTypes, allLocalizedCollateralTypes);

                    caseDetailModel.ApplicantName = await _customerService.GetCustomerFullNameAsync(applicant);
                    caseDetailModel.ApplicantEmail = applicant.Email;

                    var defendantInfo = await _caseService.GetDefendantInformationByCaseDetailId(caseDetail.Id);
                    if (defendantInfo != null)
                    {
                        var defendantCustomer = await _customerService.GetCustomerByIdAsync(defendantInfo.CustomerId);
                        caseDetailModel.DefendantInfo.FullName = await _customerService.GetCustomerFullNameAsync(defendantCustomer);
                    }

                    var caseDetailPaymentOverview = await _caseService.GetCaseDetailPaymentOverview(caseDetail.Id);
                    caseDetailModel.PaymentDetail.AuthorizedPayment = await _priceFormatter.FormatPriceAsync(caseDetailPaymentOverview.TotalPaidAmount);

                    await PrepareCaseDetailFeeBasicModel(caseDetailModel.CaseDetailFee, caseDetail);

                    return caseDetailModel;
                }).ToListAsync(),
                Total = caseDetails.TotalCount
            };

            return model;
        }

        /// <summary>
        /// Prepare Case detail model
        /// </summary>
        /// <param name="model">Case detail model</param>
        /// <param name="caseDetail">Case detail</param>
        /// <returns>Case detail model</returns>
        public virtual async Task<CaseDetailModel> PrepareCaseDetailModel(CaseDetailModel model, CaseDetail caseDetail)
        {
            //fill in model values from the entity
            if (caseDetail != null)
            {
                model = model ?? new CaseDetailModel();
                model.Id = caseDetail.Id;
                model.CustomerId = caseDetail.CustomerId;
                model.CaseNumber = caseDetail.CaseNumber;
                model.CaseNumberDetail = caseDetail.CaseNumberDetail;
                model.Archived = caseDetail.Archived;
                model.CaseStatusId = caseDetail.CaseStatusId;
                model.Active = caseDetail.Active;
                model.ClosedOnUtc = caseDetail.ClosedOnUtc;
                model.CreatedOnUtc = caseDetail.CreatedOnUtc;
                model.UpdatedOnUtc = caseDetail.UpdatedOnUtc;
                model.BailAmount = caseDetail.BailAmount;
                model.BailAmountValue = await _priceFormatter.FormatPriceAsync(caseDetail.BailAmount);

                var allLocalizedCollateralTypes = await CaseDetailExtensions.GetAllLocalizedCollateralTypesAsync(_localizationService);

                var caseCollateralTypes = await _caseService.GetCaseDetailCollateralTypesByCaseDetailId(caseDetail.Id);
                model.SelectedCollateralTypeIds = caseCollateralTypes.Select(cd => cd.CollateralTypeId).ToList();
                model.CollateralType = caseDetail.GetCollateralTypesText(caseCollateralTypes, allLocalizedCollateralTypes);

                var applicant = await _customerService.GetCustomerByIdAsync(model.CustomerId);
                model.ApplicantInfo.CustomerId = applicant.Id;
                model.ApplicantInfo.Email = applicant.Email;
                model.ApplicantInfo.FirstName = applicant.FirstName;
                model.ApplicantInfo.LastName = applicant.LastName;
                model.ApplicantInfo.Phone = applicant.Phone;
                model.ApplicantInfo.StreetAddress = applicant.StreetAddress;
                var country = await _countryService.GetCountryByIdAsync(applicant.CountryId);
                if (country != null)
                {
                    model.ApplicantInfo.Country = await _localizationService.GetLocalizedAsync(country, c => c.Name);
                }

                //defendant information
                var defendantInfo = await _caseService.GetDefendantInformationByCaseDetailId(caseDetail.Id);
                if (defendantInfo != null)
                {
                    var defendantCustomer = await _customerService.GetCustomerByIdAsync(defendantInfo.CustomerId);
                    model.DefendantInfo.CustomerId = defendantInfo.CustomerId;
                    model.DefendantInfo.DetnetionCenter = defendantInfo.DetnetionCenter;
                    model.DefendantInfo.Email = defendantCustomer.Email;
                    model.DefendantInfo.FirstName = defendantCustomer.FirstName;
                    model.DefendantInfo.LastName = defendantCustomer.LastName;
                    model.DefendantInfo.Phone = defendantCustomer.Phone;
                    model.DefendantInfo.StreetAddress = defendantCustomer.StreetAddress;
                    model.DefendantInfo.City = defendantCustomer.City;
                    model.DefendantInfo.ZipPostalCode = defendantCustomer.ZipPostalCode;

                    var dateOfBirth = defendantCustomer.DateOfBirth;
                    if (dateOfBirth.HasValue)
                    {
                        model.DefendantInfo.DateOfBirthDay = dateOfBirth.Value.Day;
                        model.DefendantInfo.DateOfBirthMonth = dateOfBirth.Value.Month;
                        model.DefendantInfo.DateOfBirthYear = dateOfBirth.Value.Year;
                    }

                    var stateProvince = await _stateProvinceService.GetStateProvinceByIdAsync(defendantCustomer.StateProvinceId);
                    if (stateProvince != null)
                        model.DefendantInfo.StateProvinceName = await _localizationService.GetLocalizedAsync(stateProvince, c => c.Name);

                    var defendantCountry = await _countryService.GetCountryByIdAsync(defendantCustomer.CountryId);
                    if (defendantCountry != null)
                        model.DefendantInfo.CountryName = await _localizationService.GetLocalizedAsync(defendantCountry, c => c.Name);

                    var defendantBirthCountry = await _countryService.GetCountryByIdAsync(defendantInfo.BirthCountryId);
                    if (defendantBirthCountry != null)
                        model.DefendantInfo.BirthCountryName = await _localizationService.GetLocalizedAsync(defendantBirthCountry, c => c.Name);
                }

                var caseDetailPaymentOverview = await _caseService.GetCaseDetailPaymentOverview(caseDetail.Id);
                if (caseDetailPaymentOverview != null)
                {
                    model.PaymentDetail.AuthorizedPayment = await _priceFormatter.FormatPriceAsync(caseDetailPaymentOverview.TotalAuthorizedAmount);

                    if (caseDetail.IsCreditCardCollateralType(caseCollateralTypes))
                    {
                        model.PaymentDetail.AuthorizedPaymentWithoutTax = await _priceFormatter.FormatPriceAsync(caseDetailPaymentOverview.TotalAuthorizedAmountWithoutTax);
                        model.PaymentDetail.AuthorizedTransactionTax = await _priceFormatter.FormatPriceAsync(caseDetailPaymentOverview.TotalAuthorizedTax);

                        model.CanAddAuthorizePayment = caseDetailPaymentOverview.PendingAmount > 0;
                    }
                }

                if (caseDetail.IsMortgageCollateralType(caseCollateralTypes))
                {
                    var mortgageDetail = await _caseService.GetMortgageDetailByCaseDetailId(caseDetail.Id);
                    if (mortgageDetail != null)
                    {
                        model.MortgageDetail.StreetAddress = mortgageDetail.StreetAddress;
                        model.MortgageDetail.StateId = mortgageDetail.StateId;
                        model.MortgageDetail.City = mortgageDetail.City;
                        model.MortgageDetail.County = mortgageDetail.County;
                        model.MortgageDetail.ZipPostalCode = mortgageDetail.ZipPostalCode;
                        model.MortgageDetail.NameOnMortgage = mortgageDetail.NameOnMortgage;
                        model.MortgageDetail.IndemnitorOne = mortgageDetail.IndemnitorOne;
                        model.MortgageDetail.IndemnitorTwo = mortgageDetail.IndemnitorTwo;
                        model.MortgageDetail.CurrentBalance = mortgageDetail.CurrentBalance;
                        model.MortgageDetail.CurrentBalanceValue = await _priceFormatter.FormatPriceAsync(mortgageDetail.CurrentBalance);

                        var mortgageState = await _stateProvinceService.GetStateProvinceByIdAsync(mortgageDetail.StateId);
                        if (mortgageState != null)
                        {
                            model.MortgageDetail.StateName = await _localizationService.GetLocalizedAsync(mortgageState, c => c.Name);
                        }
                    }
                }

                await PrepareCaseDetailFeeModel(model.CaseDetailFee, caseDetail);
            }

            await _baseAdminModelFactory.PrepareCaseStatuses(model.AvailableCaseStatuses, withSpecialDefaultItem: false);
            model.AddCaseDetailNoteModel.DisplayToCustomer = true;
            model.CaseDetailNoteSearchModel.ShowSystemGenerated = true;
            return model;
        }

        /// <summary>
        /// Prepare Case detail bail bond model
        /// </summary>
        /// <param name="model">Case detail add model</param>
        /// <param name="caseDetail">Case detail entity</param>
        public virtual async Task<CaseDetailCreditCardModel> PrepareCaseDetailCreditCardModel(CaseDetailCreditCardModel model, CaseDetail caseDetail)
        {
            if (model == null)
                throw new ArgumentNullException("model");

            model.CaseDetailId = caseDetail.Id;
            model.CaseNumber = caseDetail.CaseNumber;
            model.CustomerId = caseDetail.CustomerId;

            var paymentMethod = await _paymentPluginManager.LoadPluginBySystemNameAsync(CoreConstants.AuthorizeNetPaymentMethodSystemName);
            if (paymentMethod != null)
            {
                model.PaymentViewComponentName = paymentMethod.GetPublicViewComponent();
                model.BailAmount = caseDetail.BailAmount;

                //model.AuthorizeAmount = _caseService.GetCaseDetailPendingBailAmountToAuthorize(caseDetail); 
                // load pending amount in this
                var caseDetailPaymentOverview = await _caseService.GetCaseDetailPaymentOverview(caseDetail.Id);
                model.PendingAuthorizeAmount = await _priceFormatter.FormatPriceAsync(caseDetailPaymentOverview.PendingAmount);
            }

            return model;
        }

        /// <summary>
        /// Prepare Case detail fee main model
        /// </summary>
        /// <param name="model">Case Detail fee model</param>
        /// <param name="fee">Case detail fee entity</param>
        /// <param name="caseDetail">Case detail entity</param>
        public virtual async Task PrepareCaseDetailFeeMainModel(CaseDetailFeeMainModel model, CaseDetailFee fee, CaseDetail caseDetail)
        {
            if (model == null)
                throw new ArgumentNullException("model");
            if (fee == null)
                throw new ArgumentNullException("fee");

            model.Id = fee.Id;
            model.CaseDetailId = caseDetail.Id;
            model.Percentage = fee.PercentAgeOfFee;
            model.Amount = await _priceFormatter.FormatPriceAsync(fee.TransactionFee);
            model.StatusId = fee.CaseFeeStatusId;
            model.Status = await _localizationService.GetLocalizedEnumAsync(fee.CaseFeeStatus);
            model.CaseFeePayTypeId = fee.CaseFeePayTypeId;
            model.PayType = await _localizationService.GetLocalizedEnumAsync(fee.CaseFeePayType);

            model.CaseDetailDownloadId = fee.CaseDetailDownloadId;
            if (fee.CaseFeePayTypeId == (int)CaseFeePayType.UploadProof && fee.CaseDetailDownloadId > 0)
            {
                var doc = await _caseService.GetCaseDetailDownloadById(fee.CaseDetailDownloadId);
                if (doc != null)
                    model.DisplayName = doc.Displayname;
            }

            await _baseAdminModelFactory.PrepareCaseFeeStatuses(model.AvailableCaseFeeStatuses, false);
        }

        /// <summary>
        /// Prepare Case detail payment proof model
        /// </summary>
        /// <param name="model">Payment proof model</param>
        /// <param name="caseDetail">Case detail entity</param>
        /// <param name="casePaymentProof">Case payment proof entity</param>
        public virtual async Task PrepareCaseDetailPaymentProofModel(CaseDetailPaymentProofModel model, CaseDetail caseDetail, CaseDetailPaymentProof casePaymentProof)
        {
            if (model == null)
                throw new ArgumentNullException("model");

            if (caseDetail != null)
            {
                model.CaseDetailId = caseDetail.Id;
                model.CustomerId = caseDetail.CustomerId;

                if (casePaymentProof != null)
                {
                    model.CasePaymentProofTypeId = casePaymentProof.CasePaymentProofTypeId;
                    model.PaymentAmount = casePaymentProof.PaymentAmount;
                    model.CaseDetailDownloadId = casePaymentProof.CaseDetailDownloadId;
                    model.CasePaymentProofStatusId = casePaymentProof.CasePaymentProofStatusId;

                    if (casePaymentProof.CaseDetailDownloadId > 0)
                    {
                        var caseDetailDocument = await _caseService.GetCaseDetailDownloadById(casePaymentProof.CaseDetailDownloadId);
                        if (caseDetailDocument != null)
                        {
                            model.DisplayName = caseDetailDocument.Displayname;
                        }
                    }
                }

                await _baseAdminModelFactory.PrepareCasePaymentProofStatuses(model.AvailableCasePaymentProofStatuses, withSpecialDefaultItem: false);

                var caseCollateralTypes = await _caseService.GetCaseDetailCollateralTypesByCaseDetailId(caseDetail.Id);

                var withSpecialDefaultItem = false;
                var allowedCasePaymentProofTypes = caseDetail.AllowedCasePaymentProofTypes(caseCollateralTypes);
                if (allowedCasePaymentProofTypes.Count > 1)
                {
                    withSpecialDefaultItem = true;
                }
                var excludeCasePaymentProofTypes = caseDetail.NotAllowedCasePaymentProofTypes(caseCollateralTypes);
                await _baseAdminModelFactory.PrepareCasePaymentProofTypes(model.AvailableCasePaymentProofTypes,
                    withSpecialDefaultItem: withSpecialDefaultItem, defaultItemText: await _localizationService.GetResourceAsync("Admin.Common.Select"), valuesToExclude: excludeCasePaymentProofTypes);
            }
        }

        /// <summary>
        /// Prepare the case payment proof list model
        /// </summary>
        /// <param name="searchModel">Case payment proof search model</param>
        /// <returns>Case payment proof list model</returns>
        public virtual async Task<CaseDetailPaymentProofListModel> PrepareCaseDetailPaymentProofListModel(CaseDetailPaymentProofSearchModel searchModel)
        {
            var applicant = await _workContext.GetCurrentCustomerAsync();
            var paymentProofs = await _caseService.GetAllCaseDetailPaymentProofs(
                caseDetailId: searchModel.CaseDetailId,
                pageIndex: searchModel.Page - 1,
                pageSize: searchModel.PageSize);

            //prepare list model
            var model = new CaseDetailPaymentProofListModel
            {
                Data = await paymentProofs.SelectAwait(async paymentProof =>
                {
                    var paymentProofModel = new CaseDetailPaymentProofModel()
                    {
                        Id = paymentProof.Id,
                        CustomerId = paymentProof.CustomerId,
                        CaseDetailId = paymentProof.CaseDetailId,
                        CasePaymentProofTypeId = paymentProof.CasePaymentProofTypeId,
                        CasePaymentProofType = await _localizationService.GetLocalizedEnumAsync(paymentProof.CasePaymentProofType),
                        CasePaymentProofStatusId = paymentProof.CasePaymentProofStatusId,
                        CasePaymentProofStatus = await _localizationService.GetLocalizedEnumAsync(paymentProof.CasePaymentProofStatus),
                        PaymentAmount = paymentProof.PaymentAmount,
                        PaymentAmountStr = await _priceFormatter.FormatPriceAsync(paymentProof.PaymentAmount, true, false),
                        CaseDetailFeeId = paymentProof.CaseDetailFeeId
                    };

                    if (paymentProof.CaseDetailDownloadId > 0)
                    {
                        var caseDetailDocument = await _caseService.GetCaseDetailDownloadById(paymentProof.CaseDetailDownloadId);
                        if (caseDetailDocument != null)
                        {
                            paymentProofModel.CaseDetailDownloadId = paymentProof.CaseDetailDownloadId;
                            paymentProofModel.DisplayName = caseDetailDocument.Displayname;
                        }
                    }

                    var customer = await _customerService.GetCustomerByIdAsync(paymentProof.CustomerId);
                    if (customer != null)
                        paymentProofModel.CustomerFullName = await _customerService.GetCustomerFullNameAsync(customer);

                    return paymentProofModel;
                }).ToListAsync(),
                Total = paymentProofs.TotalCount
            };

            return model;
        }

        /// <summary>
        /// Prepare compose an email model
        /// </summary>
        /// <param name="model">Compose an email model</param>
        /// <param name="caseDetail">Case detail</param>
        /// <returns>Compose an email model</returns>
        public virtual async Task<ComposeAnEmailModel> PrepareComposeAnEmail(ComposeAnEmailModel model, CaseDetail caseDetail, MessageTemplate messageTemplates)
        {
            if (caseDetail != null)
            {
                model.CaseId = caseDetail.Id;

                var applicant = await _customerService.GetCustomerByIdAsync(caseDetail.CustomerId);
                model.To = applicant.Email;

                model.Subject = messageTemplates.Subject;
                model.Subject = model.Subject.Replace("%Store.Name%", await _localizationService.GetLocalizedAsync((await _storeContext.GetCurrentStoreAsync()), x => x.Name));
            }

            return model;
        }

        /// <summary>
        /// Prepare paged note template list model
        /// </summary>
        /// <param name="searchModel">Locale resource search model</param>
        /// <returns>Note template list model</returns>
        public virtual async Task<NoteTemplateListModel> PrepareNoteTemplateListModel(NoteTemplateSearchModel searchModel)
        {
            if (searchModel == null)
                throw new ArgumentNullException(nameof(searchModel));

            //get note Templates
            var noteTemplates = await _noteTemplateService.GetAllNoteTemplates(searchModel.NoteName, pageIndex: searchModel.Page - 1, pageSize: searchModel.PageSize);

            //prepare list model
            var model = new NoteTemplateListModel
            {
                //fill in model values from the entity
                Data = await noteTemplates.SelectAwait(async note =>
                {
                    var noteTemplate = new NoteTemplateModel
                    {
                        Id = note.Id,
                        Name = note.Name,
                        Note = note.Note,
                        CreatedOnUtc = note.CreatedOnUtc,
                        UpdatedOnUtc = note.UpdatedOnUtc,
                    };

                    var customer = await _customerService.GetCustomerByIdAsync(note.UpdatedBy);
                    if (customer != null)
                        noteTemplate.UpdatedBy = customer.Email;

                    return noteTemplate;
                }).ToListAsync(),
                Total = noteTemplates.TotalCount
            };

            return model;
        }

        /// <summary>
        /// Prepare paged case detail notes list model
        /// </summary>
        /// <param name="searchModel">Locale resource search model</param>
        /// <returns>Case detail notes list model</returns>
        public virtual async Task<CaseDetailNoteListModel> PrepareCaseDetailNoteListModel(CaseDetailNoteSearchModel searchModel)
        {
            if (searchModel == null)
                throw new ArgumentNullException(nameof(searchModel));

            //get case detail notes
            var notes = await _caseService.GetAllCaseDetailNotes(caseDetailId: searchModel.CaseDetailId,
                pageIndex: searchModel.Page - 1,
                pageSize: searchModel.PageSize,
                showSystemGenerated: searchModel.ShowSystemGenerated);

            //prepare list model
            var model = new CaseDetailNoteListModel
            {
                //fill in model values from the entity
                Data = await notes.SelectAwait(async note =>
                {
                    var caseNote = new CaseDetailNoteModel
                    {
                        CaseDetailId = note.CaseDetailId,
                        Id = note.Id,
                        Note = note.Note,
                        DisplayToCustomer = note.DisplayToCustomer,
                        CreatedOn = note.CreatedOnUtc,
                    };

                    if (note.CreatedBy > 0)
                    {
                        var customer = await _customerService.GetCustomerByIdAsync(note.CreatedBy);
                        if (customer != null)
                            caseNote.CreatedBy = await _customerService.GetCustomerFullNameAsync(customer);
                    }
                    if (string.IsNullOrWhiteSpace(caseNote.CreatedBy))
                    {
                        caseNote.CreatedBy = "System";
                    }

                    return caseNote;
                }).ToListAsync(),
                Total = notes.TotalCount
            };

            return model;
        }

        /// <summary>
        /// Prepare paged case detail contacts list model
        /// </summary>
        /// <param name="searchModel">Locale resource search model</param>
        /// <returns>Case detail contacts list model</returns>
        public virtual async Task<CaseDetailContactListModel> PrepareCaseDetailContactListModel(CaseDetailContactSearchModel searchModel)
        {
            if (searchModel == null)
                throw new ArgumentNullException(nameof(searchModel));

            //get note Templates
            var contacts = await _caseService.GetAllContactPersons(applicantId: searchModel.ApplicantId,
                pageIndex: searchModel.Page - 1, pageSize: searchModel.PageSize);

            //prepare list model
            var model = new CaseDetailContactListModel
            {
                //fill in model values from the entity
                Data = await contacts.SelectAwait(async contact =>
                {
                    var caseDetailContact = new CaseDetailContactModel
                    {
                        Id = contact.Id,
                        CustomerId = contact.CustomerId,
                    };

                    var customer = await _customerService.GetCustomerByIdAsync(contact.CustomerId);
                    caseDetailContact.FullName = await _customerService.GetCustomerFullNameAsync(customer);
                    caseDetailContact.Email = customer.Email;
                    caseDetailContact.Phone = customer.Phone;

                    return caseDetailContact;
                }).ToListAsync(),
                Total = contacts.TotalCount
            };

            return model;
        }

        /// <summary>
        /// Prepare case template search model
        /// </summary>
        /// <param name="searchModel">Case template search model</param>
        /// <returns>Case template search model</returns>
        public virtual async Task<CaseTemplateSearchModel> PrepareCaseTemplateSearchModel(CaseTemplateSearchModel searchModel)
        {
            if (searchModel == null)
                throw new ArgumentNullException(nameof(searchModel));

            //prepare available stores
            await _baseAdminModelFactory.PrepareStoresAsync(searchModel.AvailableStores);
            await _baseAdminModelFactory.PrepareStatusOptions(searchModel.AvailableActiveOptions);

            await _baseAdminModelFactory.PrepareCaseTemplateDocumentType(searchModel.AvailableDocumentTypes);

            // load only USA States
            var country = await _countryService.GetCountryByThreeLetterIsoCodeAsync("USA");
            var countryId = country != null ? country.Id : 0;
            await _baseAdminModelFactory.PrepareStatesAndProvincesAsync(items: searchModel.AvailableStates,
                countryId: countryId, defaultItemText: await _localizationService.GetResourceAsync("Admin.Common.AllStates"));

            //prepare page parameters
            searchModel.SetGridPageSize();

            return searchModel;
        }

        /// <summary>
        /// Prepare paged case template list model
        /// </summary>
        /// <param name="searchModel">Case template search model</param>
        /// <returns>Case template list model</returns>
        public virtual async Task<CaseTemplateListModel> PrepareCaseTemplateListModel(CaseTemplateSearchModel searchModel)
        {
            if (searchModel == null)
                throw new ArgumentNullException(nameof(searchModel));

            var overrideActive = searchModel.ActiveId == 0 ? null : (bool?)(searchModel.ActiveId == 1);

            //get message templates
            var caseTemplates = await _caseTemplateService.GetAllCaseTemplates(
                name: searchModel.TemplateName,
                storeId: searchModel.SearchStoreId,
                isActive: overrideActive,
                documentTypeId: searchModel.SearchDocumentTypeId,
                stateId: searchModel.SearchStateId,
                pageIndex: searchModel.Page - 1,
                pageSize: searchModel.PageSize);

            //prepare store names (to avoid loading for each message template)
            var stores = await _storeService.GetAllStoresAsync();

            //prepare list model
            var model = new CaseTemplateListModel
            {
                Data = await caseTemplates.SelectAwait(async caseTemplate =>
                {
                    //fill in model values from the entity
                    var caseTemplateModel = caseTemplate.ToModel<CaseTemplateModel>();

                    //fill in additional values (not existing in the entity)
                    var storeNames = stores.Select(store => store.Name);
                    if (caseTemplate.LimitedToStores)
                    {
                        await _storeMappingSupportedModelFactory.PrepareModelStoresAsync(caseTemplateModel, caseTemplate, false);
                        storeNames = stores.Where(store => caseTemplateModel.SelectedStoreIds.Contains(store.Id)).Select(store => store.Name);
                    }

                    caseTemplateModel.ListOfStores = string.Join(", ", storeNames);

                    if (caseTemplate.StateId > 0)
                    {
                        var stateProvince = await _stateProvinceService.GetStateProvinceByIdAsync(caseTemplate.StateId);
                        if (stateProvince != null)
                            caseTemplateModel.StateProvinceName = await _localizationService.GetLocalizedAsync(stateProvince, entity => entity.Name);
                    }
                    else
                    {
                        caseTemplateModel.StateProvinceName = await _localizationService.GetResourceAsync("Admin.Common.AllStates");
                    }

                    var caseTemplateDocTypes = await _caseTemplateService.GetCaseTemplateDocumentTypesByCaseTemplateId(caseTemplate.Id);
                    if (caseTemplateDocTypes.Count() > 0)
                    {
                        foreach (var ct in caseTemplateDocTypes.Where(x => (searchModel.SearchDocumentTypeId == 0 || x.DocumentTypeId == searchModel.SearchDocumentTypeId)))
                            caseTemplateModel.DocumentTypeNames += await _localizationService.GetLocalizedEnumAsync(ct.DocumentType) + ",";
                        caseTemplateModel.DocumentTypeNames = caseTemplateModel.DocumentTypeNames.TrimEnd(',');
                    }

                    return caseTemplateModel;
                }).ToListAsync(),
                Total = caseTemplates.TotalCount
            };

            return model;
        }

        /// <summary>
        /// Prepare case template model
        /// </summary>
        /// <param name="model">Case template model</param>
        /// <param name="messageTemplate">Case template</param>
        /// <param name="excludeProperties">Whether to exclude populating of some properties of model</param>
        /// <returns>Case template model</returns>
        public virtual async Task<CaseTemplateModel> PrepareCaseTemplateModel(CaseTemplateModel model,
            CaseTemplate messageTemplate, bool excludeProperties = false)
        {
            Func<CaseTemplateLocalizedModel, int, Task> localizedModelConfiguration = null;

            if (messageTemplate != null)
            {
                //fill in model values from the entity
                model = model ?? messageTemplate.ToModel<CaseTemplateModel>();

                //define localized model configuration action
                localizedModelConfiguration = async (locale, languageId) =>
                {
                    locale.Body = await _localizationService.GetLocalizedAsync(messageTemplate, entity => entity.Body, languageId, false, false);
                };

                model.SelectedDocumentTypeIds = (await _caseTemplateService.GetCaseTemplateDocumentTypesByCaseTemplateId(messageTemplate.Id))
                        .Select(cd => cd.DocumentTypeId).ToList();
            }

            //prepare localized models
            if (!excludeProperties)
                model.Locales = await _localizedModelFactory.PrepareLocalizedModelsAsync(localizedModelConfiguration);

            //prepare available stores
            await _storeMappingSupportedModelFactory.PrepareModelStoresAsync(model, messageTemplate, excludeProperties);

            var allowedTokens = await _messageTokenProvider.GetListOfAllowedTokensAsync(new[] { TokenGroupNames.CaseTemplateTokens, TokenGroupNames.ApplicantTokens,
                TokenGroupNames.DefendantTokens, TokenGroupNames.CaseFeeTokens, TokenGroupNames.CaseMortgageTokens });
            model.AllowedTokens = string.Join(',', allowedTokens.ToArray());

            // load only USA States
            var country = await _countryService.GetCountryByThreeLetterIsoCodeAsync("USA");
            var countryId = country != null ? country.Id : 0;
            model.CountryId = countryId;
            var availableStates = await _stateProvinceService.GetStateProvincesByCountryIdAsync(countryId, showHidden: true);
            foreach (var state in availableStates)
            {
                model.AvailableStates.Add(new SelectListItem { Value = state.Id.ToString(), Text = state.Name });
            }
            await _baseAdminModelFactory.PrepareStatesAndProvincesAsync(items: model.AvailableStates, countryId: countryId, defaultItemText: await _localizationService.GetResourceAsync("Admin.Common.AllStates"));
            await _baseAdminModelFactory.PrepareCaseTemplateDocumentType(model.AvailableDocumentTypes);

            return model;
        }

        /// <summary>
        /// Prepare case Detail Document model
        /// </summary>
        /// <param name="model">Case Detail Document model</param>
        /// <param name="caseDetailDocument">Case Detail Document</param>
        /// <returns>Case Detail Document model</returns>
        public virtual async Task<CaseDetailDocumentModel> PrepareCaseDetailDocumentModel(CaseDetailDocumentModel model,
            CaseDetailDownload caseDetailDocument)
        {
            if (caseDetailDocument != null)
            {
                var download = await _downloadService.GetDownloadByIdAsync(caseDetailDocument.DownloadId);
                model.Id = caseDetailDocument.Id;
                model.CaseDetailId = caseDetailDocument.CaseDetailId;
                model.DownloadGuid = download.DownloadGuid;
                model.Filename = download.Filename;
                model.Extension = download.Extension;
                model.Displayname = caseDetailDocument.Displayname;
                model.DisplayOrder = caseDetailDocument.DisplayOrder;
                model.Description = caseDetailDocument.Description;
                model.Accept = caseDetailDocument.Accept;
            }

            var caseTemplates = await _caseTemplateService.GetAllCaseTemplates(isActive: true, documentTypeId: (int)DocumentType.AdminGenerated);
            foreach (var caseTemplate in caseTemplates)
            {
                //prepare "archived" filter (0 - all; 1 - archived only; 2 - unarchived only)
                model.AvailableCaseTemplates.Add(new SelectListItem
                {
                    Value = caseTemplate.Id.ToString(),
                    Text = await _localizationService.GetLocalizedAsync(caseTemplate, c => c.Name)
                });
            }

            return model;
        }

        /// <summary>
        /// Prepare paged case detail documents list model
        /// </summary>
        /// <param name="searchModel">Locale resource search model</param>
        /// <returns>Case detail documents list model</returns>
        public virtual async Task<CaseDetailDocumentListModel> PrepareCaseDetailDocumentsListModel(CaseDetailDocumentSearchModel searchModel)
        {
            if (searchModel == null)
                throw new ArgumentNullException(nameof(searchModel));

            //get case detail documents
            var caseDetailDocuments = await _caseService.GetAllCaseDetailDownloads(caseDetailId: searchModel.CaseDetailId,
                pageIndex: searchModel.Page - 1, pageSize: searchModel.PageSize, documentTypes: searchModel.DocumentUploadTypeIds);

            //prepare grid model
            var model = new CaseDetailDocumentListModel
            {
                Data = await caseDetailDocuments.PaginationByRequestModel(searchModel).SelectAwait(async document =>
                {
                    var download = await _downloadService.GetDownloadByIdAsync(document.DownloadId);

                    //fill in model values from the entity
                    var caseDetailDocumentModel = new CaseDetailDocumentModel
                    {
                        Id = document.Id,
                        CaseDetailId = document.CaseDetailId,
                        DocumentUploadTypeId = document.DocumentUploadTypeId,
                        DocumentUploadTypeStr = await _localizationService.GetLocalizedEnumAsync(document.DocumentUploadType),
                        DownloadGuid = download.DownloadGuid,
                        Filename = download.Filename,
                        Extension = download.Extension,
                        Displayname = string.IsNullOrEmpty(document.Displayname) ? download.Filename : document.Displayname,
                        //Description = document.Description,
                        Accept = document.Accept,
                        DisplayOrder = document.DisplayOrder,
                        CreatedOnUtc = document.CreatedOnUtc,
                        ApprovedDateUtc = document.ApprovedDateUtc
                    };

                    if (document.DocumentUploadType == DocumentUploadType.SystemGenerated && document.TemplateId > 0)
                    {
                        var caseDetailDocuSignEnvelope = await _docuSignService.GetEnvelopeByCaseDetailDownloadIdAsync(document.Id);
                        if (caseDetailDocuSignEnvelope != null)
                        {
                            var returnUrl = await _urlService.BuildAbsoluteUrlAsync($"Admin/Case/Edit/{document.CaseDetailId}");

                            caseDetailDocumentModel.DocuSignViewUrl = await _docuSignService.GetSenderViewUrlAsync(caseDetailDocuSignEnvelope.Id, returnUrl);
                            caseDetailDocumentModel.DocuSignStatusId = caseDetailDocuSignEnvelope.EnvelopeStatusId;
                            caseDetailDocumentModel.DocuSignStatus = await _localizationService.GetLocalizedEnumAsync(caseDetailDocuSignEnvelope.EnvelopeStatus);
                        }
                    }

                    return caseDetailDocumentModel;
                }).ToListAsync(),
                Total = caseDetailDocuments.TotalCount
            };

            return model;
        }

        #endregion
    }
}