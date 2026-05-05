using Nop.Core.Domain.Cases;
using Nop.Services.Caching;

namespace Nop.Services.Cases.Caching;

/// <summary>
/// Represents a case detail cache event consumer
/// </summary>
public partial class CaseDetailCacheEventConsumer : CacheEventConsumer<CaseDetail>
{
    /// <summary>
    /// Clear cache data
    /// </summary>
    /// <param name="entity">Entity</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    protected override async Task ClearCacheAsync(CaseDetail entity)
    {
        await RemoveAsync(NopCasesDefaults.CaseDetailCollateralTypesAllByCaseDetailIdCacheKey, entity);
    }
}