using Nop.Core.Domain.Cases;
using Nop.Services.Caching;

namespace Nop.Services.Cases.Caching;

/// <summary>
/// Represents a case template cache event consumer
/// </summary>
public partial class CaseTemplateCacheEventConsumer : CacheEventConsumer<CaseTemplate>
{
    /// <summary>
    /// Clear cache data
    /// </summary>
    /// <param name="entity">Entity</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    protected override async Task ClearCacheAsync(CaseTemplate entity)
    {
        await RemoveAsync(NopCasesDefaults.CaseTemplateDocumentTypesAllByCaseTemplateIdCacheKey, entity);
    }
}