using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Core;
using Nop.Core.Domain.Cases;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Payments;
using Nop.Plugin.Payments.AuthorizeNet.Domain;
using Nop.Plugin.Payments.AuthorizeNet.Factories;
using Nop.Plugin.Payments.AuthorizeNet.Models;
using Nop.Plugin.Payments.AuthorizeNet.Services;
using Nop.Services;
using Nop.Services.Cases;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Customers;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Payments;
using Nop.Services.Security;
using Nop.Services.Stores;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Kendoui;
using Nop.Web.Framework.Mvc;
using Nop.Web.Framework.Mvc.Filters;
using System.Threading.Tasks;

namespace Nop.Plugin.Payments.AuthorizeNet.Controllers
{
    public class PaymentAuthorizeNetController : BasePaymentController
    {
        private readonly ILocalizationService _localizationService;
        private readonly ISettingService _settingService;
        private readonly IStoreContext _storeContext;
        private readonly IPaymentPluginManager _paymentPluginManager;
        private readonly IPaymentService _paymentService;
        private readonly IPermissionService _permissionService;
        private readonly IPaymentAuthorizeNetModelFactory _paymentAuthorizeNetModelFactory;
        private readonly IWorkContext _workContext;
        private readonly IAuthorizeNetService _authorizeNetService;
        private readonly ICustomMessageTokenProvider _customMessageTokenProvider;
        private readonly ICustomWorkflowMessageService _customWorkflowMessageService;
        private readonly IEncryptionService _encryptionService;
        private readonly IStoreService _storeService;
        private readonly IStoreMappingService _storeMappingService;
        private readonly AddressSettings _addressSettings;
        private readonly IAddressService _addressService;
        private readonly ICaseService _caseService;
        private readonly IPriceFormatter _priceFormatter;
        private readonly IDateTimeHelper _dateTimeHelper;
        private readonly ICustomerService _customerService;
        private readonly CaseSettings _caseSettings;
        private readonly INotificationService _notificationService;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public PaymentAuthorizeNetController(ILocalizationService localizationService,
            ISettingService settingService,
            IStoreContext storeContext,
            IPaymentPluginManager paymentPluginManager,
            IPaymentService paymentService,
            IPermissionService permissionService,
            IPaymentAuthorizeNetModelFactory paymentAuthorizeNetModelFactory,
            IWorkContext workContext,
            IAuthorizeNetService authorizeNetService,
            ICustomMessageTokenProvider customMessageTokenProvider,
            ICustomWorkflowMessageService customWorkflowMessageService,
            IEncryptionService encryptionService,
            IStoreService storeService,
            IStoreMappingService storeMappingService,
            AddressSettings addressSettings,
            IAddressService addressService,
            ICaseService caseService,
            IPriceFormatter priceFormatter,
            IDateTimeHelper dateTimeHelper,
            ICustomerService customerService,
            CaseSettings caseSettings,
            INotificationService notificationService,
            IHttpContextAccessor httpContextAccessor)
        {
            _localizationService = localizationService;
            _settingService = settingService;
            _storeContext = storeContext;
            _paymentPluginManager = paymentPluginManager;
            _paymentService = paymentService;
            _permissionService = permissionService;
            _paymentAuthorizeNetModelFactory = paymentAuthorizeNetModelFactory;
            _workContext = workContext;
            _authorizeNetService = authorizeNetService;
            _customMessageTokenProvider = customMessageTokenProvider;
            _customWorkflowMessageService = customWorkflowMessageService;
            _encryptionService = encryptionService;
            _storeService = storeService;
            _storeMappingService = storeMappingService;
            _addressSettings = addressSettings;
            _addressService = addressService;
            _caseService = caseService;
            _priceFormatter = priceFormatter;
            _dateTimeHelper = dateTimeHelper;
            _customerService = customerService;
            _caseSettings = caseSettings;
            _notificationService = notificationService;
            _httpContextAccessor = httpContextAccessor;
        }

        #region Utilities 

        public async Task PrepairModel(AuthorizeNetMerchantAccountModel model, AuthorizeNetMerchantAccount account)
        {
            var selectedStore = 0;
            if (account != null)
            {
                var store = await _storeService.GetStoreByIdAsync(account.StoreId);
                if (store != null)
                    selectedStore = store.Id;
            }

            //stores
            model.AvailableStores.Add(new SelectListItem { Text = "*", Value = "0" });
            foreach (var store in await _storeService.GetAllStoresAsync())
                model.AvailableStores.Add(new SelectListItem { Text = store.Name, Value = store.Id.ToString(), Selected = (selectedStore > 0 && store.Id == selectedStore) });

            model.TransactModeValues = await TransactMode.Authorize.ToSelectListAsync();
        }

        public void PrepairCardTransactionExpireDetailModel(CardTransactionExpireDetailModel model, CardTransactionExpireDetail card)
        {
            if (card != null)
            {
                model.Id = card.Id;
                model.CardName = card.CardName;
                model.Days = card.Days;
                model.IsDefault = card.IsDefault;
                model.Active = card.Active;
                model.AutoUpdateWithoutExpire = card.AutoUpdateWithoutExpire;
            }
        }

