using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;
using System;
using System.Collections.Generic;

namespace Nop.Plugin.Payments.AuthorizeNet.Models
{
    public partial record AuthorizeNetMerchantAccountModel : BaseNopEntityModel
    {
        public AuthorizeNetMerchantAccountModel()
        {
            AvailableStores = new List<SelectListItem>();
        }

        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.Fields.Store")]
        public int StoreId { get; set; }

        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.Fields.UseSandbox")]
        public bool UseSandbox { get; set; }

        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.Fields.TransactModeValues")]
        public int TransactModeId { get; set; }

        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.Fields.TransactModeValues")]
        public string TransactMode { get; set; }

        public SelectList TransactModeValues { get; set; }

        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.Fields.TransactionKey")]
        public string TransactionKey { get; set; }
        
        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.Fields.LoginId")]
        public string LoginId { get; set; }

        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.Fields.FriendlyName")]
        public string FriendlyName { get; set; }

        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.Fields.AdditionalFee")]
        public decimal AdditionalFee { get; set; }

        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.Fields.AdditionalFeePercentage")]
        public bool AdditionalFeePercentage { get; set; }

        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.Fields.UseShippingAddressAsBilling")]
        public bool UseShippingAddressAsBilling { get; set; }

        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.Fields.DisplayOrder")]
        public int DisplayOrder { get; set; }

        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.Fields.Active")]
        public bool Active { get; set; }

        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.Fields.CreatedOnUtc")]
        public DateTime CreatedOnUtc { get; set; }

        public IList<SelectListItem> AvailableStores { get; set; }
    }

    /// <summary>
    /// Represents configuration search model
    /// </summary>
    public partial record AuthorizeNetMerchantAccountListModel : BasePagedListModel<AuthorizeNetMerchantAccountModel>
    {
    }

    /// <summary>
    /// Represents configuration search model
    /// </summary>
    public partial record AuthorizeNetMerchantAccountSearchModel : BaseSearchModel
    {
    }
}