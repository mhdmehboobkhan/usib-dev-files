using Nop.Core.Domain.Cases;
using Nop.Services.Caching;

namespace Nop.Services.Cases.Caching;

/// <summary>
/// Represents a case detail collateral types cache event consumer
/// </summary>
public partial class CaseDetailCollateralTypeCacheEventConsumer : CacheEventConsumer<CaseDetailCollateralType>
{
    /// <summary>
    /// Clear cache data
    /// </summary>
    /// <param name="entity">Entity</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    protected override async Task ClearCacheAsync(CaseDetailCollateralType entity)
    {
        await RemoveAsync(NopCasesDefaults.CaseDetailCollateralTypesAllByCaseDetailIdCacheKey, entity.CaseDetailId);
    }
}