        public async Task PrepairCustomerAuthorizeTransactionModel(CustomerAuthorizeTransactionWithDetail model, CustomerAuthorizeTranscation cauth)
        {
            if (model == null)
                throw new NopException("CustomerAuthorizeTransactionWithDetail");

            var store = await _storeContext.GetCurrentStoreAsync();
            var currentCustomer = await _workContext.GetCurrentCustomerAsync();

            if (cauth != null)
            {
                var caseDetail = await _caseService.GetCaseDetailByCreditCardPaymentGuid(cauth.TransactionGuid);
                if (caseDetail == null)
                {
                    caseDetail = await _caseService.GetCaseDetailByFeeGuid(cauth.TransactionGuid);
                }

                model.Id = cauth.Id;

                if (caseDetail != null)
                {
                    model.CaseDetailId = caseDetail.Id;
                    model.CaseNumber = caseDetail.CaseNumber;
                }

                var adminPanel = false;
                if (CommonHelper.IsAdminArea(_httpContextAccessor.HttpContext))
                    adminPanel = true;

                model.MerchantAccount = cauth.MerchantAccountId.ToString();
                if (adminPanel)
                    model.MerchantAccount = (await _authorizeNetService.GetAuthorizeNetMerchantAccountById(cauth.MerchantAccountId))?.FriendlyName;

                model.TransactionType = cauth.TransactionTypeId > 0 ? await _localizationService.GetLocalizedEnumAsync((PaymentTransactionType)cauth.TransactionTypeId, null) : "";
                model.TransactionStatus = cauth.TransactionStatusId > 0 ? await _localizationService.GetLocalizedEnumAsync((AuthorizeTransactionStatus)cauth.TransactionStatusId, null) : "";
                model.TransactionStatusId = cauth.TransactionStatusId;
                model.AuthorizationTransactionId = cauth.AuthorizationTransactionId;
                model.Active = cauth.Active;
                model.AuthorizedAmount = await _priceFormatter.FormatPriceAsync(cauth.AuthorizedAmount, true, false);

                var creditCardPayment = await _caseService.GetCaseDetailCreditCardPaymentByGuid(cauth.TransactionGuid);
                if (creditCardPayment != null)
                {
                    model.AuthorizedAmountWithoutTax = await _priceFormatter.FormatPriceAsync(creditCardPayment.AuthorizedAmountWithoutTax, true, false);
                    model.TransactionFeeTax = await _priceFormatter.FormatPriceAsync(creditCardPayment.TransactionFeeTax, true, false);
                }
                model.ValidDays = cauth.ValidDays;
                model.PendingValidDays = cauth.PendingValidDays;
                model.PendingValidDaysUpdateOn = cauth.PendingValidDaysUpdateOn;
                model.CreatedOnUtc = cauth.CreatedOnUtc;
                model.UpdatedOnUtc = cauth.UpdatedOnUtc;

                var customer = await _customerService.GetCustomerByIdAsync(cauth.CustomerId);
                if (customer != null)
                {
                    model.CustomerId = customer.Id;
                    model.CustomerEmail = customer.Email;
                    model.CustomerFullName = await _customerService.GetCustomerFullNameAsync(customer);
                }

                var creditCard = await _authorizeNetService.GetCustomerCardDetailById(cauth.CustomerCardDetailId);
                if (creditCard != null)
                {
                    //model.CustomerFullName = creditCard.CardName;
                    model.MaskedCardNumber = _encryptionService.DecryptText(creditCard.MaskedCreditCardNumber);
                }

                var authAmount = cauth.AuthorizedAmount;

                var caseDetailCardPayment = await _caseService.GetCaseDetailCreditCardPaymentByGuid(cauth.TransactionGuid);
                if (caseDetailCardPayment != null)
                {
                    model.AuthorizedAmountWithoutTaxValue = caseDetailCardPayment.AuthorizedAmountWithoutTax;
                    model.AuthorizedAmountWithoutTax = await _priceFormatter.FormatPriceAsync(caseDetailCardPayment.AuthorizedAmountWithoutTax, true, false);
                    model.TransactionFeeTax = await _priceFormatter.FormatPriceAsync(caseDetailCardPayment.TransactionFeeTax, true, false);

                    authAmount = authAmount - caseDetailCardPayment.TransactionFeeTax;

                    if (adminPanel && (caseDetailCardPayment.PaymentStatusId == (int)PaymentStatus.Authorized ||
                        caseDetailCardPayment.PaymentStatusId == (int)PaymentStatus.VoidFailed))
                    {
                        var voidUrl = string.Format("/Admin/Case/VoidCaseCreditCardPayment?caseDetailId={0}&authorizeTransactionId={1}",
                                caseDetail.Id, cauth.Id);
                        model.VoidUrl = await _customMessageTokenProvider.RouteUrlDirectAsync(store.Id, voidUrl);
                    }
                }

                if (cauth.TransactionStatusId == (int)AuthorizeTransactionStatus.Expired)
                {
                    var url = "";
                    if (adminPanel)
                    {
                        url = string.Format("/Admin/Case/CaseCreditCardInfo?caseDetailId={0}&cardDetailId={1}&authorizeTransactionId={2}&authorizedAmount={3}&merchantAccountId={4}&authorizedCustomerId={5}",
                                caseDetail.Id, cauth.CustomerCardDetailId, cauth.Id, authAmount, cauth.MerchantAccountId, cauth.CustomerId);
                        model.ReAuthorizeUrl = await _customMessageTokenProvider.RouteUrlDirectAsync(store.Id, url);
                    }
                    else
                    {
                        if (cauth.CustomerId == currentCustomer.Id || caseDetail.CustomerId == currentCustomer.Id)
                        {
                            url = string.Format("/case/casecreditcardinfo/{0}?cardDetailId={1}&authorizeTransactionId={2}&authorizedAmount={3}",
                               caseDetail.Id, cauth.CustomerCardDetailId, cauth.Id, authAmount);
                            model.ReAuthorizeUrl = await _customMessageTokenProvider.RouteUrlDirectAsync(store.Id, url);
                        }
                    }
                }
            }
        }

        #endregion

        #region Configuration

        [AuthorizeAdmin]
        [Area(AreaNames.ADMIN)]
        [CheckPermission(StandardPermission.Configuration.MANAGE_PAYMENT_METHODS)]
        public async Task<IActionResult> Configure()
        {
            //load settings for a chosen store scope
            var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
            var authorizeNetPaymentSettings = await _settingService.LoadSettingAsync<AuthorizeNetPaymentSettings>(storeScope);

            var model = new ConfigurationModel
            {
                ExpireDateOfMonth = authorizeNetPaymentSettings.ExpireDateOfMonth,
                FirstWarningEmailHours = authorizeNetPaymentSettings.FirstWarningEmailHours,
                SecondWarningEmailHours = authorizeNetPaymentSettings.SecondWarningEmailHours,
                ThirdWarningEmailHours = authorizeNetPaymentSettings.ThirdWarningEmailHours,
                ActiveStoreScopeConfiguration = storeScope
            };
            if (storeScope > 0)
            {
                model.ExpireDateOfMonth_OverrideForStore = await _settingService.SettingExistsAsync(authorizeNetPaymentSettings, x => x.ExpireDateOfMonth, storeScope);
                model.FirstWarningEmailHours_OverrideForStore = await _settingService.SettingExistsAsync(authorizeNetPaymentSettings, x => x.FirstWarningEmailHours, storeScope);
                model.SecondWarningEmailHours_OverrideForStore = await _settingService.SettingExistsAsync(authorizeNetPaymentSettings, x => x.SecondWarningEmailHours, storeScope);
                model.ThirdWarningEmailHours_OverrideForStore = await _settingService.SettingExistsAsync(authorizeNetPaymentSettings, x => x.ThirdWarningEmailHours, storeScope);
            }

            return View("~/Plugins/Payments.AuthorizeNet/Views/Configure.cshtml", model);
        }

