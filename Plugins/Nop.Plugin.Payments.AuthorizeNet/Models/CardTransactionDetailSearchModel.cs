using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Payments.AuthorizeNet.Models
{
    /// <summary>
    /// Represents card transaction expire detail search model
    /// </summary>
    public partial record CardTransactionDetailSearchModel : BaseSearchModel
    {
        public CardTransactionDetailSearchModel()
        {
            AvailableTransactionTypes = new List<SelectListItem>();
        }
        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.CardTransactionDetail.Fields.Customer")]
        public int CustomerId { get; set; }

        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.CardTransactionDetail.Fields.Customer")]
        public string CustomerName { get; set; }

        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.CardTransactionDetail.Fields.CaseNumber")]
        public string CaseNumber { get; set; }

        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.CardTransactionDetail.Fields.AuthorizedAmount")]
        public decimal AuthorizedAmount { get; set; }

        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.CardTransactionDetail.Fields.TransactionType")]
        public int TransactionTypeId { get; set; }

        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.CardTransactionDetail.Fields.TransactionStatus")]
        public int TransactionStatusId { get; set; }

        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.CardTransactionDetail.Fields.StartDate")]
        public DateTime? StartDate { get; set; }

        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.CardTransactionDetail.Fields.EndDate")]
        public DateTime? EndDate { get; set; }

        public IList<SelectListItem> AvailableTransactionTypes { get; set; }

        public IList<SelectListItem> AvailableTransactionStatuses { get; set; }
    }
}