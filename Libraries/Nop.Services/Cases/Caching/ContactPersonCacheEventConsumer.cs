using Nop.Core.Domain.Cases;
using Nop.Services.Caching;

namespace Nop.Services.Cases.Caching;

/// <summary>
/// Represents a contact person cache event consumer
/// </summary>
public partial class ContactPersonCacheEventConsumer : CacheEventConsumer<ContactPerson>
{
    /// <summary>
    /// Clear cache data
    /// </summary>
    /// <param name="entity">Entity</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    protected override async Task ClearCacheAsync(ContactPerson entity)
    {
        await RemoveByPrefixAsync(NopCasesDefaults.ContactPersons_Pattern_Key);
    }
}