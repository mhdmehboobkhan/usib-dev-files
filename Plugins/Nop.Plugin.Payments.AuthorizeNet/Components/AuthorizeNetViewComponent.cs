using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Core;
using Nop.Core.Domain.Common;
using Nop.Plugin.Payments.AuthorizeNet.Domain;
using Nop.Plugin.Payments.AuthorizeNet.Factories;
using Nop.Plugin.Payments.AuthorizeNet.Models;
using Nop.Plugin.Payments.AuthorizeNet.Services;
using Nop.Services.Cases;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Directory;
using Nop.Services.Localization;
using Nop.Services.Payments;
using Nop.Services.Security;
using Nop.Web.Framework.Components;

namespace Nop.Plugin.Payments.AuthorizeNet.Components
{
    public class AuthorizeNetViewComponent : NopViewComponent
    {
        private readonly IPaymentAuthorizeNetModelFactory _paymentAuthorizeNetModelFactory;
        private readonly IPaymentPluginManager _paymentPluginManager;
        private readonly IAuthorizeNetService _authorizeNetService;
        private readonly IWorkContext _workContext;
        private readonly ILocalizationService _localizationService;
        private readonly IEncryptionService _encryptionService;
        private readonly AuthorizeNetPaymentSettings _authorizeNetPaymentSettings;
        private readonly IPermissionService _permissionService;
        private readonly ICaseService _caseService;
        private readonly ICustomerService _customerService;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public AuthorizeNetViewComponent(IPaymentAuthorizeNetModelFactory paymentAuthorizeNetModelFactory,
            IPaymentPluginManager paymentPluginManager,
            IAuthorizeNetService authorizeNetService,
            IWorkContext workContext,
            ILocalizationService localizationService,
            IEncryptionService encryptionService,
            AuthorizeNetPaymentSettings authorizeNetPaymentSettings,
            IPermissionService permissionService,
            ICaseService caseService,
            ICustomerService customerService,
            IHttpContextAccessor httpContextAccessor)
        {
            _paymentAuthorizeNetModelFactory = paymentAuthorizeNetModelFactory;
            _paymentPluginManager = paymentPluginManager;
            _authorizeNetService = authorizeNetService;
            _workContext = workContext;
            _localizationService = localizationService;
            _encryptionService = encryptionService;
            _authorizeNetPaymentSettings = authorizeNetPaymentSettings;
            _permissionService = permissionService;
            _caseService = caseService;
            _customerService = customerService;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<IViewComponentResult> InvokeAsync(bool? byPassTransactionCheck = null,
            int merchantAccountId = 0, int caseDetailId = 0,
            int authorizeTransactionId = 0, int cardDetailId = 0)
        {
            var processor = await AuthorizeNetDefaults.GetAuthorizeNetPaymentProcessor(_paymentPluginManager);
            if (processor == null)
                throw new NopException("AuthorizeNet module cannot be loaded");

            var model = new PaymentInfoModel
            {
                ExpireYears = _paymentAuthorizeNetModelFactory.ExpireYears(),
                ExpireMonths = _paymentAuthorizeNetModelFactory.ExpireMonths(),
            };

            var currentCustomer = await _workContext.GetCurrentCustomerAsync();
            var isAdmin = await _customerService.IsAdminAsync(currentCustomer);

            model.IsGuest = await _customerService.IsGuestAsync(currentCustomer);

            if (!model.IsGuest)
            {
                var customerId = currentCustomer.Id;

                if (isAdmin)
                {
                    var caseDetail = await _caseService.GetCaseDetailById(caseDetailId);
                    if (caseDetail != null)
                        customerId = caseDetail.CustomerId;
                }

                var authorizeTransaction =
                    await _authorizeNetService.GetCustomerAuthorizeTranscationById(authorizeTransactionId);

                if (authorizeTransaction != null)
                    customerId = authorizeTransaction.CustomerId;

                var showOnlyAvailable = !byPassTransactionCheck.HasValue || !byPassTransactionCheck.Value;

                var customerCardDetails = await _authorizeNetService.GetAllCustomerCardDetails(customerId: customerId,
                                               showOnlyAvailable: showOnlyAvailable);

                foreach (var c in customerCardDetails)
                {
                    if (string.IsNullOrEmpty(c.CardExpirationYear) ||
                        string.IsNullOrEmpty(c.CardExpirationMonth))
                        continue;

                    var enteredDate = new DateTime(
                        int.Parse(c.CardExpirationYear),
                        int.Parse(c.CardExpirationMonth),
                        _authorizeNetPaymentSettings.ExpireDateOfMonth);

                    bool isCardAllowed = false;

                    if (authorizeTransactionId > 0)
                    {
                        if (DateTime.UtcNow.Date < CommonHelper.GetMonthStartAndEnd(enteredDate).monthEnd &&
                            (c.CardStatusId == (int)CustomerCardDetailStatus.Good ||
                             c.CardStatusId == (int)CustomerCardDetailStatus.ExpireSoon))
                        {
                            isCardAllowed = true;
                        }
                    }
                    else if (DateTime.UtcNow.Date < enteredDate.Date &&
                             c.CardStatusId == (int)CustomerCardDetailStatus.Good)
                    {
                        isCardAllowed = true;
                    }

                    if (!isCardAllowed)
                        continue;

                    model.StoredCards.Add(new SelectListItem
                    {
                        Text = _encryptionService.DecryptText(c.MaskedCreditCardNumber),
                        Value = c.Id.ToString()
                    });
                }

                // Add "New Card"
                model.StoredCards.Add(new SelectListItem
                {
                    Text = await _localizationService.GetResourceAsync("Plugins.Payments.AuthorizeNet.Fields.StoredCard.NewCard"),
                    Value = Guid.Empty.ToString()
                });
                if (cardDetailId > 0)
                    model.StoredCardId = CommonHelper.ConvertToString(cardDetailId);

                // Addresses
                model.AvailableAddress = await _paymentAuthorizeNetModelFactory.ExistingAddresses(customerId);
                model.AvailableAddress.Add(new SelectListItem
                {
                    Text = await _localizationService.GetResourceAsync("Checkout.NewAddress"),
                    Value = Guid.Empty.ToString()
                });

                // Merchant Accounts (Admin only)
                if (CommonHelper.IsAdminArea(_httpContextAccessor.HttpContext))
                {
                    var merchantAccounts =
                        await _authorizeNetService.GetAllAuthorizeNetMerchantAccounts();

                    foreach (var account in merchantAccounts)
                    {
                        model.AvailableMerchantAccounts.Add(new SelectListItem
                        {
                            Text = string.IsNullOrEmpty(account.FriendlyName)
                                ? account.Id.ToString()
                                : account.FriendlyName,
                            Value = account.Id.ToString(),
                            Selected = merchantAccountId > 0 &&
                                       account.Id == merchantAccountId
                        });
                    }
                }

                // POST Handling (restore form values properly)
                if (CommonHelper.AreStringsEqual(Request.Method, "POST"))
                {
                    var form = Request.Form;

                    model.StoredCardId = form["StoredCardId"];
                    model.AvailableAddressId = form["AvailableAddressId"];
                    model.CardholderName = form["CardholderName"];
                    model.CardNumber = form["CardNumber"];
                    model.CardCode = form["CardCode"];
                    model.ExpireMonth = form["ExpireMonth"];
                    model.ExpireYear = form["ExpireYear"];
                }
            }
            await _paymentAuthorizeNetModelFactory.PrepareAddressModel(model.BillingNewAddress);

            return View("~/Plugins/Payments.AuthorizeNet/Views/PaymentInfo.cshtml", model);
        }
    }
}