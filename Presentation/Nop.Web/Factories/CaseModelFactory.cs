using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Core;
using Nop.Core.Domain.Cases;
using Nop.Core.Domain.Customers;
using Nop.Services;
using Nop.Services.Cases;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Directory;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Media;
using Nop.Services.Payments;
using Nop.Services.Security;
using Nop.Web.Areas.Admin.Factories;
using Nop.Web.Models.Cases;
using Nop.Web.Models.Customer;

namespace Nop.Web.Factories
{
    /// <summary>
    /// Represents the case model factory
    /// </summary>
    public partial class CaseModelFactory : ICaseModelFactory
    {
        #region Fields

        protected readonly IBaseAdminModelFactory _baseAdminModelFactory;
        protected readonly IGenericAttributeService _genericAttributeService;
        protected readonly ICustomerService _customerService;
        protected readonly ICaseService _caseService;
        protected readonly IWorkContext _workContext;
        protected readonly ICountryService _countryService;
        protected readonly ILocalizationService _localizationService;
        protected readonly IPaymentService _paymentService;
        protected readonly IStoreContext _storeContext;
        protected readonly IStateProvinceService _stateProvinceService;
        protected readonly IPriceFormatter _priceFormatter;
        protected readonly CaseSettings _caseSettings;
        protected readonly IDownloadService _downloadService;
        protected readonly IPaymentPluginManager _paymentPluginManager;
        protected readonly IDocuSignService _docuSignService;
        protected readonly IUrlService _urlService;

        #endregion

        #region Ctor

        public CaseModelFactory(IBaseAdminModelFactory baseAdminModelFactory,
            IGenericAttributeService genericAttributeService,
            ICustomerService customerService,
            IWorkContext workContext,
            ICaseService caseService,
            ICountryService countryService,
            ILocalizationService localizationService,
            IPaymentService paymentService,
            IStoreContext storeContext,
            IStateProvinceService stateProvinceService,
            IPriceFormatter priceFormatter,
            CaseSettings caseSettings,
            IDownloadService downloadService,
            IPaymentPluginManager paymentPluginManager,
            IDocuSignService docuSignService,
            IUrlService urlService)
        {
            _baseAdminModelFactory = baseAdminModelFactory;
            _genericAttributeService = genericAttributeService;
            _customerService = customerService;
            _workContext = workContext;
            _caseService = caseService;
            _countryService = countryService;
            _localizationService = localizationService;
            _paymentService = paymentService;
            _storeContext = storeContext;
            _stateProvinceService = stateProvinceService;
            _priceFormatter = priceFormatter;
            _caseSettings = caseSettings;
            _downloadService = downloadService;
            _paymentPluginManager = paymentPluginManager;
            _docuSignService = docuSignService;
            _urlService = urlService;
        }

        #endregion

        #region Utilities

        protected virtual async Task GetStatesOfUSA(IList<SelectListItem> AvailableStates, int selectedStateId)
        {
            var country = await _countryService.GetCountryByThreeLetterIsoCodeAsync("USA");
            var countryId = country != null ? country.Id : 0;
            //states
            var states = await _stateProvinceService.GetStateProvincesByCountryIdAsync(countryId);
            if (states.Any())
            {
                foreach (var s in states)
                {
                    AvailableStates.Add(new SelectListItem
                    {
                        Text = await _localizationService.GetLocalizedAsync(s, x => x.Name),
                        Value = s.Id.ToString(),
                        Selected = (s.Id == selectedStateId)
                    });
                }
            }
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

            // Status display — based on latest record
            var overallStatus = allFees.GetOverallFeeStatus(remainingPercentage);
            model.FeeStatusId = (int)overallStatus;
            model.FeeStatus = await _localizationService.GetLocalizedEnumAsync(overallStatus, null);
        }
        
        #endregion

        #region Methods

        /// <summary>
        /// Prepare the Case detail list model
        /// </summary>
        /// <param name="searchModel">Case detail search model</param>
        /// <returns>Case detail list model</returns>
        public virtual async Task<CaseDetailListModel> PrepareCaseDetailListModel(CaseDetailSearchModel searchModel)
        {
            var applicant = await _workContext.GetCurrentCustomerAsync();
            var contactPersonId = 0;
            if (applicant.IsContactPersonAccount)
            {
                contactPersonId = applicant.Id;
            }

            var allLocalizedCollateralTypes = await CaseDetailExtensions.GetAllLocalizedCollateralTypesAsync(_localizationService);

            //get case detail list
            var caseDetails = await _caseService.GetAllCaseDetails(applicantId: applicant.Id,
                pageIndex: searchModel.Page - 1, pageSize: searchModel.PageSize,
                contactPersonCustomerId: contactPersonId);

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
                        ApplicantName = await _customerService.GetCustomerFullNameAsync(applicant),
                        CaseNumber = caseDetail.CaseNumber,
                        CustomerId = caseDetail.CustomerId,
                        Active = caseDetail.Active,
                        CreatedOnUtc = caseDetail.CreatedOnUtc,
                        ClosedOnUtc = caseDetail.ClosedOnUtc,
                    };

                    var caseCollateralTypes = await _caseService.GetCaseDetailCollateralTypesByCaseDetailId(caseDetail.Id);
                    caseDetailModel.CollateralTypeStr = caseDetail.GetCollateralTypesText(caseCollateralTypes, allLocalizedCollateralTypes);

                    caseDetailModel.BailBondInfo.BailAmount = caseDetail.BailAmount;
                    caseDetailModel.BailBondInfo.BailAmountTotal = await _priceFormatter.FormatPriceAsync(caseDetail.BailAmount);

