using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Payments.AuthorizeNet.Models
{
    public partial record CustomerCardDetailModel : BaseNopEntityModel
    {
        public CustomerCardDetailModel()
        {
            ExpireMonths = new List<SelectListItem>();
            ExpireYears = new List<SelectListItem>();
            AvailableAddress = new List<SelectListItem>();
            BillingNewAddress = new AddressModel();
        }
        public int CustomerId { get; set; }

        [NopResourceDisplayName("Payment.CustomerName")]
        public string CustomerName { get; set; }
        public string CustomerEmail { get; set; }

        [NopResourceDisplayName("Payment.CardholderName")]
        public string CardholderName { get; set; }

        [NopResourceDisplayName("Payment.CardNumber")]
        public string CardNumber { get; set; }

        [NopResourceDisplayName("Payment.ExpirationDate")]
        public string ExpireMonth { get; set; }

        [NopResourceDisplayName("Payment.ExpirationDate")]
        public string ExpireYear { get; set; }

        public int? CaseDetailId { get; set; }
        [NopResourceDisplayName("Payment.AuthorizationDaysLeft")]
        public int? AuthorizationDaysLeft { get; set; }

        [NopResourceDisplayName("Payment.CardCode")]
        public string CardCode { get; set; }

        [NopResourceDisplayName("Payment.Address")]
        public string AvailableAddressId { get; set; }
        public string AddressHtml { get; set; }

        [NopResourceDisplayName("Payment.IsOnHold")]
        public bool IsOnHold { get; set; }

        [NopResourceDisplayName("Payment.CardStatus")]
        public int CardStatusId { get; set; }

        [NopResourceDisplayName("Payment.CardStatus")]
        public string CardStatus { get; set; }

        public bool Successfull { get; set; }
        public string Result { get; set; }
        public AddressModel BillingNewAddress { get; set; }

        public IList<SelectListItem> ExpireMonths { get; set; }
        public IList<SelectListItem> ExpireYears { get; set; }
        public IList<SelectListItem> AvailableAddress { get; set; }
    }

    /// <summary>
    /// Represents customer credit card detail search model
    /// </summary>
    public partial record CustomerCardDetailListModel : BasePagedListModel<CustomerCardDetailModel>
    {
    }

    /// <summary>
    /// Represents a customer credit card detail search model
    /// </summary>
    public partial record CustomerCardDetailSearchModel : BaseSearchModel
    {
        public CustomerCardDetailSearchModel()
        {
            CardStatusIds = new List<int>();
            AvailableCardStatuses = new List<SelectListItem>();
        }

        public int CustomerId { get; set; }

        [NopResourceDisplayName("Payment.List.ApplicantFirstName")]
        public string ApplicantFirstName { get; set; }

        [NopResourceDisplayName("Payment.List.ApplicantLastName")]
        public string ApplicantLastName { get; set; }

        [NopResourceDisplayName("Payment.List.ApplicantEmail")]
        public string ApplicantEmail { get; set; }

        [NopResourceDisplayName("Payment.List.LeaveDaysLeft")]
        public bool LeaveDaysLeft { get; set; }

        [NopResourceDisplayName("Payment.List.DaysLeft")]
        public int DaysLeft { get; set; }

        [NopResourceDisplayName("Payment.List.CardStatus")]
        public IList<int> CardStatusIds { get; set; }

        public IList<SelectListItem> AvailableCardStatuses { get; set; }
    }
}