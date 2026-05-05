using Nop.Plugin.Payments.AuthorizeNet.Domain;
using Nop.Services.Blogs;
using Nop.Services.Caching;

namespace Nop.Plugin.Payments.AuthorizeNet.Services.Caching;

/// <summary>
/// Represents a authorize net merchant account cache event consumer
/// </summary>
public partial class AuthorizeNetMerchantAccountCacheEventConsumer : CacheEventConsumer<AuthorizeNetMerchantAccount>
{
    /// <summary>
    /// Clear cache data
    /// </summary>
    /// <param name="entity">Entity</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    protected override async Task ClearCacheAsync(AuthorizeNetMerchantAccount entity)
    {
        await RemoveByPrefixAsync(AuthorizeNetConstants.AuthorizeNetMerchantAccountPatternKey);
    }
}