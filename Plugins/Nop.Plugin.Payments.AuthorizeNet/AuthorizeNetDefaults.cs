
using Nop.Core;
using Nop.Core.Infrastructure;
using Nop.Services.Payments;
using Nop.Web.Framework.Themes;

namespace Nop.Plugin.Payments.AuthorizeNet
{
    public static class AuthorizeNetDefaults
    {
        public static string SystemName => "Payments.AuthorizeNet";

        public const string TransactionNotFoundCode = "16";
        public const string TransactionAlreadyVoidedCode = "16";

        public static async Task<AuthorizeNetPaymentProcessor> GetAuthorizeNetPaymentProcessor(IPaymentPluginManager _paymentPluginManager)
        {
            var processor = (await _paymentPluginManager.LoadPluginBySystemNameAsync(SystemName)) as AuthorizeNetPaymentProcessor;
            if (processor != null && await _paymentPluginManager.IsPluginActiveAsync(SystemName) && processor.PluginDescriptor.Installed)
                return processor;

            return null;
        }
    }
}