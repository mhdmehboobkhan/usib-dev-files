using Nop.Plugin.Payments.AuthorizeNet.Domain;
using Nop.Services.Caching;

namespace Nop.Plugin.Payments.AuthorizeNet.Services.Caching;

/// <summary>
/// Represents a card transaction expire detail cache event consumer
/// </summary>
public partial class CardTransactionExpireDetailCacheEventConsumer : CacheEventConsumer<CardTransactionExpireDetail>
{
    /// <summary>
    /// Clear cache data
    /// </summary>
    /// <param name="entity">Entity</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    protected override async Task ClearCacheAsync(CardTransactionExpireDetail entity)
    {
        await RemoveByPrefixAsync(AuthorizeNetConstants.CardTransactionExpireDetailPatternKey);
    }
}