using Nop.Plugin.Payments.AuthorizeNet.Domain;
using Nop.Services.Caching;

namespace Nop.Plugin.Payments.AuthorizeNet.Services.Caching;

/// <summary>
/// Represents a customer card detail cache event consumer
/// </summary>
public partial class CustomerCardDetailCacheEventConsumer : CacheEventConsumer<CustomerCardDetail>
{
    /// <summary>
    /// Clear cache data
    /// </summary>
    /// <param name="entity">Entity</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    protected override async Task ClearCacheAsync(CustomerCardDetail entity)
    {
        await RemoveByPrefixAsync(AuthorizeNetConstants.CustomerCardDetailPatternKey);
    }
}