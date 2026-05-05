using Nop.Core;
using Nop.Core.Caching;
using Nop.Core.Domain.Blogs;
using Nop.Core.Domain.Cases;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Stores;
using Nop.Data;
using Nop.Services.Catalog;
using Nop.Services.Customers;
using Nop.Services.Directory;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Stores;

namespace Nop.Services.Cases;

/// <summary>
/// Case template service
/// </summary>
public partial class CaseTemplateService : ICaseTemplateService
{
    #region Fields

    private readonly string _caseTemplateEntityName;

    protected readonly IStaticCacheManager _staticCacheManager;
    protected readonly IStoreMappingService _storeMappingService;
    protected readonly IRepository<StoreMapping> _storeMappingRepository;
    protected readonly IRepository<CaseTemplate> _caseTemplateRepository;
    protected readonly IRepository<CaseTemplateDocumentType> _caseTemplateDocumentTypeRepository;
    protected readonly ICaseService _caseService;
    protected readonly IWorkContext _workContext;
    protected readonly ICustomerService _customerService;
    protected readonly IMessageTokenProvider _messageTokenProvider;
    protected readonly IPriceFormatter _priceFormatter;
    protected readonly ILocalizationService _localizationService;
    protected readonly ICountryService _countryService;
    protected readonly IStateProvinceService _stateProvinceService;
    protected readonly CaseSettings _caseSettings;

    #endregion

    #region Ctor

    public CaseTemplateService(IStaticCacheManager staticCacheManager,
        IStoreMappingService storeMappingService,
        IRepository<StoreMapping> storeMappingRepository,
        IRepository<CaseTemplate> caseTemplateRepository,
        IRepository<CaseTemplateDocumentType> caseTemplateDocumentTypeRepository,
        ICaseService caseService,
        IWorkContext workContext,
        ICustomerService customerService,
        IMessageTokenProvider messageTokenProvider,
        IPriceFormatter priceFormatter,
        ILocalizationService localizationService,
        ICountryService countryService,
        IStateProvinceService stateProvinceService,
        CaseSettings caseSettings)
    {
        _caseTemplateEntityName = typeof(CaseTemplate).Name;

        _staticCacheManager = staticCacheManager;
        _storeMappingService = storeMappingService;
        _storeMappingRepository = storeMappingRepository;
        _caseTemplateRepository = caseTemplateRepository;
        _caseTemplateDocumentTypeRepository = caseTemplateDocumentTypeRepository;
        _workContext = workContext;
        _customerService = customerService;
        _caseService = caseService;
        _messageTokenProvider = messageTokenProvider;
        _priceFormatter = priceFormatter;
        _localizationService = localizationService;
        _countryService = countryService;
        _stateProvinceService = stateProvinceService;
        _caseSettings = caseSettings;
    }

    #endregion

    #region Methods

    #region Case template

    /// <summary>
    /// Delete a case template
    /// </summary>
    /// <param name="caseTemplate">Case template</param>
    public virtual async Task DeleteCaseTemplate(CaseTemplate caseTemplate)
    {
        if (caseTemplate == null)
            throw new ArgumentNullException(nameof(caseTemplate));

        await _caseTemplateRepository.DeleteAsync(caseTemplate);
    }

    /// <summary>
    /// Gets a case template
    /// </summary>
    /// <param name="caseTemplateId">Case template identifier</param>
    /// <returns>Case template</returns>
    public virtual async Task<CaseTemplate> GetCaseTemplateById(int caseTemplateId)
    {
        if (caseTemplateId == 0)
            return null;

        return await _caseTemplateRepository.GetByIdAsync(caseTemplateId, cache => default);
    }

    /// <summary>
    /// Gets a case template
    /// </summary>
    /// <param name="name">Name</param>
    /// <returns>Case template</returns>
    public virtual async Task<CaseTemplate> GetCaseTemplateByNoteName(string name)
    {
        var query = from no in _caseTemplateRepository.Table
                    where no.Name == name
                    select no;
        return await query.FirstOrDefaultAsync();
    }

