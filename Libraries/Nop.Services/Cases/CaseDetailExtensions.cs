using Nop.Core.Domain.Cases;
using Nop.Core.Infrastructure;
using Nop.Services.Localization;

namespace Nop.Services.Cases;

/// <summary>
/// Case detail extensions
/// </summary>
public static class CaseDetailExtensions
{
    /// <summary>
    /// Is case holds credit card collateral type
    /// </summary>
    /// <param name="caseDetail">Case detail</param>
    /// <param name="caseDetailCollateralTypes">Case collateral types</param>
    public static bool IsCreditCardCollateralType(this CaseDetail caseDetail, IList<CaseDetailCollateralType> caseDetailCollateralTypes)
    {
        if (caseDetailCollateralTypes == null || !caseDetailCollateralTypes.Any())
            return false;

        return caseDetailCollateralTypes.Any(ct => ct.CollateralType == CollateralType.CreditCard);
    }

    /// <summary>
    /// Is case holds mortgage collateral type
    /// </summary>
    /// <param name="caseDetail">Case detail</param>
    /// <param name="caseDetailCollateralTypes">Case collateral types</param>
    public static bool IsMortgageCollateralType(this CaseDetail caseDetail, IList<CaseDetailCollateralType> caseDetailCollateralTypes)
    {
        if (caseDetailCollateralTypes == null || !caseDetailCollateralTypes.Any())
            return false;

        return caseDetailCollateralTypes.Any(ct => ct.CollateralType == CollateralType.Mortgage);
    }
    
    /// <summary>
    /// Is case holds only cash bond or payment plan collateral types (no credit card or mortgage)
    /// </summary>
    /// <param name="caseDetail">Case detail</param>
    /// <param name="caseDetailCollateralTypes">Case collateral types</param>
    public static bool IsCashBondOrPaymentPlanOnly(this CaseDetail caseDetail, IList<CaseDetailCollateralType> caseDetailCollateralTypes)
    {
        if (caseDetailCollateralTypes == null || !caseDetailCollateralTypes.Any())
            return false;

        return caseDetailCollateralTypes.All(ct =>
            ct.CollateralType == CollateralType.CashBond ||
            ct.CollateralType == CollateralType.PaymentPlan);
    }

    /// <summary>
    /// Allowed case payment proof types based on the case collateral types
    /// </summary>
    /// <param name="caseDetail">Case detail</param>
    /// <param name="caseDetailCollateralTypes">Case collateral types</param>
    public static List<CasePaymentProofType> AllowedCasePaymentProofTypes(this CaseDetail caseDetail, IList<CaseDetailCollateralType> caseDetailCollateralTypes)
    {
        if (caseDetailCollateralTypes == null || !caseDetailCollateralTypes.Any())
            return new List<CasePaymentProofType>();

        var allowedTypes = new HashSet<CasePaymentProofType>();
        foreach (var collateralType in caseDetailCollateralTypes.Select(ct => ct.CollateralType))
        {
            switch (collateralType)
            {
                case CollateralType.CashBond:
                    allowedTypes.Add(CasePaymentProofType.CashBond);
                    break;

                case CollateralType.PaymentPlan:
                    allowedTypes.Add(CasePaymentProofType.PaymentPlan);
                    break;

                case CollateralType.Mortgage:
                    allowedTypes.Add(CasePaymentProofType.RealEstate);
                    break;
            }
        }

        return allowedTypes.ToList();
    }

    /// <summary>
    /// Not-allowed case payment proof type ids based on the case collateral types
    /// </summary>
    /// <param name="caseDetail">Case detail</param>
    /// <param name="caseDetailCollateralTypes">Case collateral types</param>
    public static int[] NotAllowedCasePaymentProofTypes(this CaseDetail caseDetail, IList<CaseDetailCollateralType> caseDetailCollateralTypes)
    {
        var allowedTypes = caseDetail.AllowedCasePaymentProofTypes(caseDetailCollateralTypes)
            .Select(x => (int)x);

        var allValues = Enum.GetValues(typeof(CasePaymentProofType))
                            .Cast<CasePaymentProofType>()
                            .Select(x => (int)x);

        return allValues.Except(allowedTypes).ToArray();
    }

    /// <summary>
    /// Case document types based on the case collateral types
    /// </summary>
    /// <param name="caseDetail">Case detail</param>
    /// <param name="caseDetailCollateralTypes">Case collateral types</param>
    public static List<int> GetDocumentTypesByCaseCollateralTypes(this CaseDetail caseDetail, IList<CaseDetailCollateralType> caseDetailCollateralTypes)
    {
        if (caseDetailCollateralTypes == null || !caseDetailCollateralTypes.Any())
            return new List<int>();

        var allowedTypes = new HashSet<int>();
        foreach (var collateralType in caseDetailCollateralTypes.Select(ct => ct.CollateralType))
        {
            switch (collateralType)
            {
                case CollateralType.CreditCard:
                    allowedTypes.Add((int)DocumentType.CreditCard);
                    break;

                case CollateralType.Mortgage:
                    allowedTypes.Add((int)DocumentType.Mortgage);
                    break;
            }
        }

        // If no specific document types are allowed based on collateral, then simply add 0 
        if (!allowedTypes.Any())
        {
            allowedTypes.Add(0);
        }

        return allowedTypes.ToList();
    }

    /// <summary>
    /// Preloads all localized names for CollateralType enum
    /// </summary>
    /// <param name="caseDetail">Case detail</param>
    /// <param name="localizationService">ILocalizationService instance</param>
    /// <returns>Dictionary mapping CollateralType -> localized string</returns>
    public static async Task<IDictionary<CollateralType, string>> GetAllLocalizedCollateralTypesAsync(ILocalizationService localizationService)
    {
        if (localizationService == null)
            localizationService = EngineContext.Current.Resolve<ILocalizationService>();

        // Use async LINQ to build list of { enum, localized name }
        var values = await Enum.GetValues(typeof(CollateralType))
            .OfType<CollateralType>()
            .SelectAwait(async enumValue => new
            {
                Key = enumValue,
                Value = await localizationService.GetLocalizedEnumAsync(enumValue)
            })
            .ToListAsync();

        // Convert to dictionary
        return values.ToDictionary(x => x.Key, x => x.Value);
    }

    /// <summary>
    /// Get case collateral types text
    /// </summary>
    /// <param name="caseDetail">Case detail</param>
    /// <param name="caseDetailCollateralTypes">Case collateral types</param>
    /// <param name="allLocalized">Pre-loaded localized values</param>
    /// <returns></returns>
    public static string GetCollateralTypesText(this CaseDetail caseDetail, IList<CaseDetailCollateralType> caseDetailCollateralTypes,
        IDictionary<CollateralType, string> allLocalized)
    {
        if (caseDetailCollateralTypes == null || !caseDetailCollateralTypes.Any())
            return string.Empty;

        return string.Join(", ",
            caseDetailCollateralTypes
                .Select(ct => ct.CollateralType)
                .Distinct()
                .Where(type => allLocalized.ContainsKey(type))
                .Select(type => allLocalized[type]));
    }
}