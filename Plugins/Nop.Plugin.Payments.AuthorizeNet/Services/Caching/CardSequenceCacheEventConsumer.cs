using Nop.Plugin.Payments.AuthorizeNet.Domain;
using Nop.Services.Caching;

namespace Nop.Plugin.Payments.AuthorizeNet.Services.Caching;

/// <summary>
/// Represents a card sequence cache event consumer
/// </summary>
public partial class CardSequenceCacheEventConsumer : CacheEventConsumer<CardSequence>
{
    /// <summary>
    /// Clear cache data
    /// </summary>
    /// <param name="entity">Entity</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    protected override async Task ClearCacheAsync(CardSequence entity)
    {
        await RemoveByPrefixAsync(AuthorizeNetConstants.CardSequencePatternKey);
    }
}