    /// <summary>
    /// Gets all case template 
    /// </summary>
    /// <param name="note">Note name if not have value load all</param>
    /// <param name="storeId">Store identifier; pass 0 to load all records</param>
    /// <param name="documentTypeId">Document type identifier; pass 0 to load all records</param>
    /// <param name="isActive">A value indicating whether to show hidden records; pass null to load all records</param>
    /// <param name="countryId">Country identifier; pass 0 to load all records</param>
    /// <param name="stateId">State province identifier; pass 0 to load all records</param>
    /// <param name="pageIndex">Page index</param>
    /// <param name="pageSize">Page size</param>
    /// <param name="loadZeroState">Load zero state template as it's for all states 'normaly not needed at admin side'</param>
    /// <param name="adminRequest">check admin request from admin portal</param>
    /// <returns>CaseTemplate</returns>
    public virtual async Task<IPagedList<CaseTemplate>> GetAllCaseTemplates(string name = null, int storeId = 0,
        int documentTypeId = 0, bool? isActive = null, int countryId = 0, int stateId = 0,
        int pageIndex = 0, int pageSize = int.MaxValue)
    {
        var query = _caseTemplateRepository.Table;
        query = query.Where(x => !x.Deleted);

        if (!string.IsNullOrEmpty(name))
            query = query.Where(x => x.Name.Contains(name));

        if (storeId > 0)
        {
            //store mapping
            query = from t in query
                    join sm in _storeMappingRepository.Table
                        on new { c1 = t.Id, c2 = _caseTemplateEntityName } equals new { c1 = sm.EntityId, c2 = sm.EntityName } into tSm
                    from sm in tSm.DefaultIfEmpty()
                    where !t.LimitedToStores || storeId == sm.StoreId
                    select t;
            query = query.Distinct();
        }

        if (documentTypeId > 0)
        {
            query = from q in query
                    join ctdt in _caseTemplateDocumentTypeRepository.Table on q.Id equals ctdt.CaseTemplateId
                    where ctdt.DocumentTypeId == documentTypeId
                    select q;
            query = query.Distinct();
        }

        if (countryId > 0)
            query = query.Where(x => x.CountryId == countryId);

        if (stateId > 0)
            query = query.Where(x => x.StateId == stateId);

        if (isActive.HasValue)
            query = query.Where(x => x.IsActive == isActive.Value);

        query = query.OrderByDescending(con => con.CreatedOnUtc);
        var players = await query.ToPagedListAsync(pageIndex, pageSize);
        return players;
    }

    /// <summary>
    /// Gets all case template need to generate
    /// </summary>
    /// <param name="note">Note name if not have value load all</param>
    /// <param name="storeId">Store identifier; pass 0 to load all records</param>
    /// <param name="documentTypeIds">Document types; pass null to load all records</param>
    /// <param name="isActive">A value indicating whether to show hidden records; pass null to load all records</param>
    /// <param name="countryId">Country identifier; pass 0 to load all records</param>
    /// <param name="stateId">State province identifier; pass 0 to load all records</param>
    /// <returns>CaseTemplate</returns>
    public virtual async Task<IList<CaseTemplate>> GetAllCaseTemplatesForGenerate(string name = null, int storeId = 0,
        List<int> documentTypeIds = null, bool? isActive = null, int countryId = 0, int stateId = 0)
    {
        var query = _caseTemplateRepository.Table;
        query = query.Where(x => !x.Deleted);

        if (!string.IsNullOrEmpty(name))
            query = query.Where(x => x.Name.Contains(name));

        if (storeId > 0)
        {
            //store mapping
            query = from t in query
                    join sm in _storeMappingRepository.Table
                        on new { c1 = t.Id, c2 = _caseTemplateEntityName } equals new { c1 = sm.EntityId, c2 = sm.EntityName } into tSm
                    from sm in tSm.DefaultIfEmpty()
                    where !t.LimitedToStores || storeId == sm.StoreId
                    select t;
            query = query.Distinct();
        }

        if (documentTypeIds.Any())
        {
            query = from q in query
                    join ctdt in _caseTemplateDocumentTypeRepository.Table on q.Id equals ctdt.CaseTemplateId
                    where documentTypeIds.Contains(ctdt.DocumentTypeId)
                    select q;
            query = query.Distinct();
        }

        if (countryId > 0)
            query = query.Where(x => x.CountryId == countryId);

        if (stateId > 0)
        {
            query = query.Where(x => x.StateId == stateId || x.StateId == 0);
        }
        else
        {
            query = query.Where(x => x.StateId == 0);
        }

        if (isActive.HasValue)
            query = query.Where(x => x.IsActive == isActive.Value);

        query = query.OrderByDescending(con => con.CreatedOnUtc);
        return await query.ToListAsync();
    }

