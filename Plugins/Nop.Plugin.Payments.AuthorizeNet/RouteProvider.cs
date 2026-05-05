using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Nop.Web.Framework;
using Nop.Web.Framework.Mvc.Routing;

namespace Nop.Plugin.Payments.AuthorizeNet
{
    public partial class RouteProvider : IRouteProvider
    {
        public void RegisterRoutes(IEndpointRouteBuilder endpointRouteBuilder)
        {
            //IPN
            endpointRouteBuilder.MapControllerRoute(name: "Plugin.Payments.AuthorizeNet.IPNHandler",
                pattern: "Plugins/PaymentAuthorizeNet/IPNHandler",
                defaults: new { controller = "PaymentAuthorizeNet", action = "IPNHandler" });

            endpointRouteBuilder.MapControllerRoute(name: "Plugin.Payments.AuthorizeNet.CustomerCreditCardDetailList",
                pattern: "plugins/creditcarddetail/customercreditcarddetaillist",
                defaults: new { controller = "CreditCardDetail", action = "CustomerCreditCardDetaillist" });

            endpointRouteBuilder.MapControllerRoute(name: "Plugin.Payments.AuthorizeNet.CreateCustomerCreditCardDetail",
                pattern: "plugins/creditcarddetail/createcustomercreditcarddetail",
                defaults: new { controller = "CreditCardDetail", action = "CreateCustomerCreditCardDetail" });

            endpointRouteBuilder.MapControllerRoute(name: "Plugin.Payments.AuthorizeNet.EditCustomerCreditCardDetail",
                pattern: "plugins/creditcarddetail/editcustomercreditcarddetail/{cardDetailId:min(0)}",
                defaults: new { controller = "CreditCardDetail", action = "EditCustomerCreditCardDetail" });

            endpointRouteBuilder.MapControllerRoute(name: "Plugin.Payments.AuthorizeNet.CustomerAuthorizeTransactions",
                pattern: "plugins/creditcarddetail/customerauthorizetransactions",
                defaults: new { controller = "PaymentAuthorizeNet", action = "CustomerAuthorizeTransactions" });
        }

        public int Priority
        {
            get
            {
                return 0;
            }
        }
    }
}
