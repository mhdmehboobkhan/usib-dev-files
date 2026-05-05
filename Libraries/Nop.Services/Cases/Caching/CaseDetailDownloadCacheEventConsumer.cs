using Nop.Core.Domain.Cases;
using Nop.Services.Caching;

namespace Nop.Services.Cases.Caching;

/// <summary>
/// Represents a case detail download cache event consumer
/// </summary>
public partial class CaseDetailDownloadCacheEventConsumer : CacheEventConsumer<CaseDetailDownload>
{
    /// <summary>
    /// Clear cache data
    /// </summary>
    /// <param name="entity">Entity</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    protected override async Task ClearCacheAsync(CaseDetailDownload entity)
    {
    }
}