    /// <summary>
    /// Inserts a case template
    /// </summary>
    /// <param name="caseTemplate">Case template</param>
    public virtual async Task InsertCaseTemplate(CaseTemplate caseTemplate)
    {
        if (caseTemplate == null)
            throw new ArgumentNullException(nameof(caseTemplate));

        var customer = await _workContext.GetCurrentCustomerAsync();

        caseTemplate.CreatedOnUtc = DateTime.UtcNow;
        caseTemplate.UpdatedOnUtc = DateTime.UtcNow;
        caseTemplate.CreatedBy = customer.Id;
        caseTemplate.UpdatedBy = customer.Id;
        await _caseTemplateRepository.InsertAsync(caseTemplate);
    }

    /// <summary>
    /// Updates the case template
    /// </summary>
    /// <param name="caseTemplate">Case template</param>
    public virtual async Task UpdateCaseTemplate(CaseTemplate caseTemplate)
    {
        if (caseTemplate == null)
            throw new ArgumentNullException(nameof(caseTemplate));

        var customer = await _workContext.GetCurrentCustomerAsync();

        caseTemplate.UpdatedOnUtc = DateTime.UtcNow;
        caseTemplate.UpdatedBy = customer.Id;
        await _caseTemplateRepository.UpdateAsync(caseTemplate);
    }