                    var defendantInfo = await _caseService.GetDefendantInformationByCaseDetailId(caseDetail.Id);
                    if (defendantInfo != null)
                    {
                        var defendantCustomer = await _customerService.GetCustomerByIdAsync(defendantInfo.CustomerId);
                        caseDetailModel.DefendantInfo.Id = defendantCustomer.Id;
                        caseDetailModel.DefendantInfo.Email = defendantCustomer.Email;
                        caseDetailModel.DefendantInfo.FirstName = defendantCustomer.FirstName;
                        caseDetailModel.DefendantInfo.LastName = defendantCustomer.LastName;
                        caseDetailModel.DefendantInfo.Phone = defendantCustomer.Phone;
                    }

                    // contact person to see the detail
                    caseDetailModel.ContactPerson = contactPersonId > 0;

                    var caseDetailPaymentOverview = await _caseService.GetCaseDetailPaymentOverview(caseDetail.Id);
                    if (caseDetailPaymentOverview != null)
                    {
                        caseDetailModel.AuthorizedPayment = await _priceFormatter.FormatPriceAsync(caseDetailPaymentOverview.TotalPaidAmount);
                    }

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
        /// <param name="caseDetail">Case detail entity</param>
        public virtual async Task PrepareCaseDetailModel(CaseDetailModel model, CaseDetail caseDetail)
        {
            if (model == null)
                throw new ArgumentNullException("model");

            var currentCustomer = await _workContext.GetCurrentCustomerAsync();
            var language = await _workContext.GetWorkingLanguageAsync();
            var allLocalizedCollateralTypes = await CaseDetailExtensions.GetAllLocalizedCollateralTypesAsync(_localizationService);

            if (caseDetail != null)
            {
                model.Id = caseDetail.Id;
                model.CustomerId = caseDetail.CustomerId;
                model.CaseNumber = caseDetail.CaseNumber;
                model.CaseNumberDetail = caseDetail.CaseNumberDetail;
                model.Active = caseDetail.Active;
                model.ClosedOnUtc = caseDetail.ClosedOnUtc;
                model.CreatedOnUtc = caseDetail.CreatedOnUtc;
                model.UpdatedOnUtc = caseDetail.UpdatedOnUtc;

                var caseCollateralTypes = await _caseService.GetCaseDetailCollateralTypesByCaseDetailId(caseDetail.Id);
                model.CollateralTypeStr = caseDetail.GetCollateralTypesText(caseCollateralTypes, allLocalizedCollateralTypes);

                var documentUploadType = new List<int>
                {
                    (int)DocumentUploadType.SystemGenerated
                };
                var existingDocuments = await _caseService.GetAllCaseDetailDownloads(caseDetailId: caseDetail.Id, documentTypes: documentUploadType.ToArray());
                if (existingDocuments.Count() > 0)
                    model.DocumentsGenerated = true;

                var caseDetailPaymentOverview = await _caseService.GetCaseDetailPaymentOverview(caseDetail.Id);
                if (caseDetailPaymentOverview != null)
                {
                    model.AuthorizedPayment = await _priceFormatter.FormatPriceAsync(caseDetailPaymentOverview.TotalPaidAmount);

                    model.CollateralStatus = "Insufficient (" + await _priceFormatter.FormatPriceAsync(caseDetailPaymentOverview.PendingAmount) + ")";

                    if (caseDetail.IsCreditCardCollateralType(caseCollateralTypes))
                    {
                        model.AuthorizedPaymentWithoutTax = await _priceFormatter.FormatPriceAsync(caseDetailPaymentOverview.TotalAuthorizedAmountWithoutTax);
                        model.AuthorizedTransactionTax = await _priceFormatter.FormatPriceAsync(caseDetailPaymentOverview.TotalAuthorizedTax);

                        model.CanAddAuthorizePayment = caseDetailPaymentOverview.PendingAmount > 0;
                    }
                    if (caseDetail.AllowedCasePaymentProofTypes(caseCollateralTypes).Any())
                    {
                        model.CanAddPaymentProof = caseDetailPaymentOverview.PendingAmount > 0;
                    }
                }

                model.InvitedContacts = (await _caseService.GetAllContactPersons(caseDetailId: caseDetail.Id, getOnlyTotalCount: true)).TotalCount;
                if (currentCustomer.Id != caseDetail.CustomerId)
                {
                    if (currentCustomer.IsContactPersonAccount)
                    {
                        var contactPerson = await _caseService.GetAllContactPersons(caseDetailId: caseDetail.Id,
                            customerId: currentCustomer.Id, getOnlyTotalCount: true);
                        if (contactPerson.TotalCount > 0)
                            model.ContactPerson = true;
                    }
                }

                //defendant information
                var defendantInfo = await _caseService.GetDefendantInformationByCaseDetailId(caseDetail.Id);
                if (defendantInfo != null)
                {
                    var defendantCustomer = await _customerService.GetCustomerByIdAsync(defendantInfo.CustomerId);
                    model.DefendantInfo.CustomerId = defendantInfo.CustomerId;
                    model.DefendantInfo.DetnetionCenter = defendantInfo.DetnetionCenter;
                    model.DefendantInfo.BirthCountryId = defendantInfo.BirthCountryId;
                    model.DefendantInfo.Email = defendantCustomer.Email;
                    model.DefendantInfo.FirstName = defendantCustomer.FirstName;
                    model.DefendantInfo.LastName = defendantCustomer.LastName;
                    model.DefendantInfo.Phone = defendantCustomer.Phone;
                    model.DefendantInfo.CountryId = defendantCustomer.CountryId;
                    model.DefendantInfo.StateProvinceId = defendantCustomer.StateProvinceId;
                    model.DefendantInfo.City = defendantCustomer.City;
                    model.DefendantInfo.StreetAddress = defendantCustomer.StreetAddress;
                    model.DefendantInfo.DateOfBirth = defendantCustomer.DateOfBirth;
                    if (defendantCustomer.DateOfBirth.HasValue)
                    {
                        model.DefendantInfo.DateOfBirthDay = defendantCustomer.DateOfBirth.Value.Day;
                        model.DefendantInfo.DateOfBirthMonth = defendantCustomer.DateOfBirth.Value.Month;
                        model.DefendantInfo.DateOfBirthYear = defendantCustomer.DateOfBirth.Value.Year;
                    }
                    model.DefendantInfo.ZipPostalCode = defendantCustomer.ZipPostalCode;

                    var customerPhonenumbers = await _customerService.GetCustomerPhoneNmuberByCustomerId(defendantCustomer.Id);
                    if (customerPhonenumbers.Count() > 0)
                    {
                        model.DefendantInfo.OtherPhoneNumbers = customerPhonenumbers.Select(x => new CustomerOtherPhoneNumberModel()
                        {
                            Id = x.Id,
                            Phone = x.PhoneNumber
                        }).ToList();
                    }
                }

                model.BailBondInfo.BailAmount = caseDetail.BailAmount;
                model.BailBondInfo.BailAmountTotal = await _priceFormatter.FormatPriceAsync(caseDetail.BailAmount);

                model.BailBondInfo.CollateralTypeStr = caseDetail.GetCollateralTypesText(caseCollateralTypes, await CaseDetailExtensions.GetAllLocalizedCollateralTypesAsync(_localizationService));
                model.BailBondInfo.SelectedCollateralTypeIds = caseCollateralTypes.Select(cd => cd.CollateralTypeId).ToList();

                if (caseDetail.IsCreditCardCollateralType(caseCollateralTypes))
                {
                    var paymentMethod = await _paymentPluginManager.LoadPluginBySystemNameAsync(CoreConstants.AuthorizeNetPaymentMethodSystemName);
                    if (paymentMethod != null)
                    {
                        model.BailBondInfo.PaymentViewComponentName = paymentMethod.GetPublicViewComponent();
                    }
                }
                if (caseDetail.IsMortgageCollateralType(caseCollateralTypes))
                {
                    var mortgageDetail = await _caseService.GetMortgageDetailByCaseDetailId(caseDetail.Id);
                    if (mortgageDetail != null)
                    {
                        model.MortgageDetail.Id = mortgageDetail.Id;
                        model.MortgageDetail.StreetAddress = mortgageDetail.StreetAddress;
                        model.MortgageDetail.StateId = mortgageDetail.StateId;
                        model.MortgageDetail.City = mortgageDetail.City;
                        model.MortgageDetail.County = mortgageDetail.County;
                        model.MortgageDetail.ZipPostalCode = mortgageDetail.ZipPostalCode;
                        model.MortgageDetail.IndemnitorOne = mortgageDetail.IndemnitorOne;
                        model.MortgageDetail.IndemnitorTwo = mortgageDetail.IndemnitorTwo;
                        model.MortgageDetail.NameOnMortgage = mortgageDetail.NameOnMortgage;
                        model.MortgageDetail.CurrentBalance = mortgageDetail.CurrentBalance;
                        model.MortgageDetail.CurrentBalanceValue = await _priceFormatter.FormatPriceAsync(mortgageDetail.CurrentBalance);
                    }
                }

                await PrepareCaseDetailFeeModel(model.CaseDetailFee, caseDetail);
            }

            await GetStatesOfUSA(model.MortgageDetail.AvailableStates, model.MortgageDetail.StateId);

            var defendantCountries = await _countryService.GetAllCountriesAsync(language.Id);
            if (defendantCountries.Count() > 1)
            {
                model.DefendantInfo.AvailableCountries.Add(new SelectListItem { Text = await _localizationService.GetResourceAsync("Address.SelectCountry"), Value = "0" });
            }
            else
            {
                if (model.DefendantInfo.CountryId == 0)
                    model.DefendantInfo.CountryId = defendantCountries.FirstOrDefault()?.Id ?? 0;
            }

            foreach (var c in defendantCountries)
            {
                model.DefendantInfo.AvailableCountries.Add(new SelectListItem
                {
                    Text = await _localizationService.GetLocalizedAsync(c, x => x.Name),
                    Value = c.Id.ToString(),
                    Selected = c.Id == model.DefendantInfo.CountryId
                });
            }

            //birth countries
            model.DefendantInfo.AvailableCountriesOfBirth.Add(new SelectListItem { Text = await _localizationService.GetResourceAsync("Address.SelectCountry"), Value = "0" });
            foreach (var c in await _countryService.GetAllCountriesAsync(language.Id, true))
            {
                model.DefendantInfo.AvailableCountriesOfBirth.Add(new SelectListItem
                {
                    Text = await _localizationService.GetLocalizedAsync(c, x => x.Name),
                    Value = c.Id.ToString(),
                    Selected = c.Id == model.DefendantInfo.BirthCountryId
                });
            }

            //states
            var states = await _stateProvinceService.GetStateProvincesByCountryIdAsync(model.DefendantInfo.CountryId, language.Id);
            if (states.Any())
            {
                model.DefendantInfo.AvailableStates.Add(new SelectListItem { Text = await _localizationService.GetResourceAsync("Address.SelectState"), Value = "0" });

                foreach (var s in states)
                {
                    model.DefendantInfo.AvailableStates.Add(new SelectListItem
                    {
                        Text = await _localizationService.GetLocalizedAsync(s, x => x.Name),
                        Value = s.Id.ToString(),
                        Selected = (s.Id == model.DefendantInfo.StateProvinceId)
                    });
                }
            }
            else
            {
                var anyCountrySelected = model.DefendantInfo.AvailableStates.Any(x => x.Selected);

                model.DefendantInfo.AvailableStates.Add(new SelectListItem
                {
                    Text = await _localizationService.GetResourceAsync(anyCountrySelected ? "Address.OtherNonUS" : "Address.SelectState"),
                    Value = "0"
                });
            }

            await _baseAdminModelFactory.PrepareCaseCollateralType(model.BailBondInfo.AvailableCollateralTypes, withSpecialDefaultItem: false);
        }

