
using Nop.Core.Caching;

namespace Nop.Services.Cases;

/// <summary>
/// Represents default values related to case services
/// </summary>
public static partial class NopCasesDefaults
{
    #region Common

    /// <summary>
    /// Gets a default path to the case document files
    /// </summary>
    public static string DefaultDocumentFilesPath => "~/wwwroot/files/customerdocuments/{0}/";

    #endregion

    #region Case template document types

    /// <summary>
    /// Gets a key for caching
    /// </summary>
    /// <remarks>
    /// {0} : Case template identifier
    /// </remarks>
    public static CacheKey CaseTemplateDocumentTypesAllByCaseTemplateIdCacheKey => new("Nop.casetemplatedocumenttype.allbycasetemplateid-{0}");

    /// <summary>
    /// Gets a key pattern to clear cache
    /// </summary>
    public static string CaseTemplateDocumentTypesPatternCacheKey => "Nop.casetemplatedocumenttype.";

    #endregion

    #region Case detail collateral types

    /// <summary>
    /// Gets a key for caching
    /// </summary>
    /// <remarks>
    /// {0} : Case detail identifier
    /// </remarks>
    public static CacheKey CaseDetailCollateralTypesAllByCaseDetailIdCacheKey => new("Nop.casedetailcollateraltype.allbycasedetailid-{0}");

    /// <summary>
    /// Gets a key pattern to clear cache
    /// </summary>
    public static string CaseDetailCollateralTypesPatternCacheKey => "Nop.casedetailcollateraltype.";

    #endregion

    #region Contact persons

    /// <summary>
    /// Cache key for contact persons
    /// </summary>
    /// <remarks>
    /// {0} : page index
    /// {1} : page size
    /// {2} : current store ID
    /// </remarks>
    public static CacheKey ContactPersons_All_Key => new("Nop.contactpersons.all-{0}-{1}-{2}-{3}-{4}-{5}");
    public static string ContactPersons_Pattern_Key = "Nop.contactpersons.";

    #endregion
}