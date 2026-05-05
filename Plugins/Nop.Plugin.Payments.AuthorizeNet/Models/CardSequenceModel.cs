using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Payments.AuthorizeNet.Models
{
    public partial record CardSequenceModel : BaseNopEntityModel
    {
        public CardSequenceModel()
        {
        }
        public int CardTransactionExpireDetailId { get; set; }

        [NopResourceDisplayName("Payment.SequenceNumber")]
        public string SequenceNumber { get; set; }
    }

    /// <summary>
    /// Represents card sequence list model
    /// </summary>
    public partial record CardSequenceListModel : BasePagedListModel<CardSequenceModel>
    {
    }

    /// <summary>
    /// Represents a card sequence search model
    /// </summary>
    public partial record CardSequenceSearchModel : BaseSearchModel
    {
        public int CardTransactionExpireDetailId { get; set; }
    }

}