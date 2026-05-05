using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Payments.AuthorizeNet.Models
{
    public partial record CustomerCardDetailOverviewModel : BaseNopEntityModel
    {
        public CustomerCardDetailOverviewModel()
        {
        }
        public int CustomerId { get; set; }

        public int CaseDetailId { get; set; }
        public string CaseNumberDetail { get; set; }

        [NopResourceDisplayName("Payment.CustomerName")]
        public string CustomerName { get; set; }

        [NopResourceDisplayName("Payment.CardholderName")]
        public string CardholderName { get; set; }

        [NopResourceDisplayName("Payment.CardNumber")]
        public string CardNumber { get; set; }

        [NopResourceDisplayName("Payment.ExpirationDate")]
        public string ExpireMonth { get; set; }

        [NopResourceDisplayName("Payment.ExpirationDate")]
        public string ExpireYear { get; set; }

        [NopResourceDisplayName("Payment.AuthorizationDaysLeft")]
        public int? AuthorizationDaysLeft { get; set; }

        [NopResourceDisplayName("Payment.CardCode")]
        public string CardCode { get; set; }

        [NopResourceDisplayName("Payment.Address")]
        public string AvailableAddressId { get; set; }

        [NopResourceDisplayName("Payment.CardStatus")]
        public int CardStatusId { get; set; }

        [NopResourceDisplayName("Payment.CardStatus")]
        public string CardStatus { get; set; }
    }
}