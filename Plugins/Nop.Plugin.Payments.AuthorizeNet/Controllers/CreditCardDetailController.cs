using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Core.Domain.Common;
using Nop.Plugin.Payments.AuthorizeNet.Domain;
using Nop.Plugin.Payments.AuthorizeNet.Factories;
using Nop.Plugin.Payments.AuthorizeNet.Models;
using Nop.Plugin.Payments.AuthorizeNet.Services;
using Nop.Services.Cases;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Customers;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Payments;
using Nop.Services.Security;
using Nop.Services.Stores;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Kendoui;
using Nop.Web.Framework.Mvc.Filters;

namespace Nop.Plugin.Payments.AuthorizeNet.Controllers
{
    public class CreditCardDetailController : BasePaymentController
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
        private readonly IEncryptionService _encryptionService;
        private readonly AddressSettings _addressSettings;
        private readonly IAddressService _addressService;
        private readonly ICustomerService _customerService;
        private readonly ICustomWorkflowMessageService _customWorkflowMessageService;
        private readonly ICaseService _caseService;
        private readonly INotificationService _notificationService;

        public CreditCardDetailController(ILocalizationService localizationService,
            ISettingService settingService,
            IStoreContext storeContext,
            IPaymentPluginManager paymentPluginManager,
            IPaymentService paymentService,
            IPermissionService permissionService,
            IPaymentAuthorizeNetModelFactory paymentAuthorizeNetModelFactory,
            IWorkContext workContext,
            IAuthorizeNetService authorizeNetService,
            IEncryptionService encryptionService,
            AddressSettings addressSettings,
            ICustomerService customerService,
            IAddressService addressService,
            ICustomWorkflowMessageService customWorkflowMessageService,
            ICaseService caseService,
            INotificationService notificationService)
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
            _encryptionService = encryptionService;
            _addressSettings = addressSettings;
            _addressService = addressService;
            _customerService = customerService;
            _customWorkflowMessageService = customWorkflowMessageService;
            _caseService = caseService;
            _notificationService = notificationService;
        }


        #region Utilities 

        #endregion

        #region Customer card detail

        public async Task<IActionResult> CreateCustomerCreditCardDetail()
        {
            var processor = await AuthorizeNetDefaults.GetAuthorizeNetPaymentProcessor(_paymentPluginManager);
            if (processor == null)
                throw new NopException("AuthorizeNet module cannot be loaded");

            var model = new CustomerCardDetailModel();
            await _paymentAuthorizeNetModelFactory.PrepairCustomerCardDetailModel(model);
            return View("~/Plugins/Payments.AuthorizeNet/Views/CreditCardDetail/CreateCustomerCreditCardDetail.cshtml", model);
        }

        [HttpPost]
        public async Task<IActionResult> CreateCustomerCreditCardDetail(CustomerCardDetailModel model, IFormCollection form)
        {
            var processor = await AuthorizeNetDefaults.GetAuthorizeNetPaymentProcessor(_paymentPluginManager);
            if (processor == null)
                throw new NopException("AuthorizeNet module cannot be loaded");

            var warnings = await processor.ValidatePaymentFormAsync(form);
            foreach (var warning in warnings)
                ModelState.AddModelError("", warning);

            var currentCustomer = await _workContext.GetCurrentCustomerAsync();
            if (ModelState.IsValid)
            {
                var customerCardDetail = new CustomerCardDetail
                {
                    StoreId = (await _storeContext.GetCurrentStoreAsync()).Id,
                    CustomerId = currentCustomer.Id,
                    CardName = model.CardholderName,
                    CardNumber = CommonHelper.CleanCardNumber(model.CardNumber),
                    CardCvv2 = model.CardCode,
                    CardExpirationMonth = model.ExpireMonth,
                    CardExpirationYear = model.ExpireYear,
                    CardStatusId = (int)CustomerCardDetailStatus.Good
                };

                var cardExpireDetail = _authorizeNetService.GetCardSequenceByCardNumber(0, customerCardDetail.CardNumber);
                if (cardExpireDetail != null)
                    customerCardDetail.CardTransactionExpireDetailId = cardExpireDetail.Id;

                var address = new Address();
                if (model.AvailableAddressId.Equals(Guid.Empty.ToString()))
                {
                    await processor.GetPaymentInfoAsync(form);
                    address = await _addressService.GetAddressByIdAsync(currentCustomer.BillingAddressId ?? 0);
                }
                else
                {
                    address = await _addressService.GetAddressByIdAsync(CommonHelper.ConvertToInteger(model.AvailableAddressId));
                }

                customerCardDetail.AddressId = address.Id;
                var result = await processor.SaveCustomerAndPaymentProfile(customerCardDetail, currentCustomer, address);
                if (result.Errors.Count > 0)
                {
                    model.Successfull = false;
                    _notificationService.ErrorNotification(string.Join(',', result.Errors));
                }
                else
                {
                    await _customWorkflowMessageService.SendCustomerCardDetailAddMessage(currentCustomer, customerCardDetail, (await _workContext.GetWorkingLanguageAsync()).Id);
                    model.Successfull = true;
                    _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Plugins.Payments.AuthorizeNet.CustomerCreditCardDetail.Saved"));

                    return RedirectToRoute("Plugin.Payments.AuthorizeNet.CustomerCreditCardDetailList");
                    //return RedirectToRoute("Plugin.Payments.AuthorizeNet.EditCustomerCreditCardDetail", new { cardDetailId = customerCardDetail.Id });
                }
            }

            await _paymentAuthorizeNetModelFactory.PrepairCustomerCardDetailModel(model);
            return View("~/Plugins/Payments.AuthorizeNet/Views/CreditCardDetail/CreateCustomerCreditCardDetail.cshtml", model);
        }

        public async Task<IActionResult> EditCustomerCreditCardDetail(int cardDetailId = 0)
        {
            var processor = await AuthorizeNetDefaults.GetAuthorizeNetPaymentProcessor(_paymentPluginManager);
            if (processor == null)
                throw new NopException("AuthorizeNet module cannot be loaded");

            var customerCardDetail = await _authorizeNetService.GetCustomerCardDetailById(cardDetailId);
            if (customerCardDetail == null)
                throw new NopException("Card detail not exist against the give identifier!");

            var model = new CustomerCardDetailModel();
            await _paymentAuthorizeNetModelFactory.PrepairCustomerCardDetailModel(model, customerCardDetail);
            model.CardNumber = _encryptionService.DecryptText(customerCardDetail.MaskedCreditCardNumber);

            return View("~/Plugins/Payments.AuthorizeNet/Views/CreditCardDetail/EditCustomerCreditCardDetail.cshtml", model);
        }

        [HttpPost]
        public async Task<IActionResult> EditCustomerCreditCardDetail(CustomerCardDetailModel model, IFormCollection form)
        {
            var processor = await AuthorizeNetDefaults.GetAuthorizeNetPaymentProcessor(_paymentPluginManager);
            if (processor == null)
                throw new NopException("AuthorizeNet module cannot be loaded");

            var customerCardDetail = await _authorizeNetService.GetCustomerCardDetailById(model.Id);
            if (customerCardDetail == null)
                throw new NopException("Card detail not exist against the give identifier!");

            var warnings = await processor.ValidatePaymentFormAsync(form);
            foreach (var warning in warnings)
                ModelState.AddModelError("", warning);

            var currentCustomer = await _workContext.GetCurrentCustomerAsync();
            if (ModelState.IsValid)
            {
                var firstSixDigits = CommonHelper.GetFirstSixDigitsOfCard(model.CardNumber);
                var lastFourDigits = CommonHelper.GetLastFourDigitsOfCard(model.CardNumber);
                var exisitingCardDetails = await _authorizeNetService.GetAllCustomerCardDetails(customerId: currentCustomer.Id);

                var existingCardDetail = exisitingCardDetails.Where(x => x.MaskedCreditCardFirstSixNumber == firstSixDigits
                    && x.MaskedCreditCardNumber == lastFourDigits).FirstOrDefault();

                customerCardDetail.StoreId = (await _storeContext.GetCurrentStoreAsync()).Id;
                customerCardDetail.CustomerId = currentCustomer.Id;
                customerCardDetail.CardName = model.CardholderName;
                customerCardDetail.CardNumber = CommonHelper.CleanCardNumber(model.CardNumber);
                customerCardDetail.CardCvv2 = model.CardCode;
                customerCardDetail.CardExpirationMonth = model.ExpireMonth;
                customerCardDetail.CardExpirationYear = model.ExpireYear;
                customerCardDetail.CardStatusId = (int)CustomerCardDetailStatus.Good;

                var cardExpireDetail = _authorizeNetService.GetCardSequenceByCardNumber(0, customerCardDetail.CardNumber);
                if (cardExpireDetail != null)
                    customerCardDetail.CardTransactionExpireDetailId = cardExpireDetail.Id;

                var address = new Address();
                if (model.AvailableAddressId.Equals(Guid.Empty.ToString()))
                {
                    await processor.GetPaymentInfoAsync(form);
                    address = await _addressService.GetAddressByIdAsync(currentCustomer.BillingAddressId ?? 0);
                }
                else
                {
                    address = await _addressService.GetAddressByIdAsync(CommonHelper.ConvertToInteger(model.AvailableAddressId));
                }

                customerCardDetail.AddressId = address.Id;
                var result = await processor.SaveCustomerAndPaymentProfile(customerCardDetail, currentCustomer, address, true, true);
                if (result.Errors.Count > 0)
                {
                    model.Successfull = false;
                    _notificationService.ErrorNotification(string.Join(',', result.Errors));
                }
                else
                {
                    if (existingCardDetail == null)
                    {
                        customerCardDetail = await _authorizeNetService.GetCustomerCardDetailById(model.Id);
                        await _customWorkflowMessageService.SendCustomerCardDetailAddMessage(currentCustomer, customerCardDetail, (await _workContext.GetWorkingLanguageAsync()).Id);
                    }

                    model.Successfull = true;
                    _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Plugins.Payments.AuthorizeNet.CustomerCreditCardDetail.Saved"));

                    return RedirectToRoute("Plugin.Payments.AuthorizeNet.CustomerCreditCardDetailList");
                    //return RedirectToRoute("Plugin.Payments.AuthorizeNet.EditCustomerCreditCardDetail", new { cardDetailId = customerCardDetail.Id });
                }
            }

            await _paymentAuthorizeNetModelFactory.PrepairCustomerCardDetailModel(model, customerCardDetail);
            return View("~/Plugins/Payments.AuthorizeNet/Views/CreditCardDetail/EditCustomerCreditCardDetail.cshtml", model);
        }

        public async Task<IActionResult> CustomerCreditCardDetailList()
        {
            var currentCustomer = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(currentCustomer))
                return Challenge();

            var processor = await AuthorizeNetDefaults.GetAuthorizeNetPaymentProcessor(_paymentPluginManager);
            if (processor == null)
                throw new NopException("AuthorizeNet module cannot be loaded");

            var searchModel = new CustomerCardDetailSearchModel();
            await _paymentAuthorizeNetModelFactory.PrepairCustomerCardDetailSearchModel(searchModel);

            return View("~/Plugins/Payments.AuthorizeNet/Views/CreditCardDetail/CustomerCreditCardDetailList.cshtml", searchModel);
        }

        [HttpPost]
        public async Task<IActionResult> CustomerCreditCardDetailList(CustomerCardDetailSearchModel searchModel)
        {
            var processor = await AuthorizeNetDefaults.GetAuthorizeNetPaymentProcessor(_paymentPluginManager);
            if (processor == null)
                return await AccessDeniedJsonAsync();

            searchModel.CustomerId = (await _workContext.GetCurrentCustomerAsync()).Id;
            var gridModel = await _paymentAuthorizeNetModelFactory.CreditCardDetailSearchList(searchModel);
            return Json(gridModel);
        }

        [HttpPost]
        public async Task<IActionResult> ToggleCreditCardHold(int id, bool isOnHold)
        {
            var currentCustomer = await _workContext.GetCurrentCustomerAsync();
            if (!await _customerService.IsRegisteredAsync(currentCustomer))
                return Challenge();

            var processor = await AuthorizeNetDefaults.GetAuthorizeNetPaymentProcessor(_paymentPluginManager);
            if (processor == null)
                return Json(new { success = false, message = "AuthorizeNet module cannot be loaded!" });

            var customerCardDetail = await _authorizeNetService.GetCustomerCardDetailById(id);
            if (customerCardDetail == null)
                return Json(new { success = false, message = "Card detail not exist against the give identifier!" });

            customerCardDetail.IsOnHold = !isOnHold;
            await _authorizeNetService.UpdateCustomerCardDetail(customerCardDetail);

            return Json(new { success = true });
        }

        #endregion

        #region Admin customer card detail

        [AuthorizeAdmin]
        [Area(AreaNames.ADMIN)]
        [CheckPermission(StandardPermission.Cases.CASES_VIEW)]
        public async Task<IActionResult> CreditCardDetailsList()
        {
            var processor = await AuthorizeNetDefaults.GetAuthorizeNetPaymentProcessor(_paymentPluginManager);
            if (processor == null)
                throw new NopException("AuthorizeNet module cannot be loaded");

            var searchModel = new CustomerCardDetailSearchModel();
            await _paymentAuthorizeNetModelFactory.PrepairCustomerCardDetailSearchModel(searchModel);
            
            return View("~/Plugins/Payments.AuthorizeNet/Views/CreditCardDetail/CreditCardDetailsList.cshtml", searchModel);
        }

        [HttpPost]
        [AuthorizeAdmin]
        [Area(AreaNames.ADMIN)]
        [CheckPermission(StandardPermission.Cases.CASES_VIEW)]
        public async Task<IActionResult> CreditCardDetailsList(CustomerCardDetailSearchModel searchModel)
        {
            var processor = await AuthorizeNetDefaults.GetAuthorizeNetPaymentProcessor(_paymentPluginManager);
            if (processor == null)
                return await AccessDeniedJsonAsync();

            var gridModel = await _paymentAuthorizeNetModelFactory.CreditCardDetailSearchList(searchModel);
            return Json(gridModel);
        }

        [HttpPost]
        [AuthorizeAdmin]
        [Area(AreaNames.ADMIN)]
        [CheckPermission(StandardPermission.Cases.CASES_VIEW)]
        public async Task<IActionResult> CreditCardDetailsWithoutBinList(CustomerCardDetailSearchModel searchModel)
        {
            var processor = await AuthorizeNetDefaults.GetAuthorizeNetPaymentProcessor(_paymentPluginManager);
            if (processor == null)
                return await AccessDeniedJsonAsync();

            var customerCardDetails = await _authorizeNetService.GetAllCustomerCardDetails(pageIndex: searchModel.Page - 1,
                pageSize: searchModel.PageSize,
                showWithoutExpireDetailOnly: true);

            var customerCardDetailsList = await customerCardDetails.SelectAwait(async cardDetail =>
            {
                var model = new CustomerCardDetailOverviewModel()
                {
                    Id = cardDetail.Id,
                    CustomerId = cardDetail.CustomerId,
                    ExpireMonth = cardDetail.CardExpirationMonth + "/" + cardDetail.CardExpirationYear.Substring(2, 2)
                };
                model.CardNumber = _encryptionService.DecryptText(cardDetail.MaskedCreditCardFirstSixNumber);

                var activeCustomerAuthTran = (await _authorizeNetService.GetAllCustomerAuthorizeTransactions(cardDetailId: cardDetail.Id, 
                    overrideActive: true)).FirstOrDefault();
                if (activeCustomerAuthTran != null)
                {
                    var caseDetail = await _caseService.GetCaseDetailByCreditCardPaymentGuid(activeCustomerAuthTran.TransactionGuid);
                    if (caseDetail != null)
                    {
                        model.CaseDetailId = caseDetail.Id;
                        model.CaseNumberDetail = caseDetail.CaseNumberDetail;
                    }
                }

                return model;
            }).ToListAsync();

            var gridModel = new DataSourceResult
            {
                Data = customerCardDetailsList,
                Total = customerCardDetails.TotalCount
            };

            return Json(gridModel);
        }

        #endregion
    }
}