    /// <summary>
    /// Return case template detail with mapped data
    /// </summary>
    /// <param name="caseTemplate">Case template</param>
    public virtual async Task<string> MapDataWithVariablesOfCaseTemplate(CaseTemplate caseTemplate, CaseDetail caseDetail)
    {
        if (caseTemplate == null)
            throw new ArgumentNullException(nameof(caseTemplate));

        var templateDetail = caseTemplate.Body;

        //case template tokens
        var allowedTokens = await _messageTokenProvider.GetListOfAllowedTokensAsync(new[] {
                TokenGroupNames.CaseTemplateTokens,
                TokenGroupNames.ApplicantTokens,
                TokenGroupNames.DefendantTokens,
                TokenGroupNames.CaseFeeTokens,
                TokenGroupNames.CaseMortgageTokens,
            });

        templateDetail = templateDetail.Replace($@"%Case.ANumber%", caseDetail.CaseNumber);
        templateDetail = templateDetail.Replace($@"%Case.ANumberDetail%", caseDetail.CaseNumberDetail);
        //templateDetail = templateDetail.Replace($@"%Case.BondType%", await _localizationService.GetLocalizedEnumAsync(((CollateralType)caseDetail.CollateralTypeId)));
        templateDetail = templateDetail.Replace($@"%Case.Date%", caseDetail.CreatedOnUtc.ToString());
        templateDetail = templateDetail.Replace($@"%Case.UpdatedDate%", caseDetail.UpdatedOnUtc.ToString());
        templateDetail = templateDetail.Replace($@"%Case.CaseStatus%", await _localizationService.GetLocalizedEnumAsync(caseDetail.CaseStatus));

        var bailAmountTotal = await _priceFormatter.FormatPriceAsync(caseDetail.BailAmount);
        templateDetail = templateDetail.Replace($@"%Case.BailAmount%", bailAmountTotal);

        var caseDetailPaymentOverview = await _caseService.GetCaseDetailPaymentOverview(caseDetail.Id);
        templateDetail = templateDetail.Replace($@"%Case.TotalPaidAmount%", await _priceFormatter.FormatPriceAsync(caseDetailPaymentOverview.TotalPaidAmount));
        templateDetail = templateDetail.Replace($@"%Case.AuthorizedAmount%", await _priceFormatter.FormatPriceAsync(caseDetailPaymentOverview.TotalAuthorizedAmount));
        templateDetail = templateDetail.Replace($@"%Case.TotalProofAmount%", await _priceFormatter.FormatPriceAsync(caseDetailPaymentOverview.TotalProofAmount));

        var applicant = await _customerService.GetCustomerByIdAsync(caseDetail.CustomerId);
        var fullName = await _customerService.GetCustomerFullNameAsync(applicant);

        var country = await _countryService.GetCountryByIdAsync(applicant.CountryId);
        var countryName = "";
        if (country != null)
            countryName = await _localizationService.GetLocalizedAsync(country, c => c.Name);

        var stateProvince = await _stateProvinceService.GetStateProvinceByIdAsync(applicant.StateProvinceId);
        var stateProvinceName = "";
        if (stateProvince != null)
            stateProvinceName = await _localizationService.GetLocalizedAsync(stateProvince, c => c.Name);

        //applicant tokens
        templateDetail = templateDetail.Replace($@"%Case.Indem%", fullName ?? "");
        templateDetail = templateDetail.Replace($@"%Applicant.FullName%", fullName ?? "");
        templateDetail = templateDetail.Replace($@"%Applicant.Email%", applicant.Email);
        templateDetail = templateDetail.Replace($@"%Applicant.FirstName%", applicant.FirstName ?? "");
        templateDetail = templateDetail.Replace($@"%Applicant.LastName%", applicant.LastName ?? "");
        templateDetail = templateDetail.Replace($@"%Applicant.PhoneNumber%", applicant.Phone ?? "");
        templateDetail = templateDetail.Replace($@"%Applicant.Address%", applicant.StreetAddress ?? "");
        templateDetail = templateDetail.Replace($@"%Applicant.Country%", countryName ?? "");
        templateDetail = templateDetail.Replace($@"%Applicant.DateOfBirth%", applicant.DateOfBirth.HasValue ? applicant.DateOfBirth.Value.ToString("D") : "");
        templateDetail = templateDetail.Replace($@"%Applicant.ZipCode%", applicant.ZipPostalCode ?? "");
        templateDetail = templateDetail.Replace($@"%Applicant.City%", applicant.City ?? "");
        templateDetail = templateDetail.Replace($@"%Applicant.StateProvince%", stateProvinceName ?? "");

        //defendant information
        var birthCountryName = "";
        stateProvinceName = "";
        countryName = "";

        Customer defendantCustomer = null;
        var defendantInfo = await _caseService.GetDefendantInformationByCaseDetailId(caseDetail.Id);
        if (defendantInfo != null)
        {
            defendantCustomer = await _customerService.GetCustomerByIdAsync(defendantInfo.CustomerId);
            if (defendantCustomer != null)
            {
                fullName = await _customerService.GetCustomerFullNameAsync(defendantCustomer);

                var defendantCountry = await _countryService.GetCountryByIdAsync(defendantCustomer.CountryId);
                if (defendantCountry != null)
                    countryName = await _localizationService.GetLocalizedAsync(defendantCountry, c => c.Name);

                defendantCountry = await _countryService.GetCountryByIdAsync(defendantInfo.BirthCountryId);
                if (defendantCountry != null)
                    birthCountryName = await _localizationService.GetLocalizedAsync(defendantCountry, c => c.Name);

                stateProvince = await _stateProvinceService.GetStateProvinceByIdAsync(defendantCustomer.StateProvinceId);
                if (stateProvince != null)
                    stateProvinceName = await _localizationService.GetLocalizedAsync(stateProvince, c => c.Name);
            }
        }

        //defendant tokens
        templateDetail = templateDetail.Replace($@"%Case.Alien%", fullName ?? "");
        templateDetail = templateDetail.Replace($@"%Defendant.Email%", defendantCustomer?.Email ?? "");
        templateDetail = templateDetail.Replace($@"%Defendant.FullName%", fullName ?? "");
        templateDetail = templateDetail.Replace($@"%Defendant.FirstName%", defendantCustomer?.FirstName ?? "");
        templateDetail = templateDetail.Replace($@"%Defendant.LastName%", defendantCustomer?.LastName ?? "");
        templateDetail = templateDetail.Replace($@"%Defendant.PhoneNumber%", defendantCustomer?.Phone ?? "");
        templateDetail = templateDetail.Replace($@"%Defendant.Address%", defendantCustomer?.StreetAddress ?? "");
        templateDetail = templateDetail.Replace($@"%Defendant.Country%", countryName ?? "");
        templateDetail = templateDetail.Replace($@"%Defendant.State%", stateProvinceName ?? "");
        templateDetail = templateDetail.Replace($@"%Defendant.DateOfBirth%", defendantCustomer?.DateOfBirth?.ToString("MM/dd/yyyy") ?? "");
        templateDetail = templateDetail.Replace($@"%Defendant.BirthCountry%", birthCountryName ?? "");
        templateDetail = templateDetail.Replace($@"%Defendant.DetnetionCenter%", defendantInfo?.DetnetionCenter ?? "");
        templateDetail = templateDetail.Replace($@"%Defendant.ZipCode%", defendantCustomer?.ZipPostalCode ?? "");
        templateDetail = templateDetail.Replace($@"%Defendant.City%", defendantCustomer?.City ?? "");

        var allFees = await _caseService.GetAllCaseDetailFees(caseDetailId: caseDetail.Id);
        var caseFillingFee = allFees.HasActiveFilingFee() ? allFees.GetPaidCaseFilingFee() : _caseSettings.CaseFillingFee;

        templateDetail = templateDetail.Replace($@"%CaseFee.ServiceFee%", await _priceFormatter.FormatPriceAsync(await _caseService.CalculateCaseServiceFee(caseDetail)));
        templateDetail = templateDetail.Replace($@"%CaseFee.FillingFee%", await _priceFormatter.FormatPriceAsync(caseFillingFee));

        var requiredPercentage = await _caseService.CaseServiceFeePercentage(caseDetail);
        var totalRequiredServiceFee = CommonHelper.CalculateByPercentage(caseDetail.BailAmount, requiredPercentage);
        var totalPaidServiceFee = allFees.GetPaidServiceFeeAmount();
        var remainingServiceFee = Math.Max(0, totalRequiredServiceFee - totalPaidServiceFee);
        var overallStatus = allFees.GetOverallFeeStatus(remainingServiceFee);
        templateDetail = templateDetail.Replace($@"%CaseFee.FeeStatus%", await _localizationService.GetLocalizedEnumAsync(overallStatus));

        var mortgageDetail = await _caseService.GetMortgageDetailByCaseDetailId(caseDetail.Id);
        templateDetail = templateDetail.Replace($@"%Mortgage.Address%", mortgageDetail?.StreetAddress ?? "");
        templateDetail = templateDetail.Replace($@"%Mortgage.City%", mortgageDetail?.City ?? "");
        templateDetail = templateDetail.Replace($@"%Mortgage.County%", mortgageDetail?.County ?? "");
        templateDetail = templateDetail.Replace($@"%Mortgage.ZipCode%", mortgageDetail?.ZipPostalCode ?? "");

        stateProvince = await _stateProvinceService.GetStateProvinceByIdAsync(mortgageDetail?.StateId ?? 0);
        if (stateProvince != null)
            stateProvinceName = await _localizationService.GetLocalizedAsync(stateProvince, c => c.Name);
        templateDetail = templateDetail.Replace($@"%Mortgage.State%", stateProvinceName ?? "");
        templateDetail = templateDetail.Replace($@"%Mortgage.NameOnMortgage%", mortgageDetail?.NameOnMortgage ?? "");
        templateDetail = templateDetail.Replace($@"%Mortgage.IndemnitorOne%", mortgageDetail?.IndemnitorOne ?? "");
        templateDetail = templateDetail.Replace($@"%Mortgage.IndemnitorTwo%", mortgageDetail?.IndemnitorTwo ?? "");

        if (mortgageDetail != null)
            templateDetail = templateDetail.Replace($@"%Mortgage.CurrentBalance%", await _priceFormatter.FormatPriceAsync(mortgageDetail.CurrentBalance) ?? "");

        return templateDetail;
    }

