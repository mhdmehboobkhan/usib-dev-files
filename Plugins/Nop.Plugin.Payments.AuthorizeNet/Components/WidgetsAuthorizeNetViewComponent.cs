using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Core.Caching;
using Nop.Plugin.Payments.AuthorizeNet.Domain;
using Nop.Plugin.Payments.AuthorizeNet.Models;
using Nop.Plugin.Payments.AuthorizeNet.Services;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Media;
using Nop.Services.Messages;
using Nop.Services.Security;
using Nop.Web.Framework.Components;
using Nop.Web.Framework.Infrastructure;
using Nop.Web.Models.Cases;

namespace Nop.Plugin.Widgets.AuthorizeNet.Components
{
    public class WidgetsAuthorizeNetViewComponent : NopViewComponent
    {
        private readonly ILogger _logger;
        private readonly IAuthorizeNetService _authorizeNetService;
        private readonly IWorkContext _workContext;
        private readonly IEncryptionService _encryptionService;
        private readonly ILocalizationService _localizationService;
        private readonly INotificationService _notificationService;

        public WidgetsAuthorizeNetViewComponent(ILogger logger,
            IAuthorizeNetService authorizeNetService,
            IWorkContext workContext,
            IEncryptionService encryptionService,
            ILocalizationService localizationService,
            INotificationService notificationService)
        {
            _logger = logger;
            _authorizeNetService = authorizeNetService;
            _workContext = workContext;
            _encryptionService = encryptionService;
            _localizationService = localizationService;
            _notificationService = notificationService;
        }

        public async Task<IViewComponentResult> InvokeAsync(string widgetZone, object additionalData)
        {
            var routeData = Url.ActionContext.RouteData;
            try
            {
                var controller = routeData.Values["controller"];
                var action = routeData.Values["action"];

                if (controller == null || action == null)
                    return Content("");

                var currentCustomer = await _workContext.GetCurrentCustomerAsync();
                var model = new WidgetModel();

                if (widgetZone == PublicWidgetZones.CaseDetailHeader.ToString() && additionalData != null)
                {
                    var caseDetailModel = additionalData as CaseDetailBailBondModel;
                    if (caseDetailModel.AuthorizeTransactionId > 0)
                    {
                        var transaction = await _authorizeNetService.GetCustomerAuthorizeTranscationById(caseDetailModel.AuthorizeTransactionId);
                        if (transaction != null)
                        {
                            //if (!transaction.Active)
                            //{
                            //    _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Plugins.Payments.AuthorizeNet.AuthorizeTransactions.NotActive"), true);
                            //}
                            //else 
                            if (transaction.TransactionStatusId == (int)AuthorizeTransactionStatus.Reauthorized)
                            {
                                _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Plugins.Payments.AuthorizeNet.AuthorizeTransactions.Authorized"), true);
                            }
                        }
                    }

                    return Content("");
                }

                //if (controller.ToString().ToLower() == "paymentauthorizenet")
                //{
                //    var actionName = action.ToString().ToLower();
                //    if (actionName == "customercreditcarddetail" || actionName == "createcustomercreditcarddetail" || actionName == "editcustomercreditcarddetail" || actionName == "customercreditcarddetaillist")
                //        model.CustomerDetailActive = true;
                //    else if(actionName == "customerauthorizetransactions")
                //        model.CustomerAuthorizeTransactionsActive = true;
                //}

                //if (widgetZone == PublicWidgetZones.AccountNavigationAfter.ToString())
                //{
                //    return View("~/Plugins/Payments.AuthorizeNet/Views/AccountNavigation.cshtml", model);
                //}

                if (controller.ToString().ToLower() == "home" && action.ToString().ToLower() == "dashboard"
                    && widgetZone == AdminWidgetZones.DashboardCommonstatisticsAfter.ToString())
                {

                    var customerCardDetails = await _authorizeNetService.GetAllCustomerCardDetails(customerId: currentCustomer.Id);
                    if (customerCardDetails.Count > 0)
                    {
                        foreach (var card in customerCardDetails)
                        {
                            model.CardStatusId = card.CardStatusId;
                            model.CardStatus = await _localizationService.GetLocalizedEnumAsync(card.CardStatus);
                            model.CardNumber = _encryptionService.DecryptText(card.MaskedCreditCardNumber);
                            model.CardType = card.CardType;
                        }
                    }
                    else
                    {
                        model.CardStatus = "n/a";
                        model.CardNumber = "XXXX-XXXX";
                        model.CardType = "No card on file";
                    }

                    return View("~/Plugins/Payments.AuthorizeNet/Views/CustomerBillingStatus.cshtml", model);
                }


                if (controller.ToString().ToLower() == "home" && action.ToString().ToLower() == "index"
                    && widgetZone == AdminWidgetZones.DashboardBottom.ToString())
                {
                    return View("~/Plugins/Payments.AuthorizeNet/Views/AdminDashboardReports.cshtml", model);
                }

            }
            catch (Exception ex)
            {
                await _logger.ErrorAsync("Error calling authorize .net widget", ex);
            }

            return Content("");
        }
    }
}