        /// <summary>
        /// Prepare Case detail add model
        /// </summary>
        /// <param name="model">Case detail add model</param>
        /// <param name="caseDetail">Case detail entity</param>
        public virtual async Task PrepareCaseDetailAddModel(CaseDetailAddModel model, CaseDetail caseDetail)
        {
            if (model == null)
                throw new ArgumentNullException("model");

            if (caseDetail != null)
            {
                model.Id = caseDetail.Id;
                model.CustomerId = caseDetail.CustomerId;
                model.CaseNumber = caseDetail.CaseNumber;
                model.CaseNumberDetail = caseDetail.CaseNumberDetail;
                model.Active = caseDetail.Active;
                model.ClosedOnUtc = caseDetail.ClosedOnUtc;
                model.CreatedOnUtc = caseDetail.CreatedOnUtc;
            }
        }

        /// <summary>
        /// Prepare defendent information model
        /// </summary>
        /// <param name="model">Defendent information model</param>
        /// <param name="caseDetail">Case detail entity</param>
        public virtual async Task PrepareDefendantInformationModel(DefendantInformationModel model, CaseDetail caseDetail)
        {
            if (model == null)
                throw new ArgumentNullException("model");

            var language = await _workContext.GetWorkingLanguageAsync();

            if (caseDetail != null)
            {
                model.CaseDetailId = caseDetail.Id;

                //defendant information
                var defendantInfo = await _caseService.GetDefendantInformationByCaseDetailId(caseDetail.Id);
                if (defendantInfo != null)
                {
                    var defendantCustomer = await _customerService.GetCustomerByIdAsync(defendantInfo.CustomerId);
                    model.CustomerId = defendantInfo.CustomerId;
                    model.DetnetionCenter = defendantInfo.DetnetionCenter;
                    model.BirthCountryId = defendantInfo.BirthCountryId;
                    model.Email = defendantCustomer.Email;
                    model.FirstName = defendantCustomer.FirstName;
                    model.LastName = defendantCustomer.LastName;
                    model.Phone = defendantCustomer.Phone;
                    model.CountryId = defendantCustomer.CountryId;
                    model.StateProvinceId = defendantCustomer.StateProvinceId;
                    model.City = defendantCustomer.City;
                    model.StreetAddress = defendantCustomer.StreetAddress;
                    model.DateOfBirth = defendantCustomer.DateOfBirth;
                    if (defendantCustomer.DateOfBirth.HasValue)
                    {
                        model.DateOfBirthDay = defendantCustomer.DateOfBirth.Value.Day;
                        model.DateOfBirthMonth = defendantCustomer.DateOfBirth.Value.Month;
                        model.DateOfBirthYear = defendantCustomer.DateOfBirth.Value.Year;
                    }
                    model.ZipPostalCode = defendantCustomer.ZipPostalCode;

                    var customerPhonenumbers = await _customerService.GetCustomerPhoneNmuberByCustomerId(defendantCustomer.Id);
                    if (customerPhonenumbers.Count() > 0)
                    {
                        model.OtherPhoneNumbers = customerPhonenumbers.Select(x => new CustomerOtherPhoneNumberModel()
                        {
                            Id = x.Id,
                            Phone = x.PhoneNumber
                        }).ToList();
                    }
                }
            }

            //birth countries
            model.AvailableCountriesOfBirth.Add(new SelectListItem { Text = await _localizationService.GetResourceAsync("Address.SelectCountry"), Value = "0" });
            foreach (var c in await _countryService.GetAllCountriesAsync(language.Id, true))
            {
                model.AvailableCountriesOfBirth.Add(new SelectListItem
                {
                    Text = await _localizationService.GetLocalizedAsync(c, x => x.Name),
                    Value = c.Id.ToString(),
                    Selected = c.Id == model.BirthCountryId
                });
            }

            //service countries
            var defendantCountries = await _countryService.GetAllCountriesAsync(language.Id);
            if (defendantCountries.Count() > 1)
            {
                model.AvailableCountries.Add(new SelectListItem { Text = await _localizationService.GetResourceAsync("Address.SelectCountry"), Value = "0" });
            }
            else
            {
                if (model.CountryId == 0)
                    model.CountryId = defendantCountries.FirstOrDefault()?.Id ?? 0;
            }

            foreach (var c in defendantCountries)
            {
                model.AvailableCountries.Add(new SelectListItem
                {
                    Text = await _localizationService.GetLocalizedAsync(c, x => x.Name),
                    Value = c.Id.ToString(),
                    Selected = c.Id == model.CountryId
                });
            }

            //states
            var states = await _stateProvinceService.GetStateProvincesByCountryIdAsync((model.CountryId), language.Id);
            if (states.Any())
            {
                model.AvailableStates.Add(new SelectListItem { Text = await _localizationService.GetResourceAsync("Address.SelectState"), Value = "0" });

                foreach (var s in states)
                {
                    model.AvailableStates.Add(new SelectListItem { Text = await _localizationService.GetLocalizedAsync(s, x => x.Name), Value = s.Id.ToString(), Selected = (s.Id == model.StateProvinceId) });
                }
            }
            else
            {
                var anyCountrySelected = model.AvailableCountries.Any(x => x.Selected);

                model.AvailableStates.Add(new SelectListItem
                {
                    Text = await _localizationService.GetResourceAsync(anyCountrySelected ? "Address.OtherNonUS" : "Address.SelectState"),
                    Value = "0"
                });
            }
        }