    #endregion

    #region Case template document types

    /// <summary>
    /// Deletes a case template document type mapping
    /// </summary>
    /// <param name="caseTemplateDocumentType">Case template document type</param>
    public virtual async Task DeleteCaseTemplateDocumentType(CaseTemplateDocumentType caseTemplateDocumentType)
    {
        if (caseTemplateDocumentType == null)
            throw new ArgumentNullException(nameof(caseTemplateDocumentType));

        await _caseTemplateDocumentTypeRepository.DeleteAsync(caseTemplateDocumentType);
    }

    /// <summary>
    /// Gets a case template document type mapping collection
    /// </summary>
    /// <param name="caseTemplateId">Case template identifier</param>
    /// <returns> Case template document type mapping collection</returns>
    public virtual async Task<IList<CaseTemplateDocumentType>> GetCaseTemplateDocumentTypesByCaseTemplateId(int caseTemplateId)
    {
        if (caseTemplateId == 0)
            return new List<CaseTemplateDocumentType>();

        var key = _staticCacheManager.PrepareKeyForDefaultCache(NopCasesDefaults.CaseTemplateDocumentTypesAllByCaseTemplateIdCacheKey, caseTemplateId);
        return await _staticCacheManager.GetAsync(key, async () =>
        {
            var query = from cd in _caseTemplateDocumentTypeRepository.Table
                        join ct in _caseTemplateRepository.Table on cd.CaseTemplateId equals ct.Id
                        where cd.CaseTemplateId == caseTemplateId
                        orderby cd.Id
                        select cd;

            return await query.ToListAsync();
        });
    }