        [HttpPost]
        [AutoValidateAntiforgeryToken]
        [AuthorizeAdmin]
        [Area(AreaNames.ADMIN)]
        [CheckPermission(StandardPermission.Configuration.MANAGE_PAYMENT_METHODS)]
        public async Task<IActionResult> Configure(ConfigurationModel model)
        {
            //load settings for a chosen store scope
            var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
            var authorizeNetPaymentSettings = await _settingService.LoadSettingAsync<AuthorizeNetPaymentSettings>(storeScope);

            //save settings
            authorizeNetPaymentSettings.ExpireDateOfMonth = model.ExpireDateOfMonth;
            authorizeNetPaymentSettings.FirstWarningEmailHours = model.FirstWarningEmailHours;
            authorizeNetPaymentSettings.SecondWarningEmailHours = model.SecondWarningEmailHours;
            authorizeNetPaymentSettings.ThirdWarningEmailHours = model.ThirdWarningEmailHours;

            /* We do not clear cache after each setting update.
             * This behavior can increase performance because cached settings will not be cleared 
             * and loaded from database after each update */
            await _settingService.SaveSettingOverridablePerStoreAsync(authorizeNetPaymentSettings, x => x.ExpireDateOfMonth, model.ExpireDateOfMonth_OverrideForStore, storeScope, false);
            await _settingService.SaveSettingOverridablePerStoreAsync(authorizeNetPaymentSettings, x => x.FirstWarningEmailHours, model.FirstWarningEmailHours_OverrideForStore, storeScope, false);
            await _settingService.SaveSettingOverridablePerStoreAsync(authorizeNetPaymentSettings, x => x.SecondWarningEmailHours, model.SecondWarningEmailHours_OverrideForStore, storeScope, false);
            await _settingService.SaveSettingOverridablePerStoreAsync(authorizeNetPaymentSettings, x => x.ThirdWarningEmailHours, model.ThirdWarningEmailHours_OverrideForStore, storeScope, false);

            //now clear settings cache
            await _settingService.ClearCacheAsync();

            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Plugins.Saved"));

            return await Configure();
        }

        [HttpPost]
        [AuthorizeAdmin]
        [Area(AreaNames.ADMIN)]
        [CheckPermission(StandardPermission.Configuration.MANAGE_PAYMENT_METHODS)]
        public async Task<IActionResult> ConfigureList(AuthorizeNetMerchantAccountSearchModel searchModel)
        {
            var processor = await AuthorizeNetDefaults.GetAuthorizeNetPaymentProcessor(_paymentPluginManager);
            if (processor == null)
                return await AccessDeniedJsonAsync();

            var merchantAccounts = await _authorizeNetService.GetAllAuthorizeNetMerchantAccounts(pageIndex: searchModel.Page - 1, pageSize: searchModel.PageSize);
            var listObj = merchantAccounts.Select(account =>
                {
                    var model = new AuthorizeNetMerchantAccountModel()
                    {
                        Id = account.Id,
                        FriendlyName = account.FriendlyName,
                        UseSandbox = account.UseSandbox,
                        TransactModeId = account.TransactModeId,
                        TransactMode = ((TransactMode)account.TransactModeId).ToString(),
                        TransactionKey = account.TransactionKey,
                        LoginId = account.LoginId,
                        Active = account.Active,
                        DisplayOrder = account.DisplayOrder,
                        CreatedOnUtc = account.CreatedOnUtc,
                    };

                    return model;
                }).ToList();

            var gridModel = new DataSourceResult
            {
                Data = listObj,
                Total = merchantAccounts.TotalCount
            };

            return Json(gridModel);
        }

        [AuthorizeAdmin]
        [Area(AreaNames.ADMIN)]
        [CheckPermission(StandardPermission.Configuration.MANAGE_PAYMENT_METHODS)]
        public async Task<IActionResult> AddAuthorizeNetPopup()
        {
            var model = new AuthorizeNetMerchantAccountModel
            {
                Active = true
            };

            await PrepairModel(model, null);
            return View("~/Plugins/Payments.AuthorizeNet/Views/AddAuthorizeNetPopup.cshtml", model);
        }

        [HttpPost]
        [AutoValidateAntiforgeryToken]
        [AuthorizeAdmin]
        [Area(AreaNames.ADMIN)]
        [CheckPermission(StandardPermission.Configuration.MANAGE_PAYMENT_METHODS)]
        public async Task<IActionResult> AddAuthorizeNetPopup(AuthorizeNetMerchantAccountModel model)
        {
            var existingMerchantAccount = _authorizeNetService.GetAuthorizeNetMerchantAccountByLoginId(model.LoginId);
            if (existingMerchantAccount != null)
            {
                ModelState.AddModelError("", "Account with the provided login id is already added!");
            }

            if ((await _authorizeNetService.GetAllAuthorizeNetMerchantAccounts(storeId: model.StoreId, active: true)).Count() == 0 && !model.Active)
            {
                ModelState.AddModelError("", "At least one Authorize.net account must be active!");
            }

            if (ModelState.IsValid)
            {
                await _authorizeNetService.InsertAuthorizeNetMerchantAccount(new AuthorizeNetMerchantAccount
                {
                    StoreId = model.StoreId,
                    UseSandbox = model.UseSandbox,
                    TransactModeId = model.TransactModeId,
                    TransactionKey = model.TransactionKey,
                    LoginId = model.LoginId,
                    UseShippingAddressAsBilling = model.UseShippingAddressAsBilling,
                    AdditionalFeePercentage = model.AdditionalFeePercentage,
                    AdditionalFee = model.AdditionalFee,
                    Active = model.Active,
                    DisplayOrder = model.DisplayOrder,
                    FriendlyName = model.FriendlyName,
                });

                ViewBag.RefreshPage = true;
                _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Plugins.Saved"));
            }

            await PrepairModel(model, null);
            return View("~/Plugins/Payments.AuthorizeNet/Views/AddAuthorizeNetPopup.cshtml", model);
        }

