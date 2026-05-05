using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Payments.AuthorizeNet.Models
{
    /// <summary>
    /// Represents card transaction expire detail model
    /// </summary>
    public partial record CardTransactionExpireDetailModel : BaseNopEntityModel
    {
        public CardTransactionExpireDetailModel()
        {
        }

        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.CardTransactionExpireDetail.Fields.CardName")]
        public string CardName { get; set; }

        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.CardTransactionExpireDetail.Fields.Days")]
        public int Days { get; set; }

        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.CardTransactionExpireDetail.Fields.NumberSequence")]
        public string NumberSequence { get; set; }

        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.CardTransactionExpireDetail.Fields.AutoUpdateWithoutExpire")]
        public bool AutoUpdateWithoutExpire { get; set; }

        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.CardTransactionExpireDetail.Fields.IsDefault")]
        public bool IsDefault { get; set; }

        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.CardTransactionExpireDetail.Fields.Active")]
        public bool Active { get; set; }

        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.CardTransactionExpireDetail.Fields.CreatedOnUtc")]
        public DateTime CreatedOnUtc { get; set; }
    }

    /// <summary>
    /// Represents card transaction expire detail list model
    /// </summary>
    public partial record CardTransactionExpireDetailListModel : BasePagedListModel<CardTransactionExpireDetailModel>
    {
    }

    /// <summary>
    /// Represents card transaction expire detail search model
    /// </summary>
    public partial record CardTransactionExpireDetailSearchModel : BaseSearchModel
    {

        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.CardTransactionExpireDetail.Fields.CardName")]
        public string CardName { get; set; }

        [NopResourceDisplayName("Payment.SequenceNumber")]
        public string NumberSequence { get; set; }
    }
}