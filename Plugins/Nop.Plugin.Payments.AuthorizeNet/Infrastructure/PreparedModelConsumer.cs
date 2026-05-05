using Nop.Core;
using Nop.Services.Customers;
using Nop.Services.Events;
using Nop.Services.Localization;
using Nop.Web.Framework.Events;
using Nop.Web.Framework.Models;
using Nop.Web.Models.Customer;

namespace Nop.Plugin.Payments.AuthorizeNet.Infrastructure
{
    public class PreparedModelConsumer : IConsumer<ModelPreparedEvent<BaseNopModel>>
    {
        private readonly ILocalizationService _localizationService;
        private readonly IWorkContext _workContext;
        private readonly ICustomerService _customerService;

        public PreparedModelConsumer(ILocalizationService localizationService,
            IWorkContext workContext,
            ICustomerService customerService)
        {
            _localizationService = localizationService;
            _workContext = workContext;
            _customerService = customerService;
        }

        public virtual async Task HandleEventAsync(ModelPreparedEvent<BaseNopModel> eventMessage)
        {
            var currentCustomer = await _workContext.GetCurrentCustomerAsync();
            if (eventMessage?.Model is CustomerNavigationModel customerNavigationModel && await _customerService.IsRegisteredAsync(currentCustomer))
            {
                var cardListItem = new CustomerNavigationItemModel
                {
                    RouteName = "Plugin.Payments.AuthorizeNet.CustomerCreditCardDetaillist",
                    Title = await _localizationService.GetResourceAsync("plugins.payments.authorizenet.customercreditcarddetaillist"),
                    Tab = (int)AuthorizeNetPluginNavigationEnum.CustomerCreditCardDetailList,
                    ItemClass = "fas fa-credit-card"
                };

                var transactionsItem = new CustomerNavigationItemModel
                {
                    RouteName = "Plugin.Payments.AuthorizeNet.CustomerAuthorizeTransactions",
                    Title = await _localizationService.GetResourceAsync("plugins.payments.authorizenet.CustomerAuthorizeTransactions"),
                    Tab = (int)AuthorizeNetPluginNavigationEnum.CustomerAuthorizeTransactions,
                    ItemClass = "fas fa-dollar"
                };

                var contactTab = customerNavigationModel.CustomerNavigationItems.Where(x => x.Tab == (int)CustomerNavigationEnum.ContactInformations).FirstOrDefault();
                if (contactTab != null)
                {
                    customerNavigationModel.CustomerNavigationItems.Insert(
                        customerNavigationModel.CustomerNavigationItems.IndexOf(contactTab), transactionsItem);

                    customerNavigationModel.CustomerNavigationItems.Insert(
                        customerNavigationModel.CustomerNavigationItems.IndexOf(contactTab), cardListItem);
                }
            }
        }
    }
}