    /// <summary>
    /// Gets a case template document type mapping 
    /// </summary>
    /// <param name="caseTemplateDocumentTypeId">Case template document type mapping identifier</param>
    /// <returns>Case template document type mapping</returns>
    public virtual async Task<CaseTemplateDocumentType> GetCaseTemplateDocumentTypeById(int caseTemplateDocumentTypeId)
    {
        if (caseTemplateDocumentTypeId == 0)
            return null;

        return await _caseTemplateDocumentTypeRepository.GetByIdAsync(caseTemplateDocumentTypeId, cache => default);
    }

    /// <summary>
    /// Inserts a case template document type mapping
    /// </summary>
    /// <param name="caseTemplateDocumentType">>Case template document type mapping</param>
    public virtual async Task InsertCaseTemplateDocumentType(CaseTemplateDocumentType caseTemplateDocumentType)
    {
        if (caseTemplateDocumentType == null)
            throw new ArgumentNullException(nameof(caseTemplateDocumentType));

        await _caseTemplateDocumentTypeRepository.InsertAsync(caseTemplateDocumentType);
    }

    /// <summary>
    /// Updates the case template document type mapping 
    /// </summary>
    /// <param name="caseTemplateDocumentType">>Case template document type mapping</param>
    public virtual async Task UpdateCaseTemplateDocumentType(CaseTemplateDocumentType caseTemplateDocumentType)
    {
        if (caseTemplateDocumentType == null)
            throw new ArgumentNullException(nameof(caseTemplateDocumentType));

        await _caseTemplateDocumentTypeRepository.UpdateAsync(caseTemplateDocumentType);
    }

    /// <summary>
    /// Returns a CaseTemplateDocumentType that has the specified values
    /// </summary>
    /// <param name="source">Source</param>
    /// <param name="caseTemplateId">Product identifier</param>
    /// <param name="documentTypeId">Category identifier</param>
    /// <returns>A CaseTemplateDocumentType that has the specified values; otherwise null</returns>
    public virtual CaseTemplateDocumentType FindCaseTemplateDocumentType(IList<CaseTemplateDocumentType> source, int caseTemplateId, int documentTypeId)
    {
        foreach (var caseTemplateDocumentType in source)
            if (caseTemplateDocumentType.CaseTemplateId == caseTemplateId && caseTemplateDocumentType.DocumentTypeId == documentTypeId)
                return caseTemplateDocumentType;

        return null;
    }

    #endregion

    #endregion
}