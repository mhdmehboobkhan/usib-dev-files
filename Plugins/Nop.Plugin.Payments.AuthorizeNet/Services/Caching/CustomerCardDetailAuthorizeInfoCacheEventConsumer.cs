using Nop.Plugin.Payments.AuthorizeNet.Domain;
using Nop.Services.Caching;

namespace Nop.Plugin.Payments.AuthorizeNet.Services.Caching;

/// <summary>
/// Represents a customer card detail authorize info cache event consumer
/// </summary>
public partial class CustomerCardDetailAuthorizeInfoCacheEventConsumer : CacheEventConsumer<CustomerCardDetailAuthorizeInfo>
{
    /// <summary>
    /// Clear cache data
    /// </summary>
    /// <param name="entity">Entity</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    protected override async Task ClearCacheAsync(CustomerCardDetailAuthorizeInfo entity)
    {
        await RemoveByPrefixAsync(AuthorizeNetConstants.CustomerCardDetailAuthorizeInfoPatternKey);
    }
}