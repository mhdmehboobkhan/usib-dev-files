using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Plugin.Payments.AuthorizeNet.Domain;
using Nop.Plugin.Payments.AuthorizeNet.Models;
using Nop.Web.Framework.Kendoui;

namespace Nop.Plugin.Payments.AuthorizeNet.Factories
{
    /// <summary>
    /// Represents the Payment Authorize Net model factory
    /// </summary>
    public partial interface IPaymentAuthorizeNetModelFactory
    {
        /// <summary>
        /// Expire years list
        /// </summary>
        /// <returns></returns>
        List<SelectListItem> ExpireYears();

        /// <summary>
        /// Expire month list
        /// </summary>
        /// <returns></returns>
        List<SelectListItem> ExpireMonths();

        /// <summary>
        /// Existing Addresses list
        /// </summary>
        /// <param name="customerId">Customer instance</param>
        /// <returns></returns>
        Task<List<SelectListItem>> ExistingAddresses(int customerId);

        /// <summary>
        /// prepare available Card Detail Statuses
        /// </summary>
        /// <returns></returns>
        Task<List<SelectListItem>> PrepareCardDetailStatus();

        /// <summary>
        /// Prepare address model
        /// </summary>
        /// <param name="model">Address model</param>
        Task PrepareAddressModel(AddressModel model);

        Task PrepairCustomerCardDetailModel(CustomerCardDetailModel model, CustomerCardDetail customerCardDetail = null);
        
        Task PrepairCustomerCardDetailSearchModel(CustomerCardDetailSearchModel searchModel);
        
        Task<DataSourceResult> CreditCardDetailSearchList(CustomerCardDetailSearchModel searchModel);
    }
}