        [AuthorizeAdmin]
        [Area(AreaNames.ADMIN)]
        [CheckPermission(StandardPermission.Configuration.MANAGE_PAYMENT_METHODS)]
        public async Task<IActionResult> EditAuthorizeNetPopup(int id)
        {
            var account = await _authorizeNetService.GetAuthorizeNetMerchantAccountById(id);
            if (account == null)
                //no record found with the specified id
                return RedirectToAction("Configure");

            var model = new AuthorizeNetMerchantAccountModel
            {
                Id = account.Id,
                StoreId = account.StoreId,
                UseSandbox = account.UseSandbox,
                TransactModeId = account.TransactModeId,
                TransactionKey = account.TransactionKey,
                LoginId = account.LoginId,
                UseShippingAddressAsBilling = account.UseShippingAddressAsBilling,
                AdditionalFeePercentage = account.AdditionalFeePercentage,
                AdditionalFee = account.AdditionalFee,
                Active = account.Active,
                DisplayOrder = account.DisplayOrder,
                FriendlyName = account.FriendlyName
            };

            await PrepairModel(model, account);
            return View("~/Plugins/Payments.AuthorizeNet/Views/EditAuthorizeNetPopup.cshtml", model);
        }

        [HttpPost]
        [AutoValidateAntiforgeryToken]
        [AuthorizeAdmin]
        [Area(AreaNames.ADMIN)]
        [CheckPermission(StandardPermission.Configuration.MANAGE_PAYMENT_METHODS)]
        public async Task<IActionResult> EditAuthorizeNetPopup(AuthorizeNetMerchantAccountModel model)
        {
            var account = await _authorizeNetService.GetAuthorizeNetMerchantAccountById(model.Id);
            if (account == null)
                //no record found with the specified id
                return RedirectToAction("Configure");

            var existingAccount = await _authorizeNetService.GetAuthorizeNetMerchantAccountByLoginId(model.LoginId);
            if (existingAccount != null && existingAccount.Id != model.Id)
            {
                ModelState.AddModelError("", "Account with the provided login id is already exist!");
            }

            if ((await _authorizeNetService.GetAllAuthorizeNetMerchantAccounts(storeId: model.StoreId, active: true)).Count() == 0 && !model.Active)
            {
                ModelState.AddModelError("", "At least one Authorize.net account must be active!");
            }

            if (ModelState.IsValid)
            {
                account.StoreId = model.StoreId;
                account.UseSandbox = model.UseSandbox;
                account.TransactModeId = model.TransactModeId;
                account.TransactionKey = model.TransactionKey;
                account.LoginId = model.LoginId;
                account.UseShippingAddressAsBilling = model.UseShippingAddressAsBilling;
                account.AdditionalFeePercentage = model.AdditionalFeePercentage;
                account.AdditionalFee = model.AdditionalFee;
                account.Active = model.Active;
                account.DisplayOrder = model.DisplayOrder;
                account.FriendlyName = model.FriendlyName;

                await _authorizeNetService.UpdateAuthorizeNetMerchantAccount(account);

                ViewBag.RefreshPage = true;
                _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Plugins.Saved"));
            }

            await PrepairModel(model, account);
            return View("~/Plugins/Payments.AuthorizeNet/Views/EditAuthorizeNetPopup.cshtml", model);
        }

        #endregion

        #region Card transaction expire details

        [AuthorizeAdmin]
        [Area(AreaNames.ADMIN)]
        [CheckPermission(StandardPermission.Configuration.MANAGE_PAYMENT_METHODS)]
        public IActionResult CardTransactionExpireDetail()
        {
            var model = new CardTransactionExpireDetailSearchModel();
            model.SetGridPageSize();
            return View("~/Plugins/Payments.AuthorizeNet/Views/CardTransactionExpire/CardTransactionExpireDetail.cshtml", model);
        }

        [HttpPost]
        [AuthorizeAdmin]
        [Area(AreaNames.ADMIN)]
        [CheckPermission(StandardPermission.Configuration.MANAGE_PAYMENT_METHODS)]
        public async Task<IActionResult> CardTransactionExpireDetailList(CardTransactionExpireDetailSearchModel searchModel)
        {
            var processor = await AuthorizeNetDefaults.GetAuthorizeNetPaymentProcessor(_paymentPluginManager);
            if (processor == null)
                return await AccessDeniedJsonAsync();

            var cardTransactionExpireDetails = await _authorizeNetService.GetAllCardTransactionExpireDetails(
                name: searchModel.CardName,
                sequenceNumber: searchModel.NumberSequence,
                pageIndex: searchModel.Page - 1,
                pageSize: searchModel.PageSize);
            var listObj = cardTransactionExpireDetails
                .Select(card =>
                {
                    var model = new CardTransactionExpireDetailModel()
                    {
                        Id = card.Id,
                        CardName = card.CardName,
                        Days = card.Days,
                        IsDefault = card.IsDefault,
                        Active = card.Active,
                        AutoUpdateWithoutExpire = card.AutoUpdateWithoutExpire,
                        CreatedOnUtc = card.CreatedOnUtc
                    };

                    return model;
                }).ToList();

            var gridModel = new DataSourceResult
            {
                Data = listObj,
                Total = cardTransactionExpireDetails.TotalCount
            };

            return Json(gridModel);
        }