        /// <summary>
        /// Prepare Case detail bail bond model
        /// </summary>
        /// <param name="model">Case detail bail bond model</param>
        /// <param name="caseDetail">Case detail entity</param>
        public virtual async Task PrepareCaseDetailBailBondModel(CaseDetailBailBondModel model, CaseDetail caseDetail)
        {
            if (model == null)
                throw new ArgumentNullException("model");

            if (caseDetail != null)
            {
                model.CaseDetailId = caseDetail.Id;
                model.CustomerId = caseDetail.CustomerId;
                model.BailAmount = caseDetail.BailAmount;

                model.SelectedCollateralTypeIds = (await _caseService.GetCaseDetailCollateralTypesByCaseDetailId(caseDetail.Id))
                        .Select(cd => cd.CollateralTypeId).ToList();
            }

            await _baseAdminModelFactory.PrepareCaseCollateralType(model.AvailableCollateralTypes, withSpecialDefaultItem: false);
        }

        /// <summary>
        /// Prepare Case detail bail bond model
        /// </summary>
        /// <param name="model">Case detail add model</param>
        /// <param name="caseDetail">Case detail entity</param>
        public virtual async Task PrepareCaseDetailCreditCardModel(CaseDetailBailBondModel model, CaseDetail caseDetail)
        {
            if (model == null)
                throw new ArgumentNullException("model");

            if (caseDetail != null)
            {
                model.CaseDetailId = caseDetail.Id;
                model.CaseNumber = caseDetail.CaseNumber;
                model.CustomerId = caseDetail.CustomerId;
                model.BailAmount = caseDetail.BailAmount;
                model.ExistingCaseStepId = caseDetail.CaseStepId;

                var paymentMethod = await _paymentPluginManager.LoadPluginBySystemNameAsync(CoreConstants.AuthorizeNetPaymentMethodSystemName);
                if (paymentMethod != null)
                {
                    model.PaymentViewComponentName = paymentMethod.GetPublicViewComponent();

                    //model.AuthorizeAmount = _caseService.GetCaseDetailPendingBailAmountToAuthorize(caseDetail); 
                    // load pending amount in this
                    var caseDetailPaymentOverview = await _caseService.GetCaseDetailPaymentOverview(caseDetail.Id);
                    model.PendingAuthorizeAmount = await _priceFormatter.FormatPriceAsync(caseDetailPaymentOverview.PendingAmount);
                }
            }
        }