        [HttpPost]
        [AuthorizeAdmin]
        [Area(AreaNames.ADMIN)]
        [CheckPermission(StandardPermission.Configuration.MANAGE_PAYMENT_METHODS)]
        public async Task<IActionResult> CardSequenceNumbersByCardExpireDetailId(CardSequenceSearchModel searchModel)
        {
            var processor = await AuthorizeNetDefaults.GetAuthorizeNetPaymentProcessor(_paymentPluginManager);
            if (processor == null)
                return await AccessDeniedJsonAsync();

            //try to get a sequence numbers with the card expire detail id
            var cardSequences = await _authorizeNetService.GetCardSequenceByCardTransactionExpireId(searchModel.CardTransactionExpireDetailId,
                pageIndex: searchModel.Page - 1, pageSize: searchModel.PageSize);

            var gridModel = new CardSequenceListModel
            {
                Data = cardSequences.Select(x =>
                {
                    return new CardSequenceModel
                    {
                        Id = x.Id,
                        CardTransactionExpireDetailId = x.CardTransactionExpireDetailId,
                        SequenceNumber = x.SequenceNumber
                    };
                }),
                Total = cardSequences.TotalCount
            };

            return Json(gridModel);
        }

        [AuthorizeAdmin]
        [Area(AreaNames.ADMIN)]
        [CheckPermission(StandardPermission.Configuration.MANAGE_PAYMENT_METHODS)]
        public IActionResult AddCardTransactionExpireDetailPopup()
        {
            var model = new CardTransactionExpireDetailModel
            {
                Active = true,
                Days = _caseSettings.DefaultTransactionExpireDays
            };

            PrepairCardTransactionExpireDetailModel(model, null);
            return View("~/Plugins/Payments.AuthorizeNet/Views/CardTransactionExpire/AddCardTransactionExpireDetailPopup.cshtml", model);
        }

        [HttpPost]
        [AutoValidateAntiforgeryToken]
        [AuthorizeAdmin]
        [Area(AreaNames.ADMIN)]
        [CheckPermission(StandardPermission.Configuration.MANAGE_PAYMENT_METHODS)]
        public async Task<IActionResult> AddCardTransactionExpireDetailPopup(CardTransactionExpireDetailModel model)
        {
            var existingCardExpire = await _authorizeNetService.GetCardTransactionExpireDetailByName(model.CardName);
            if (existingCardExpire != null)
            {
                ModelState.AddModelError("", "Bank with the provided name is already added!");
            }

            if (model.IsDefault && !model.Active)
            {
                ModelState.AddModelError("", "Default detail must needs to be active!");
            }

            if (ModelState.IsValid)
            {
                var cardDetail = new CardTransactionExpireDetail
                {
                    CardName = model.CardName,
                    Days = model.Days,
                    IsDefault = model.IsDefault,
                    Active = model.Active,
                    AutoUpdateWithoutExpire = model.AutoUpdateWithoutExpire,
                };

                //cardDetail.CardTypeId = (int)Enum.Parse(typeof(CreditCardTypeType), model.CardName);
                await _authorizeNetService.InsertCardTransactionExpireDetail(cardDetail);

                ViewBag.RefreshPage = true;
                _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Plugins.Saved"));
                //return RedirectToAction("EditCardTransactionExpireDetailPopup", new { id = cardDetail.Id });
            }

            PrepairCardTransactionExpireDetailModel(model, null);
            return View("~/Plugins/Payments.AuthorizeNet/Views/CardTransactionExpire/AddCardTransactionExpireDetailPopup.cshtml", model);
        }

        [AuthorizeAdmin]
        [Area(AreaNames.ADMIN)]
        [CheckPermission(StandardPermission.Configuration.MANAGE_PAYMENT_METHODS)]
        public async Task<IActionResult> EditCardTransactionExpireDetailPopup(int id)
        {
            var card = await _authorizeNetService.GetCardTransactionExpireDetailById(id);
            if (card == null)
                //no record found with the specified id
                return RedirectToAction("CardTransactionExpireDetail");

            var model = new CardTransactionExpireDetailModel();
            PrepairCardTransactionExpireDetailModel(model, card);
            return View("~/Plugins/Payments.AuthorizeNet/Views/CardTransactionExpire/EditCardTransactionExpireDetailPopup.cshtml", model);
        }

        [HttpPost]
        [AutoValidateAntiforgeryToken]
        [AuthorizeAdmin]
        [Area(AreaNames.ADMIN)]
        [CheckPermission(StandardPermission.Configuration.MANAGE_PAYMENT_METHODS)]
        public async Task<IActionResult> EditCardTransactionExpireDetailPopup(CardTransactionExpireDetailModel model)
        {
            var card = await _authorizeNetService.GetCardTransactionExpireDetailById(model.Id);
            if (card == null)
                //no record found with the specified id
                return RedirectToAction("Configure");

            var existingCardExpire = await _authorizeNetService.GetCardTransactionExpireDetailByName(model.CardName);
            if (existingCardExpire != null && existingCardExpire.Id != model.Id)
            {
                ModelState.AddModelError("", "Bank with the provided name is already added!");
            }

            if (model.IsDefault && !model.Active)
            {
                ModelState.AddModelError("", "Default detail must needs to be active!");
            }

            if (ModelState.IsValid)
            {
                card.CardName = model.CardName;
                card.Days = model.Days;
                card.Active = model.Active;
                card.IsDefault = model.IsDefault;
                card.AutoUpdateWithoutExpire = model.AutoUpdateWithoutExpire;
                //card.CardTypeId = (int)Enum.Parse(typeof(CreditCardTypeType), model.CardName);

                await _authorizeNetService.UpdateCardTransactionExpireDetail(card);

                //setting previous default false
                var defaultCardTransactionExpireDetail = await _authorizeNetService.GetDefaultCardTransactionExpireDetail();
                if (defaultCardTransactionExpireDetail != null && defaultCardTransactionExpireDetail.Id != model.Id)
                {
                    defaultCardTransactionExpireDetail.IsDefault = false;
                    await _authorizeNetService.UpdateCardTransactionExpireDetail(defaultCardTransactionExpireDetail);
                }

                ViewBag.RefreshPage = true;
                _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Plugins.Saved"));
            }

            PrepairCardTransactionExpireDetailModel(model, card);
            return View("~/Plugins/Payments.AuthorizeNet/Views/CardTransactionExpire/EditCardTransactionExpireDetailPopup.cshtml", model);
        }

        #endregion

        #region Sequence Numbers

        [HttpPost]
        [AutoValidateAntiforgeryToken]
        [AuthorizeAdmin]
        [Area(AreaNames.ADMIN)]
        [CheckPermission(StandardPermission.Configuration.MANAGE_PAYMENT_METHODS)]
        public async Task<IActionResult> SequenceNumbers(CardSequenceSearchModel searchModel)
        {
            //prepare model
            var model = await _authorizeNetService.GetCardSequenceByCardTransactionExpireId(searchModel.CardTransactionExpireDetailId,
                pageIndex: searchModel.Page - 1, pageSize: searchModel.PageSize);
            var gridModel = new CardSequenceListModel
            {
                Data = model.Select(x =>
                {
                    return new CardSequenceModel
                    {
                        Id = x.Id,
                        CardTransactionExpireDetailId = x.CardTransactionExpireDetailId,
                        SequenceNumber = x.SequenceNumber
                    };
                }),
                Total = model.TotalCount
            };

            return Json(gridModel);
        }

        [HttpPost]
        [AutoValidateAntiforgeryToken]
        [AuthorizeAdmin]
        [Area(AreaNames.ADMIN)]
        [CheckPermission(StandardPermission.Configuration.MANAGE_PAYMENT_METHODS)]
        public async Task<IActionResult> SequenceNumberUpdate(int CardTransactionExpireDetailId, CardSequenceModel model)
        {
            var cardExpireDetail = await _authorizeNetService.GetCardTransactionExpireDetailById(CardTransactionExpireDetailId);
            if (cardExpireDetail == null)
                return ErrorJson("No card expire detail found!");

            if (!string.IsNullOrEmpty(model.SequenceNumber))
            {
                //try to get a setting with the specified id
                var cardSequence = await _authorizeNetService.GetCardSequenceById(model.Id);
                if (cardSequence == null)
                    return ErrorJson("No card sequence found with the specified id");

                var existingCardSequence = await _authorizeNetService.GetCardSequenceByNumber(model.SequenceNumber);
                if (existingCardSequence != null && existingCardSequence.Id != cardSequence.Id)
                    return ErrorJson("Sequence number is already added!");

                cardSequence.SequenceNumber = model.SequenceNumber;
                await _authorizeNetService.UpdateCardSequence(cardSequence);
            }

            return new NullJsonResult();
        }

        [HttpPost]
        [AutoValidateAntiforgeryToken]
        [AuthorizeAdmin]
        [Area(AreaNames.ADMIN)]
        [CheckPermission(StandardPermission.Configuration.MANAGE_PAYMENT_METHODS)]
        public async Task<IActionResult> SequenceNumberAdd(int CardTransactionExpireDetailId, CardSequenceModel model)
        {
            var cardExpireDetail = await _authorizeNetService.GetCardTransactionExpireDetailById(CardTransactionExpireDetailId);
            if (cardExpireDetail == null)
                return ErrorJson("No card expire detail found!");

            if (!string.IsNullOrEmpty(model.SequenceNumber))
            {
                if (model.SequenceNumber.Length > 6)
                    return ErrorJson("Sequence number can not be greater than 6 chars.");

                var existingCardSequence = await _authorizeNetService.GetCardSequenceByNumber(model.SequenceNumber);
                if (existingCardSequence != null)
                    return ErrorJson("Sequence number is already added!");

                var cardSequence = new CardSequence()
                {
                    SequenceNumber = model.SequenceNumber,
                    CardTransactionExpireDetailId = CardTransactionExpireDetailId
                };
                await _authorizeNetService.InsertCardSequence(cardSequence);

                if (cardExpireDetail.AutoUpdateWithoutExpire)
                {
                    var maskedCreditCardFirstSixNumber = _encryptionService.EncryptText(model.SequenceNumber);
                    var customerCardDetailsWithoutBin = await _authorizeNetService.GetAllCustomerCardDetails(showWithoutExpireDetailOnly: true);
                    foreach (var ccdWithoutBin in customerCardDetailsWithoutBin)
                    {
                        if (!string.IsNullOrEmpty(ccdWithoutBin.MaskedCreditCardFirstSixNumber))
                        {
                            var decryptedFirstSixDigits = _encryptionService.DecryptText(ccdWithoutBin.MaskedCreditCardFirstSixNumber);
                            if (decryptedFirstSixDigits.StartsWith(model.SequenceNumber))
                            {
                                ccdWithoutBin.CardTransactionExpireDetailId = CardTransactionExpireDetailId;
                                await _authorizeNetService.UpdateCustomerCardDetail(ccdWithoutBin);
                            }
                        }
                    }
                }
            }

            return new NullJsonResult();
        }

        [HttpPost]
        [AutoValidateAntiforgeryToken]
        [AuthorizeAdmin]
        [Area(AreaNames.ADMIN)]
        [CheckPermission(StandardPermission.Configuration.MANAGE_PAYMENT_METHODS)]
        public async Task<IActionResult> SequenceNumberDelete(int id)
        {
            //try to get a card sequence with the specified id
            var cardSequence = await _authorizeNetService.GetCardSequenceById(id);
            if (cardSequence == null)
                return ErrorJson("No card sequence found with the specified id");

            await _authorizeNetService.DeleteCardSequence(cardSequence);

            return new NullJsonResult();
        }

        #endregion

        #region Card transaction expire details

        [AuthorizeAdmin]
        [Area(AreaNames.ADMIN)]
        [CheckPermission(StandardPermission.Configuration.MANAGE_PAYMENT_METHODS)]
        public async Task<IActionResult> AuthorizeTransactions()
        {
            var processor = await AuthorizeNetDefaults.GetAuthorizeNetPaymentProcessor(_paymentPluginManager);
            if (processor == null)
                return await AccessDeniedJsonAsync();

            var model = new CardTransactionDetailSearchModel();
            var availableItems = await PaymentTransactionType.CreditCardCollateral.ToSelectListAsync(false);
            foreach (var item in availableItems)
                model.AvailableTransactionTypes.Add(item);
            model.AvailableTransactionTypes.Insert(0, new SelectListItem { Text = await _localizationService.GetResourceAsync("Admin.Common.All"), Value = "0" });

            model.SetGridPageSize();
            return View("~/Plugins/Payments.AuthorizeNet/Views/AuthorizeTransactions.cshtml", model);
        }