        /// <summary>
        /// Prepare Case detail mortgage detail model
        /// </summary>
        /// <param name="model">Mortgage Detail model</param>
        /// <param name="caseDetail">Case detail entity</param>
        public virtual async Task PrepareCaseDetailMortgageDetailModel(CaseDetailMortgageDetailModel model, CaseDetail caseDetail)
        {
            if (model == null)
                throw new ArgumentNullException("model");

            if (caseDetail != null)
            {
                model.CaseDetailId = caseDetail.Id;
                model.CustomerId = caseDetail.CustomerId;
                model.ExistingCaseStepId = caseDetail.CaseStepId;
                    
                var mortgageDetail = await _caseService.GetMortgageDetailByCaseDetailId(caseDetail.Id);
                if (mortgageDetail != null)
                {
                    model.Id = mortgageDetail.Id;
                    model.StreetAddress = mortgageDetail.StreetAddress;
                    model.StateId = mortgageDetail.StateId;
                    model.City = mortgageDetail.City;
                    model.County = mortgageDetail.County;
                    model.ZipPostalCode = mortgageDetail.ZipPostalCode;
                    model.IndemnitorOne = mortgageDetail.IndemnitorOne;
                    model.IndemnitorTwo = mortgageDetail.IndemnitorTwo;
                    model.NameOnMortgage = mortgageDetail.NameOnMortgage;
                    model.CurrentBalance = mortgageDetail.CurrentBalance;
                    model.CurrentBalanceValue = await _priceFormatter.FormatPriceAsync(mortgageDetail.CurrentBalance);
                }
            }

            await GetStatesOfUSA(model.AvailableStates, model.StateId);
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
                model.ExistingCaseStepId = caseDetail.CaseStepId;

                if (casePaymentProof != null)
                {
                    model.CasePaymentProofTypeId = casePaymentProof.CasePaymentProofTypeId;
                    model.PaymentAmount = casePaymentProof.PaymentAmount;
                    model.CaseDetailDownloadId = casePaymentProof.CaseDetailDownloadId;

                    if (casePaymentProof.CaseDetailDownloadId > 0)
                    {
                        var caseDetailDocument = await _caseService.GetCaseDetailDownloadById(casePaymentProof.CaseDetailDownloadId);
                        if (caseDetailDocument != null)
                        {
                            model.DisplayName = caseDetailDocument.Displayname;
                        }
                    }
                }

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
        /// Prepare Case detail fee detail model
        /// </summary>
        /// <param name="model">Case Detail fee model</param>
        /// <param name="caseDetail">Case detail entity</param>
        /// <param name="excludeProperties">Whether to exclude populating of some properties of model</param>
        public virtual async Task PrepareCaseDetailFeeModel(CaseDetailFeeModel model, CaseDetail caseDetail, bool excludeProperties = false)
        {
            if (model == null)
                throw new ArgumentNullException("model");

            var currentCustomer = await _workContext.GetCurrentCustomerAsync();
            if (caseDetail != null)
            {
                model.CaseDetailId = caseDetail.Id;
                model.CustomerId = caseDetail.CustomerId;
                model.CaseStepId = caseDetail.CaseStepId;
                model.BailAmount = caseDetail.BailAmount;
                model.BailAmountVal = await _priceFormatter.FormatPriceAsync(caseDetail.BailAmount); ;
                
                var caseCollateralTypes = await _caseService.GetCaseDetailCollateralTypesByCaseDetailId(caseDetail.Id);
                model.IsCashBondOrPaymentPlanOnly  = caseDetail.IsCashBondOrPaymentPlanOnly(caseCollateralTypes);
                model.HideCaseDetailFeeSection = model.IsCashBondOrPaymentPlanOnly;

                // Dynamic title (8.2)
                var hasCashBond = caseCollateralTypes.Any(ct => ct.CollateralTypeId == (int)CollateralType.CashBond);
                var hasPaymentPlan = caseCollateralTypes.Any(ct => ct.CollateralTypeId == (int)CollateralType.PaymentPlan);

                if (hasCashBond && hasPaymentPlan)
                    model.PageTitle = await _localizationService.GetResourceAsync("CaseDetail.Payment.Title.PaymentDetails");
                else if (hasCashBond)
                    model.PageTitle = await _localizationService.GetResourceAsync("CaseDetail.Payment.Title.BondPaymentDetails");
                else if (hasPaymentPlan)
                    model.PageTitle = await _localizationService.GetResourceAsync("CaseDetail.Payment.Title.PaymentDetails");
                else
                    model.PageTitle = await _localizationService.GetResourceAsync("CaseDetail.Payment.Title.USIBServiceFee");

                if (currentCustomer.Id != caseDetail.CustomerId && currentCustomer.IsContactPersonAccount)
                {
                    var contactPerson = await _caseService.GetAllContactPersons(
                        caseDetailId: caseDetail.Id, customerId: currentCustomer.Id, getOnlyTotalCount: true);
                    if (contactPerson.TotalCount > 0)
                        model.ContactPerson = true;
                }

                var allFees = await _caseService.GetAllCaseDetailFees(caseDetailId: caseDetail.Id);

                // Build fee rows from existing records
                foreach (var fee in allFees)
                {
                    var row = new CaseDetailFeeMainModel
                    {
                        Percentage = fee.PercentAgeOfFee,
                        Amount = await _priceFormatter.FormatPriceAsync(fee.TransactionFee),
                        Status = await _localizationService.GetLocalizedEnumAsync((CaseFeeStatus)fee.CaseFeeStatusId, null),
                        FeeStatusColor = fee.CaseFeeStatus.GetFeeStatusColorClass(),
                        PayType = fee.CaseFeePayTypeId > 0
                            ? await _localizationService.GetLocalizedEnumAsync((CaseFeePayType)fee.CaseFeePayTypeId, null)
                            : string.Empty,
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

                model.FillingFee = await _priceFormatter.FormatPriceAsync(_caseSettings.CaseFillingFee);
                var fillingFeeDue = 0;
                if (allFees.HasActiveFilingFee())
                    fillingFeeDue = Math.Max(0, _caseSettings.CaseFillingFee - allFees.GetPaidCaseFilingFee());
                else
                    fillingFeeDue = _caseSettings.CaseFillingFee;

                var requiredPercentage = await _caseService.CaseServiceFeePercentage(caseDetail);
                model.RequiredPercentage = requiredPercentage;

                // Total required service fee based on percentage + any pending filling fee
                var totalRequiredServiceFee = CommonHelper.CalculateByPercentage(caseDetail.BailAmount, requiredPercentage) + fillingFeeDue;
                var totalPaidServiceFee = allFees.GetPaidServiceFeeAmount();
                var remainingServiceFee = Math.Max(0, totalRequiredServiceFee - totalPaidServiceFee);

                // For cash bond or payment plan, also consider bail amount when calculating pending amount and status
                var paidBailAmount = 0m;
                var remainingBailAmount = 0m;
                if (model.IsCashBondOrPaymentPlanOnly)
                {
                    var paymentOverview = await _caseService.GetCaseDetailPaymentOverview(caseDetail.Id);
                    paidBailAmount = paymentOverview?.TotalProofAmount ?? 0;
                    remainingBailAmount = Math.Max(0, caseDetail.BailAmount - paidBailAmount);
                }

                // Calculate remaining fee, status and total amounts
                model.HasPendingRemainingFee = remainingServiceFee > 0 || remainingBailAmount > 0;
                model.RemainingServiceFee = await _priceFormatter.FormatPriceAsync(remainingServiceFee + remainingBailAmount);
                model.ServiceFee = await _priceFormatter.FormatPriceAsync(totalRequiredServiceFee);

                var totalFee = totalRequiredServiceFee + (model.IsCashBondOrPaymentPlanOnly ? caseDetail.BailAmount : 0);
                model.TotalFee = await _priceFormatter.FormatPriceAsync(totalFee);

                var totalFeePaid = allFees.GetTotalPaidServiceFeeAmount() + paidBailAmount;
                model.TotalFeePaid = await _priceFormatter.FormatPriceAsync(totalFeePaid);

                // If there is remaining fee, show it as pending
                if (remainingServiceFee > 0 || remainingBailAmount > 0)
                {
                    var displayRemaining = remainingServiceFee + remainingBailAmount;
                    model.FeeAmount = displayRemaining;
                    model.FeeList.Add(new CaseDetailFeeMainModel
                    {
                        Amount = await _priceFormatter.FormatPriceAsync(displayRemaining),
                        Status = await _localizationService.GetLocalizedEnumAsync(CaseFeeStatus.Pending, null),
                        FeeStatusColor = CaseFeeStatus.Pending.GetFeeStatusColorClass(),
                        PayType = string.Empty
                    });
                }

                // Status display — based on latest record
                var overallStatus = allFees.GetOverallFeeStatus(remainingServiceFee);
                model.FeeStatusId = (int)overallStatus;
                model.FeeStatus = await _localizationService.GetLocalizedEnumAsync(overallStatus, null);
            }

            if (!excludeProperties)
            {
                var paymentMethod = await _paymentPluginManager.LoadPluginBySystemNameAsync(CoreConstants.AuthorizeNetPaymentMethodSystemName);
                if (paymentMethod != null)
                    model.PaymentViewComponentName = paymentMethod.GetPublicViewComponent();

                await _baseAdminModelFactory.PrepareCaseFeePayType(model.AvailableCaseFeePayTypes);
            }
        }
        
        /// <summary>
        /// Prepare the Contact person informations list model
        /// </summary>
        /// <param name="searchModel">Contact person informations search model</param>
        /// <returns>Contact person informations list model</returns>
        public virtual async Task<ContactInformationListModel> PrepareContactInformationListModel(ContactInformationSearchModel searchModel)
        {
            var applicantId = (await _workContext.GetCurrentCustomerAsync()).Id;
            if (searchModel.CaseDetailId > 0)
            {
                applicantId = 0;
            }

            var contactInformations = await _caseService.GetAllContactPersons(
                applicantId: applicantId,
                caseDetailId: searchModel.CaseDetailId,
                pageIndex: searchModel.Page - 1,
                pageSize: searchModel.PageSize);

            //prepare list model
            var model = new ContactInformationListModel
            {
                Data = await contactInformations.SelectAwait(async contactInformation =>
                {
                    var ciCustomer = await _customerService.GetCustomerByIdAsync(contactInformation.CustomerId);
                    var contactInformationModel = new ContactInformationModel()
                    {
                        Id = contactInformation.Id,
                        CustomerId = contactInformation.CustomerId,
                        Active = ciCustomer.Active,
                        Email = ciCustomer.Email,
                        FirstName = ciCustomer.FirstName,
                        LastName = ciCustomer.LastName,
                        Phone = ciCustomer.Phone
                    };

                    return contactInformationModel;
                }).ToListAsync(),
                Total = contactInformations.TotalCount
            };
            return model;
        }

        /// <summary>
        /// Prepare Contact person information model
        /// </summary>
        /// <param name="model">Contact person information model</param>
        /// <param name="contactInformation">Contact person information entity</param>
        public virtual async Task PrepareContactInformationModel(ContactInformationModel model, ContactPerson contactInformation)
        {
            if (model == null)
                throw new ArgumentNullException("model");

            if (contactInformation != null)
            {
                var ciCustomer = await _customerService.GetCustomerByIdAsync(contactInformation.CustomerId);

                model.Id = contactInformation.Id;
                model.ApplicantId = contactInformation.ApplicantId;
                model.CustomerId = contactInformation.CustomerId;

                model.Active = ciCustomer.Active;
                model.Email = ciCustomer.Email;
                model.FirstName = ciCustomer.FirstName;
                model.LastName = ciCustomer.LastName;
                model.Phone = ciCustomer.Phone;
                model.ActivationEmailDate = await _genericAttributeService.GetAttributeAsync<DateTime?>(ciCustomer, NopCustomerDefaults.AccountActivationEmailDateAttribute);

                model.SelectedCaseIds = (await _caseService.GetAllContactPersonCases(contactPersonId: contactInformation.Id))
                        .Select(contactCase => contactCase.CaseId).ToList();
            }
            else
            {
                if (model.CaseDetailId > 0 && !model.SelectedCaseIds.Contains(model.CaseDetailId))
                    model.SelectedCaseIds.Add(model.CaseDetailId);
            }

            var applicant = await _workContext.GetCurrentCustomerAsync();
            var allCases = await _caseService.GetAllCaseDetails(applicantId: applicant.Id);

            //model.AvailableCases.Add(new SelectListItem { Text = await _localizationService.GetResourceAsync("ContactInformation.SelectCase"), Value = "0" });
            foreach (var caseDetail in allCases)
            {
                model.AvailableCases.Add(new SelectListItem
                {
                    Text = caseDetail.CaseNumberDetail,
                    Value = caseDetail.Id.ToString(),
                    Selected = model.SelectedCaseIds.Contains(caseDetail.Id)
                });
            }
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

            var currentCustomer = await _workContext.GetCurrentCustomerAsync();

            //get case detail documents
            var caseDetailDocuments = await _caseService.GetAllCaseDetailDownloads(caseDetailId: searchModel.CaseDetailDocumentModel.CaseDetailId,
                customerId: currentCustomer.Id, pageIndex: searchModel.Page - 1,
                pageSize: searchModel.PageSize, documentTypes: searchModel.DocumentTypeIds);

            //prepare grid model
            var model = new CaseDetailDocumentListModel
            {
                Data = await caseDetailDocuments.SelectAwait(async document =>
                {
                    //fill in model values from the entity
                    var caseDetailDocumentModel = new CaseDetailDocumentModel
                    {
                        Id = document.Id,
                        CaseDetailId = document.CaseDetailId,
                        DocumentUploadTypeId = document.DocumentUploadTypeId,
                        DocumentUploadTypeStr = await _localizationService.GetLocalizedEnumAsync(document.DocumentUploadType),
                        Displayname = document.Displayname,
                        //Description = document.Description,
                        Accept = document.Accept,
                        DisplayOrder = document.DisplayOrder,
                        CreatedOnUtc = document.CreatedOnUtc,
                        ApprovedDateUtc = document.ApprovedDateUtc
                    };

                    var download = await _downloadService.GetDownloadByIdAsync(document.DownloadId);
                    if (download != null)
                    {
                        if (string.IsNullOrWhiteSpace(caseDetailDocumentModel.Displayname))
                            caseDetailDocumentModel.Displayname = download.Filename;

                        caseDetailDocumentModel.DownloadGuid = download.DownloadGuid;
                        caseDetailDocumentModel.Filename = download.Filename;
                        caseDetailDocumentModel.Extension = download.Extension;
                    }

                    if (document.DocumentUploadType == DocumentUploadType.SystemGenerated && document.TemplateId > 0)
                    {
                        var caseDetailDocuSignEnvelope = await _docuSignService.GetEnvelopeByCaseDetailDownloadIdAsync(document.Id);
                        if (caseDetailDocuSignEnvelope != null)
                        {
                            var returnUrl = await _urlService.BuildUrlAsync(Core.Http.NopRouteNames.General.CUSTOMER_CASEDETAILEDIT, new { caseDetailId = document.CaseDetailId });
                            caseDetailDocumentModel.DocuSignViewUrl = await _docuSignService.GetRecipientViewUrlAsync(caseDetailDocuSignEnvelope.Id, returnUrl);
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
        
        public virtual async Task PrepareCaseDocumentSigningModel(CaseDocumentSigningModel model, CaseDetail caseDetail)
        {
            if (model == null) throw new ArgumentNullException(nameof(model));
            if (caseDetail == null) throw new ArgumentNullException(nameof(caseDetail));

            model.Id = caseDetail.Id;
            model.CaseDetailId = caseDetail.Id;

            var returnUrl = await _urlService.BuildUrlAsync(Core.Http.NopRouteNames.General.CUSTOMER_CASEDOCUMENTSIGNING,
                new { caseDetailId = caseDetail.Id });

            // System-generated documents
            var systemDocs = await _caseService.GetAllCaseDetailDownloads(
                caseDetailId: caseDetail.Id,
                documentTypes: new[] { (int)DocumentUploadType.SystemGenerated });

            foreach (var doc in systemDocs)
            {
                var download = await _downloadService.GetDownloadByIdAsync(doc.DownloadId);

                var docModel = new CaseDetailDocumentModel
                {
                    Id = doc.Id,
                    CaseDetailId = doc.CaseDetailId,
                    Displayname = string.IsNullOrEmpty(doc.Displayname) ? download.Filename : doc.Displayname,
                    DocumentUploadTypeId = doc.DocumentUploadTypeId
                };

                var envelope = await _docuSignService.GetEnvelopeByCaseDetailDownloadIdAsync(doc.Id);
                if (envelope != null)
                {
                    docModel.DocuSignViewUrl = await _docuSignService
                        .GetRecipientViewUrlAsync(envelope.Id, returnUrl);
                    docModel.DocuSignStatusId = envelope.EnvelopeStatusId;
                    docModel.DocuSignStatus = await _localizationService
                        .GetLocalizedEnumAsync((DocuSignEnvelopeStatus)envelope.EnvelopeStatusId);
                }

                model.SystemDocuments.Add(docModel);
            }

            // Customer-uploaded documents
            var customerDocs = await _caseService.GetAllCaseDetailDownloads(
                caseDetailId: caseDetail.Id,
                documentTypes: new[] { (int)DocumentUploadType.CustomerUploaded });

            foreach (var doc in customerDocs)
            {
                var download = await _downloadService.GetDownloadByIdAsync(doc.DownloadId);
                model.CustomerDocuments.Add(new CaseDetailDocumentModel
                {
                    Id = doc.Id,
                    CaseDetailId = doc.CaseDetailId,
                    Displayname = string.IsNullOrEmpty(doc.Displayname) ? download.Filename : doc.Displayname,
                    DocumentUploadTypeId = doc.DocumentUploadTypeId
                });
            }

            model.AllDocumentsSigned = await AllRequiredDocumentsSignedAsync(caseDetail.Id);
        }

        public virtual async Task<bool> AllRequiredDocumentsSignedAsync(int caseDetailId)
        {
            var downloads = await _caseService.GetAllCaseDetailDownloads(
                caseDetailId: caseDetailId,
                documentTypes: new[] { (int)DocumentUploadType.SystemGenerated });

            if (downloads == null || !downloads.Any())
                return true;

            foreach (var download in downloads)
            {
                var envelope = await _docuSignService.GetEnvelopeByCaseDetailDownloadIdAsync(download.Id);
                if (envelope == null)
                    continue; // no envelope = not sent for signing yet, skip

                if (envelope.EnvelopeStatus != DocuSignEnvelopeStatus.Completed)
                    return false;
            }

            return true;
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
                showSystemGenerated: true,
                displayToCustomer: true);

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

        #endregion
    }
}