        [HttpPost]
        [AutoValidateAntiforgeryToken]
        [AuthorizeAdmin]
        [Area(AreaNames.ADMIN)]
        [CheckPermission(StandardPermission.Configuration.MANAGE_PAYMENT_METHODS)]
        public async Task<IActionResult> AuthorizeTransactionsList(CardTransactionDetailSearchModel searchModel)
        {
            var processor = await AuthorizeNetDefaults.GetAuthorizeNetPaymentProcessor(_paymentPluginManager);
            if (processor == null)
                return await AccessDeniedJsonAsync();

            var startDateValue = !searchModel.StartDate.HasValue ? null
                : (DateTime?)_dateTimeHelper.ConvertToUtcTime(searchModel.StartDate.Value, await _dateTimeHelper.GetCurrentTimeZoneAsync());
            var endDateValue = !searchModel.EndDate.HasValue ? null
                : (DateTime?)_dateTimeHelper.ConvertToUtcTime(searchModel.EndDate.Value, await _dateTimeHelper.GetCurrentTimeZoneAsync()).AddDays(1);

            var customerAuthorizeTranscations = await _authorizeNetService.GetAllCustomerAuthorizeTransactionsWithSP(
                pageIndex: searchModel.Page - 1,
                pageSize: searchModel.PageSize,
                caseNumber: CommonHelper.GetOnlyAlphanumericString(searchModel.CaseNumber),
                transactionTypeId: searchModel.TransactionTypeId,
                authorizedAmount: searchModel.AuthorizedAmount,
                createdFromUtc: startDateValue,
                createdToUtc: endDateValue,
                customerName: searchModel.CustomerName);

            var objList = await customerAuthorizeTranscations.SelectAwait(async cauth =>
            {
                var obj = new CustomerAuthorizeTransactionWithDetail();
                await PrepairCustomerAuthorizeTransactionModel(obj, cauth);

                return obj;
            }).ToListAsync();

            var gridModel = new DataSourceResult
            {
                Data = objList,
                Total = customerAuthorizeTranscations.TotalCount
            };

            return Json(gridModel);
        }

        [HttpPost]
        [AutoValidateAntiforgeryToken]
        [AuthorizeAdmin]
        [Area(AreaNames.ADMIN)]
        [CheckPermission(StandardPermission.Configuration.MANAGE_PAYMENT_METHODS)]
        public async Task<IActionResult> AuthorizeTransactionUpdate(CustomerAuthorizeTransactionWithDetail model)
        {
            var processor = await AuthorizeNetDefaults.GetAuthorizeNetPaymentProcessor(_paymentPluginManager);
            if (processor == null)
                return await AccessDeniedJsonAsync();

            var customerAuthorizeTransaction = await _authorizeNetService.GetCustomerAuthorizeTranscationById(model.Id);
            if (customerAuthorizeTransaction == null || !customerAuthorizeTransaction.Active)
                return ErrorJson("No transaction found or not active");

            customerAuthorizeTransaction.ValidDays = model.ValidDays;
            customerAuthorizeTransaction.PendingValidDays = model.PendingValidDays;
            customerAuthorizeTransaction.PendingValidDaysUpdateOn = model.PendingValidDaysUpdateOn;
            await _authorizeNetService.UpdateCustomerAuthorizeTranscation(customerAuthorizeTransaction);

            return new NullJsonResult();
        }

        [AuthorizeAdmin]
        [Area(AreaNames.ADMIN)]
        [CheckPermission(StandardPermission.Configuration.MANAGE_PAYMENT_METHODS)]
        public async Task<IActionResult> AuthorizeTransactionUpdatePopup(int id)
        {
            var processor = await AuthorizeNetDefaults.GetAuthorizeNetPaymentProcessor(_paymentPluginManager);
            if (processor == null)
                return AccessDeniedView();

            var model = new CustomerAuthorizeTransactionWithDetail();
            var cAuth = await _authorizeNetService.GetCustomerAuthorizeTranscationById(id);
            if (cAuth == null || !cAuth.Active)
            {
                ViewBag.RefreshPage = true;
                return View("~/Plugins/Payments.AuthorizeNet/Views/AuthorizeTransactionUpdatePopup.cshtml", model);
            }

            await PrepairCustomerAuthorizeTransactionModel(model, cAuth);
            return View("~/Plugins/Payments.AuthorizeNet/Views/AuthorizeTransactionUpdatePopup.cshtml", model);
        }

        [HttpPost]
        [AutoValidateAntiforgeryToken]
        [AuthorizeAdmin]
        [Area(AreaNames.ADMIN)]
        [CheckPermission(StandardPermission.Configuration.MANAGE_PAYMENT_METHODS)]
        public async Task<IActionResult> AuthorizeTransactionUpdatePopup(CustomerAuthorizeTransactionWithDetail model)
        {
            var processor = await AuthorizeNetDefaults.GetAuthorizeNetPaymentProcessor(_paymentPluginManager);
            if (processor == null)
                return AccessDeniedView();

            var cAuth = await _authorizeNetService.GetCustomerAuthorizeTranscationById(model.Id);
            if (cAuth == null)
                //no record found with the specified id
                return RedirectToAction("CustomerAuthorizeTransactions");

            if (ModelState.IsValid)
            {
                var caseDetailCardPayment = await _caseService.GetCaseDetailCreditCardPaymentByGuid(cAuth.TransactionGuid);
                if (caseDetailCardPayment != null && model.AuthorizedAmountWithoutTaxValue != caseDetailCardPayment.AuthorizedAmountWithoutTax)
                {
                    var previousAuthorizedAmount = caseDetailCardPayment.AuthorizedAmountWithoutTax;
                    var transactionTax = CommonHelper.CalculateByPercentage(model.AuthorizedAmountWithoutTaxValue, _caseSettings.TransactionPercentAgeOfFee);
                    var totalAuthorizedAmount = model.AuthorizedAmountWithoutTaxValue + transactionTax;

                    caseDetailCardPayment.TransactionFeeTax = transactionTax;
                    caseDetailCardPayment.AuthorizedAmountWithoutTax = model.AuthorizedAmountWithoutTaxValue;
                    caseDetailCardPayment.AuthorizedAmount = totalAuthorizedAmount;
                    await _caseService.UpdateCaseDetailCreditCardPayment(caseDetailCardPayment);

                    await _caseService.InsertCaseDetailNote(new Core.Domain.Cases.CaseDetailNote
                    {
                        CaseDetailId = caseDetailCardPayment.CaseDetailId,
                        CreatedBy = (await _workContext.GetCurrentCustomerAsync()).Id,
                        DisplayToCustomer = true,
                        Note = $"Transaction #{cAuth.Id} amount updated from {previousAuthorizedAmount} to {caseDetailCardPayment.AuthorizedAmountWithoutTax}"
                    });

                    cAuth.AuthorizedAmount = totalAuthorizedAmount;
                }

                cAuth.ValidDays = model.ValidDays;
                cAuth.PendingValidDays = model.PendingValidDays;
                cAuth.PendingValidDaysUpdateOn = model.PendingValidDaysUpdateOn;
                await _authorizeNetService.UpdateCustomerAuthorizeTranscation(cAuth);

                ViewBag.RefreshPage = true;
            }

            await PrepairCustomerAuthorizeTransactionModel(model, cAuth);
            return View("~/Plugins/Payments.AuthorizeNet/Views/AuthorizeTransactionUpdatePopup.cshtml", model);
        }

        #endregion

        #region Customer methods

        public async Task<IActionResult> IPNHandler(IFormCollection form)
        {
            var processor = await AuthorizeNetDefaults.GetAuthorizeNetPaymentProcessor(_paymentPluginManager);
            if (processor == null)
                throw new NopException("AuthorizeNet module cannot be loaded");

            var responseCode = form.Keys.Contains("x_response_code") ? form["x_response_code"].ToString() : string.Empty;

            if (responseCode == "1")
            {
                var transactionId = form.Keys.Contains("x_trans_id") ? form["x_trans_id"].ToString() : string.Empty;

                await processor.ProcessRecurringPayment(transactionId);
            }

            //nothing should be rendered to visitor
            return Content(string.Empty);
        }

        public async Task<IActionResult> CustomerAuthorizeTransactions()
        {
            var currentCustomer = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(currentCustomer))
                return Challenge();

            var processor = await AuthorizeNetDefaults.GetAuthorizeNetPaymentProcessor(_paymentPluginManager);
            if (processor == null)
                return await AccessDeniedJsonAsync();

            var model = new CardTransactionDetailSearchModel();
            var availableItems = await PaymentTransactionType.CreditCardCollateral.ToSelectListAsync(false);
            foreach (var item in availableItems)
                model.AvailableTransactionTypes.Add(item);
            model.AvailableTransactionTypes.Insert(0, new SelectListItem { Text = await _localizationService.GetResourceAsync("Admin.Common.All"), Value = "0" });

            model.SetGridPageSize();
            return View("~/Plugins/Payments.AuthorizeNet/Views/CustomerAuthorizeTransactions.cshtml", model);
        }

        [HttpPost]
        public async Task<IActionResult> CustomerAuthorizeTransactionsList(CardTransactionDetailSearchModel searchModel)
        {
            var currentCustomer = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(currentCustomer))
                return Challenge();

            var processor = await AuthorizeNetDefaults.GetAuthorizeNetPaymentProcessor(_paymentPluginManager);
            if (processor == null)
                return await AccessDeniedJsonAsync();

            var startDateValue = !searchModel.StartDate.HasValue ? null
                : (DateTime?)_dateTimeHelper.ConvertToUtcTime(searchModel.StartDate.Value, await _dateTimeHelper.GetCurrentTimeZoneAsync());
            var endDateValue = !searchModel.EndDate.HasValue ? null
                : (DateTime?)_dateTimeHelper.ConvertToUtcTime(searchModel.EndDate.Value, await _dateTimeHelper.GetCurrentTimeZoneAsync()).AddDays(1);

            var customerAuthorizeTranscations = await _authorizeNetService.GetAllCustomerAuthorizeTransactionsWithSP(
                pageIndex: searchModel.Page - 1,
                pageSize: searchModel.PageSize,
                caseNumber: CommonHelper.GetOnlyAlphanumericString(searchModel.CaseNumber),
                transactionTypeId: searchModel.TransactionTypeId,
                transactionStatusId: searchModel.TransactionStatusId,
                authorizedAmount: searchModel.AuthorizedAmount,
                createdFromUtc: startDateValue,
                createdToUtc: endDateValue,
                customerId: searchModel.CustomerId);

            var objList = await customerAuthorizeTranscations.SelectAwait(async cauth =>
            {
                var obj = new CustomerAuthorizeTransactionWithDetail();
                await PrepairCustomerAuthorizeTransactionModel(obj, cauth);

                return obj;
            }).ToListAsync();

            var gridModel = new DataSourceResult
            {
                Data = objList,
                Total = customerAuthorizeTranscations.TotalCount
            };

            return Json(gridModel);
        }

        public async Task<IActionResult> CustomerAuthorizeTransactionDetailPopup(int id)
        {
            var currentCustomer = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(currentCustomer))
                return Challenge();

            var processor = await AuthorizeNetDefaults.GetAuthorizeNetPaymentProcessor(_paymentPluginManager);
            if (processor == null)
                return AccessDeniedView();

            var cAuth = await _authorizeNetService.GetCustomerAuthorizeTranscationById(id);
            if (cAuth == null)
                //no record found with the specified id
                return RedirectToAction("CustomerAuthorizeTransactions");

            var model = new CustomerAuthorizeTransactionWithDetail();
            await PrepairCustomerAuthorizeTransactionModel(model, cAuth);
            return View("~/Plugins/Payments.AuthorizeNet/Views/CustomerAuthorizeTransactionDetailPopup.cshtml", model);
        }

        #endregion
    }
}