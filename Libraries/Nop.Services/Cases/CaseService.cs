using Nop.Core;
using Nop.Core.Caching;
using Nop.Core.Domain.Cases;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Logging;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Core.Domain.Stores;
using Nop.Core.Events;
using Nop.Data;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Directory;
using Nop.Services.Events;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Media;
using Nop.Services.Messages;
using Nop.Services.Payments;
using Nop.Services.Stores;
using System.Data;
using System.Threading.Tasks;

namespace Nop.Services.Cases
{
    /// <summary>
    /// Customer service
    /// </summary>
    public partial class CaseService : ICaseService
    {
        #region Fields

        protected readonly CustomerSettings _customerSettings;
        protected readonly IStaticCacheManager _cacheManager;
        protected readonly INopDataProvider _dataProvider;
        protected readonly IEventPublisher _eventPublisher;
        protected readonly IGenericAttributeService _genericAttributeService;
        protected readonly IRepository<Customer> _customerRepository;
        protected readonly IRepository<GenericAttribute> _gaRepository;
        protected readonly IRepository<CustomerPhoneNmuber> _customerPhoneNmuberRepository;
        protected readonly IRepository<ContactPerson> _contactPersonRepository;
        protected readonly IRepository<CaseDetail> _caseDetailRepository;
        protected readonly IRepository<DefendantInformation> _defendantInformationRepository;
        protected readonly IRepository<DefendantCase> _defendantCaseRepository;
        protected readonly IRepository<CaseDetailNote> _caseDetailNoteRepository;
        protected readonly IRepository<ContactPersonCase> _contactPersonCaseRepository;
        protected readonly IRepository<StoreMapping> _storeMappingRepository;
        protected readonly IRepository<CaseDetailDownload> _caseDetailDownloadRepository;
        protected readonly IDownloadService _downloadService;
        protected readonly IMessageTokenProvider _messageTokenProvider;
        protected readonly IPriceFormatter _priceFormatter;

        protected readonly IStoreMappingService _storeMappingService;
        protected readonly ICustomerService _customerService;
        protected readonly IWorkContext _workContext;
        protected readonly IPaymentService _paymentService;
        protected readonly ILogger _logger;
        protected readonly ICountryService _countryService;
        protected readonly ILocalizationService _localizationService;
        protected readonly IStateProvinceService _stateProvinceService;
        protected readonly IRepository<MortgageDetail> _mortgageDetailRepository;
        protected readonly IRepository<CaseDetailFee> _caseDetailFeeRepository;
        protected readonly IRepository<CaseDetailCreditCardPayment> _caseDetailCreditCardPaymentRepository;
        protected readonly IRepository<CaseDetailPaymentProof> _caseDetailPaymentProofRepository;
        protected readonly IRepository<CaseDetailCollateralType> _caseDetailCollateralTypeRepository;
        protected readonly CaseSettings _caseSettings;

        #endregion

        #region Ctor

        public CaseService(CustomerSettings customerSettings,
            IStaticCacheManager cacheManager,
            INopDataProvider dataProvider,
            IEventPublisher eventPublisher,
            IGenericAttributeService genericAttributeService,
            IRepository<Customer> customerRepository,
            IRepository<GenericAttribute> gaRepository,
            IRepository<CustomerPhoneNmuber> customerPhoneNmuberRepository,
            IRepository<ContactPerson> contactPersonRepository,
            IRepository<CaseDetail> caseDetailRepository,
            IRepository<DefendantInformation> defendantInformationRepository,
            IRepository<DefendantCase> defendantCaseRepository,
            IRepository<CaseDetailNote> caseDetailNoteRepository,
            IRepository<ContactPersonCase> contactPersonCaseRepository,
            IRepository<StoreMapping> storeMappingRepository,
            IRepository<CaseDetailDownload> caseDetailDownloadRepository,
            IDownloadService downloadService,
            IMessageTokenProvider messageTokenProvider,
            IPriceFormatter priceFormatter,
            IStoreMappingService storeMappingService,
            ICustomerService customerService,
            IWorkContext workContext,
            IPaymentService paymentService,
            ILogger logger,
            ICountryService countryService,
            ILocalizationService localizationService,
            IStateProvinceService stateProvinceService,
            IRepository<MortgageDetail> mortgageDetailRepository,
            IRepository<CaseDetailFee> caseDetailFeeRepository,
            IRepository<CaseDetailCreditCardPayment> caseDetailCreditCardPaymentRepository,
            IRepository<CaseDetailPaymentProof> caseDetailPaymentProofRepository,
            IRepository<CaseDetailCollateralType> caseDetailCollateralTypeRepository,
            CaseSettings caseSettings)
        {
            _customerSettings = customerSettings;
            _cacheManager = cacheManager;
            _dataProvider = dataProvider;
            _eventPublisher = eventPublisher;
            _genericAttributeService = genericAttributeService;
            _customerRepository = customerRepository;
            _gaRepository = gaRepository;
            _customerPhoneNmuberRepository = customerPhoneNmuberRepository;
            _contactPersonRepository = contactPersonRepository;
            _caseDetailRepository = caseDetailRepository;
            _defendantInformationRepository = defendantInformationRepository;
            _defendantCaseRepository = defendantCaseRepository;
            _caseDetailNoteRepository = caseDetailNoteRepository;
            _contactPersonCaseRepository = contactPersonCaseRepository;
            _storeMappingRepository = storeMappingRepository;
            _caseDetailDownloadRepository = caseDetailDownloadRepository;
            _downloadService = downloadService;
            _messageTokenProvider = messageTokenProvider;
            _priceFormatter = priceFormatter;
            _customerService = customerService;
            _storeMappingService = storeMappingService;
            _workContext = workContext;
            _paymentService = paymentService;
            _logger = logger;
            _countryService = countryService;
            _localizationService = localizationService;
            _stateProvinceService = stateProvinceService;
            _mortgageDetailRepository = mortgageDetailRepository;
            _caseDetailFeeRepository = caseDetailFeeRepository;
            _caseDetailCreditCardPaymentRepository = caseDetailCreditCardPaymentRepository;
            _caseDetailPaymentProofRepository = caseDetailPaymentProofRepository;
            _caseDetailCollateralTypeRepository = caseDetailCollateralTypeRepository;
            _caseSettings = caseSettings;
        }

        #endregion

        #region Utilities

        private int GetPercentageByCollateralType(CollateralType collateralType)
        {
            return collateralType switch
            {
                CollateralType.CreditCard => _caseSettings.CardPercentAgeOfFee,
                CollateralType.CashBond => _caseSettings.CashBondPercentAgeOfFee,
                CollateralType.PaymentPlan => _caseSettings.PaymentPlanPercentAgeOfFee,
                CollateralType.Mortgage => _caseSettings.MortgagePercentAgeOfFee,
                _ => 0
            };
        }

        private async Task<int> GetCaseServiceFeePercentageInternal(CaseDetail caseDetail)
        {
            if (caseDetail == null)
                throw new ArgumentNullException(nameof(caseDetail));

            var caseCollateralTypes = await GetCaseDetailCollateralTypesByCaseDetailId(caseDetail.Id);
            var collateralTypes = caseCollateralTypes
                .Select(ct => ct.CollateralType)
                .ToList();

            // Mortgage takes priority
            if (collateralTypes.Contains(CollateralType.Mortgage))
                return GetPercentageByCollateralType(CollateralType.Mortgage);

            // Otherwise return the highest percentage
            return collateralTypes
                .Select(GetPercentageByCollateralType)
                .Where(p => p > 0)
                .DefaultIfEmpty(0)
                .Max();
        }

        #endregion

        #region Methods

        #region Case Detail

        /// <summary>
        /// Gets all CaseDetails 
        /// </summary>
        /// <param name="applicantId">ApplicantId identifier</param>
        /// <param name="applicantName">Applicant Name; null to load all records</param>
        /// <param name="defendantName">Defendant Name; null to load all records</param>
        /// <param name="createdFromUtc">Created date from (UTC); null to load all records</param>
        /// <param name="createdToUtc">Created date to (UTC); null to load all records</param>
        /// <param name="pageIndex">Page index</param>
        /// <param name="pageSize">Page size</param>
        /// <param name="caseNumber">Case Number</param>
        /// <param name="contactPersonCustomerId">Contact Person customer identifier</param>
        /// <returns>Case detail</returns>
        public virtual async Task<IPagedList<CaseDetail>> GetAllCaseDetails(int applicantId = 0,
            string applicantName = null, string defendantName = null,
            DateTime? createdFromUtc = null, DateTime? createdToUtc = null,
            bool? archived = null, bool? active = null, int caseStatusId = 0,
            int pageIndex = 0, int pageSize = int.MaxValue, string caseNumber = null, int contactPersonCustomerId = 0)
        {
            var totalRecordsParameter = new LinqToDB.Data.DataParameter("TotalRecords", 0, dataType: LinqToDB.DataType.Int32);
            totalRecordsParameter.Direction = ParameterDirection.Output;

            LinqToDB.Data.DataParameter[] parameters = {
                    new LinqToDB.Data.DataParameter("CaseNumber", caseNumber ?? string.Empty, LinqToDB.DataType.NVarChar),
                    new LinqToDB.Data.DataParameter("ApplicantId", applicantId, LinqToDB.DataType.Int32),
                    new LinqToDB.Data.DataParameter("ApplicantName", applicantName ?? string.Empty, LinqToDB.DataType.NVarChar),
                    new LinqToDB.Data.DataParameter("DefendantName", defendantName ?? string.Empty, LinqToDB.DataType.NVarChar),
                    new LinqToDB.Data.DataParameter("CreatedFromUtc", createdFromUtc, LinqToDB.DataType.DateTime2),
                    new LinqToDB.Data.DataParameter("CreatedToUtc", createdToUtc, LinqToDB.DataType.DateTime2),
                    new LinqToDB.Data.DataParameter("Archived", archived, LinqToDB.DataType.Boolean),
                    new LinqToDB.Data.DataParameter("Active", active, LinqToDB.DataType.Boolean),
                    new LinqToDB.Data.DataParameter("CaseStatusId", caseStatusId, LinqToDB.DataType.Int32),
                    new LinqToDB.Data.DataParameter("ContactPersonCustomerId", contactPersonCustomerId, LinqToDB.DataType.Int32),
                    new LinqToDB.Data.DataParameter("PageIndex", pageIndex, LinqToDB.DataType.Int32),
                    new LinqToDB.Data.DataParameter("PageSize", pageSize, LinqToDB.DataType.Int32),
                    totalRecordsParameter
            };

            var caseDetails = await _dataProvider.QueryProcAsync<CaseDetail>("CaseDetailLoadAllPaged", parameters);
            var totalRecords = totalRecordsParameter.Value != DBNull.Value ? Convert.ToInt32(totalRecordsParameter.Value) : 0;

            return new PagedList<CaseDetail>(caseDetails, pageIndex, pageSize, totalRecords);
        }

        /// <summary>
        /// Gets a Case detail
        /// </summary>
        /// <param name="caseDetailId">Case detail identifier</param>
        /// <returns>Case detail</returns>
        public virtual async Task<CaseDetail> GetCaseDetailById(int caseDetailId)
        {
            return await _caseDetailRepository.GetByIdAsync(caseDetailId, cache => default);
        }

        /// <summary>
        /// Gets a Case detail
        /// </summary>
        /// <param name="caseGuid">Case guid</param>
        /// <returns>Case detail</returns>
        public virtual async Task<CaseDetail> GetCaseDetailByGuid(Guid caseGuid)
        {
            var query = from c in _caseDetailRepository.Table
                        where c.CaseGuid == caseGuid
                        select c;
            return await query.FirstOrDefaultAsync();
        }

        /// <summary>
        /// Gets a Case detail
        /// </summary>
        /// <param name="caseNumber">Case number</param>
        /// <param name="searchByDetail">true; search case by case detail number, false: by direct case number</param>
        /// <returns>Case detail</returns>
        public virtual async Task<CaseDetail> GetCaseDetailByCaseNumber(string caseNumber, bool searchByDetail = true)
        {
            var query = _caseDetailRepository.Table;

            if (searchByDetail)
                query = query.Where(c => c.CaseNumberDetail == caseNumber);
            else
                query = query.Where(c => c.CaseNumber == caseNumber);

            return await query.FirstOrDefaultAsync();
        }

        /// <summary>
        /// Gets latest Case detail by customer
        /// </summary>
        /// <param name="customerId">Customer identifier</param>
        /// <returns>Case detail</returns>
        public virtual async Task<CaseDetail> GetLatestCaseDetailByCustomerId(int customerId)
        {
            if (customerId == 0)
                return null;

            var query = from c in _caseDetailRepository.Table
                        where c.CustomerId == customerId
                        orderby c.CreatedOnUtc descending
                        select c;
            return await query.FirstOrDefaultAsync();
        }

        /// <summary>
        /// Inserts a Case detail
        /// </summary>
        /// <param name="caseDetail">Case detail</param>
        public virtual async Task InsertCaseDetail(CaseDetail caseDetail)
        {
            if (caseDetail == null)
                throw new ArgumentNullException(nameof(caseDetail));

            caseDetail.CreatedOnUtc = DateTime.UtcNow;
            caseDetail.UpdatedOnUtc = DateTime.UtcNow;

            await _caseDetailRepository.InsertAsync(caseDetail);
        }

        /// <summary>
        /// Updates the Case detail
        /// </summary>
        /// <param name="caseDetail">Case detail</param>
        public virtual async Task UpdateCaseDetail(CaseDetail caseDetail)
        {
            if (caseDetail == null)
                throw new ArgumentNullException(nameof(caseDetail));

            caseDetail.UpdatedOnUtc = DateTime.UtcNow;
            await _caseDetailRepository.UpdateAsync(caseDetail);
        }

        /// <summary>
        /// Delete a Case detail
        /// </summary>
        /// <param name="caseDetail">Case detail</param>
        public virtual async Task DeleteCaseDetail(CaseDetail caseDetail)
        {
            if (caseDetail == null)
                throw new ArgumentNullException(nameof(caseDetail));

            caseDetail.Deleted = true;
            await _caseDetailRepository.UpdateAsync(caseDetail);
        }

        /// <summary>
        /// Get a Case detail payment overview
        /// </summary>
        /// <param name="caseDetailId">Case detail identifier</param>
        /// <param name="authorizeTranscationId">Customer authorize transcation identifier</param>
        /// <returns>Case detail payment overview</returns>
        public virtual async Task<CaseDetailPaymentOverview> GetCaseDetailPaymentOverview(int caseDetailId,
            int authorizeTranscationId = 0)
        {
            LinqToDB.Data.DataParameter[] parameters = {
                    new LinqToDB.Data.DataParameter("CaseDetailId", caseDetailId, LinqToDB.DataType.Int32),
                    new LinqToDB.Data.DataParameter("CustomerAuthorizeTranscationId", authorizeTranscationId, LinqToDB.DataType.Int32),
            };

            var caseDetailOverviews = await _dataProvider.QueryProcAsync<CaseDetailPaymentOverview>("GetCaseDetailPaymentOverview", parameters);
            return caseDetailOverviews.FirstOrDefault() ?? new CaseDetailPaymentOverview();
        }

        #endregion

        #region Case detail collateral types

        /// <summary>
        /// Deletes a case detail collateral type mapping
        /// </summary>
        /// <param name="caseDetailCollateralType">Case template document type</param>
        public virtual async Task DeleteCaseDetailCollateralType(CaseDetailCollateralType caseDetailCollateralType)
        {
            if (caseDetailCollateralType == null)
                throw new ArgumentNullException(nameof(caseDetailCollateralType));

            await _caseDetailCollateralTypeRepository.DeleteAsync(caseDetailCollateralType);
        }

        /// <summary>
        /// Gets a case detail collateral type mapping collection
        /// </summary>
        /// <param name="caseDetailId">Case detail identifier</param>
        /// <returns> Case template document type mapping collection</returns>
        public virtual async Task<IList<CaseDetailCollateralType>> GetCaseDetailCollateralTypesByCaseDetailId(int caseDetailId)
        {
            if (caseDetailId == 0)
                return new List<CaseDetailCollateralType>();

            var key = _cacheManager.PrepareKeyForDefaultCache(NopCasesDefaults.CaseDetailCollateralTypesAllByCaseDetailIdCacheKey, caseDetailId);
            return await _cacheManager.GetAsync(key, async () =>
            {
                var query = from cdct in _caseDetailCollateralTypeRepository.Table
                            join cd in _caseDetailRepository.Table on cdct.CaseDetailId equals cd.Id
                            where cd.Id == caseDetailId
                            orderby cdct.CollateralTypeId
                            select cdct;

                return await query.ToListAsync();
            });
        }

        /// <summary>
        /// Gets a case detail collateral type mapping 
        /// </summary>
        /// <param name="caseDetailCollateralTypeId">Case template document type mapping identifier</param>
        /// <returns>Case template document type mapping</returns>
        public virtual async Task<CaseDetailCollateralType> GetCaseDetailCollateralTypeById(int caseDetailCollateralTypeId)
        {
            if (caseDetailCollateralTypeId == 0)
                return null;

            return await _caseDetailCollateralTypeRepository.GetByIdAsync(caseDetailCollateralTypeId, cache => default);
        }

        /// <summary>
        /// Inserts a case detail collateral type mapping
        /// </summary>
        /// <param name="caseDetailCollateralType">>Case template document type mapping</param>
        public virtual async Task InsertCaseDetailCollateralType(CaseDetailCollateralType caseDetailCollateralType)
        {
            if (caseDetailCollateralType == null)
                throw new ArgumentNullException(nameof(caseDetailCollateralType));

            caseDetailCollateralType.CreatedOnUtc = DateTime.UtcNow;
            await _caseDetailCollateralTypeRepository.InsertAsync(caseDetailCollateralType);
        }

        /// <summary>
        /// Updates the case detail collateral type mapping 
        /// </summary>
        /// <param name="caseDetailCollateralType">>Case template document type mapping</param>
        public virtual async Task UpdateCaseDetailCollateralType(CaseDetailCollateralType caseDetailCollateralType)
        {
            if (caseDetailCollateralType == null)
                throw new ArgumentNullException(nameof(caseDetailCollateralType));

            await _caseDetailCollateralTypeRepository.UpdateAsync(caseDetailCollateralType);
        }

        /// <summary>
        /// Returns a case detail collateral type that has the specified values
        /// </summary>
        /// <param name="source">Source</param>
        /// <param name="caseDetailId">Product identifier</param>
        /// <param name="collateralTypeId">Category identifier</param>
        /// <returns>A CaseDetailCollateralType that has the specified values; otherwise null</returns>
        public virtual CaseDetailCollateralType FindCaseDetailCollateralType(IList<CaseDetailCollateralType> source, int caseDetailId, int collateralTypeId)
        {
            foreach (var caseDetailCollateralType in source)
                if (caseDetailCollateralType.CaseDetailId == caseDetailId && caseDetailCollateralType.CollateralTypeId == collateralTypeId)
                    return caseDetailCollateralType;

            return null;
        }

        #endregion

        #region Case detail credit card payment

        /// <summary>
        /// Deletes a case detail credit card payment
        /// </summary>
        /// <param name="caseDetailCreditCardPayment">Case detail credit card payment</param>
        public virtual async Task DeleteCaseDetailCreditCardPayment(CaseDetailCreditCardPayment caseDetailCreditCardPayment)
        {
            if (caseDetailCreditCardPayment == null)
                throw new ArgumentNullException("caseDetailCreditCardPayment");

            await _caseDetailCreditCardPaymentRepository.DeleteAsync(caseDetailCreditCardPayment);
        }

        /// <summary>
        /// Gets list case detail credit card payments
        /// </summary>
        /// <param name="caseDetailId">The case detail identifier</param>
        /// <param name="pageIndex">Page index</param>
        /// <param name="pageSize">Page size</param>
        /// <returns>Case detail credit card payments</returns>
        public virtual async Task<IPagedList<CaseDetailCreditCardPayment>> GetAllCaseDetailCreditCardPayments(int caseDetailId = 0,
            int pageIndex = 0, int pageSize = int.MaxValue)
        {
            var query = _caseDetailCreditCardPaymentRepository.Table;
            if (caseDetailId > 0)
                query = query.Where(x => x.CaseDetailId == caseDetailId);

            query = query.OrderByDescending(con => con.Id);

            return await query.ToPagedListAsync(pageIndex, pageSize);
        }

        /// <summary>
        /// Gets a case detail credit card payment
        /// </summary>
        /// <param name="caseDetailCreditCardPaymentId">Case detail credit card payment identifier</param>
        /// <returns>Case detail credit card payment</returns>
        public virtual async Task<CaseDetailCreditCardPayment> GetCaseDetailCreditCardPaymentById(int caseDetailCreditCardPaymentId)
        {
            if (caseDetailCreditCardPaymentId == 0)
                return null;

            return await _caseDetailCreditCardPaymentRepository.GetByIdAsync(caseDetailCreditCardPaymentId, cache => default);
        }

        /// <summary>
        /// Gets a Case detail credit card payment
        /// </summary>
        /// <param name="caseGuid">Case fee guid</param>
        /// <returns>Case detail credit card payment</returns>
        public virtual async Task<CaseDetailCreditCardPayment> GetCaseDetailCreditCardPaymentByGuid(Guid caseGuid)
        {
            var query = from c in _caseDetailCreditCardPaymentRepository.Table
                        where c.CreditCardPaymentGuid == caseGuid
                        select c;
            return await query.FirstOrDefaultAsync();
        }

        /// <summary>
        /// Gets a Case detail by credit card payment guid
        /// </summary>
        /// <param name="creditCardPaymentGuid">Case fee guid</param>
        /// <returns>Case detail</returns>
        public virtual async Task<CaseDetail> GetCaseDetailByCreditCardPaymentGuid(Guid creditCardPaymentGuid)
        {
            var query = from c in _caseDetailCreditCardPaymentRepository.Table
                        join b in _caseDetailRepository.Table on c.CaseDetailId equals b.Id
                        where c.CreditCardPaymentGuid == creditCardPaymentGuid
                        select b;
            return await query.FirstOrDefaultAsync();
        }

        /// <summary>
        /// Gets a case detail credit card payment using case deatil id
        /// </summary>
        /// <param name="caseDetailId">Case detail identifier</param>
        /// <returns>Case detail credit card payment</returns>
        public virtual async Task<CaseDetailCreditCardPayment> GetCaseDetailCreditCardPaymentByCaseDetailId(int caseDetailId)
        {
            if (caseDetailId == 0)
                return null;

            var query = from cf in _caseDetailCreditCardPaymentRepository.Table
                        where cf.CaseDetailId == caseDetailId
                        select cf;

            return await query.FirstOrDefaultAsync();
        }

        /// <summary>
        /// Inserts a case detail credit card payment
        /// </summary>
        /// <param name="inspectionDownload">Case detail credit card payment</param>
        public virtual async Task InsertCaseDetailCreditCardPayment(CaseDetailCreditCardPayment caseDetailCreditCardPayment)
        {
            if (caseDetailCreditCardPayment == null)
                throw new ArgumentNullException("caseDetailCreditCardPayment");

            caseDetailCreditCardPayment.CreatedOnUtc = DateTime.UtcNow;
            caseDetailCreditCardPayment.UpdatedOnUtc = DateTime.UtcNow;
            await _caseDetailCreditCardPaymentRepository.InsertAsync(caseDetailCreditCardPayment);
        }

        /// <summary>
        /// Updates a case detail credit card payment
        /// </summary>
        /// <param name="caseDetailCreditCardPayment">Case detail credit card payment</param>
        public virtual async Task UpdateCaseDetailCreditCardPayment(CaseDetailCreditCardPayment caseDetailCreditCardPayment)
        {
            if (caseDetailCreditCardPayment == null)
                throw new ArgumentNullException("caseDetailCreditCardPayment");

            caseDetailCreditCardPayment.UpdatedOnUtc = DateTime.UtcNow;
            await _caseDetailCreditCardPaymentRepository.UpdateAsync(caseDetailCreditCardPayment);
        }

        /// <summary>
        /// Gets a value indicating whether capture from admin panel is allowed
        /// </summary>
        /// <param name="order">Case Detail credit card payment</param>
        /// <returns>A value indicating whether capture from admin panel is allowed</returns>
        public virtual async Task<bool> CanCaptureCaseDetailCreditCardPayment(CaseDetailCreditCardPayment caseDetailCreditCardPayment)
        {
            if (caseDetailCreditCardPayment == null)
                throw new ArgumentNullException(nameof(caseDetailCreditCardPayment));

            var caseDetail = await GetCaseDetailById(caseDetailCreditCardPayment.CaseDetailId);
            if (caseDetail == null || caseDetail.CaseStatus == CaseStatus.closed)
                return false;

            if (caseDetailCreditCardPayment.PaymentStatus == PaymentStatus.Authorized &&
                await _paymentService.SupportCaptureAsync(caseDetailCreditCardPayment.PaymentMethodSystemName))
                return true;

            return false;
        }

        /// <summary>
        /// Capture an Case credit card payment (from admin panel)
        /// </summary>
        /// <param name="caseDetailCreditCardPayment">Case Detail credit card payment</param>
        /// <returns>A list of errors; empty list if no errors</returns>
        public virtual async Task<IList<string>> CaptureCaseDetailCreditCardPayment(CaseDetailCreditCardPayment caseDetailCreditCardPayment)
        {
            if (caseDetailCreditCardPayment == null)
                throw new ArgumentNullException(nameof(caseDetailCreditCardPayment));

            if (!await CanCaptureCaseDetailCreditCardPayment(caseDetailCreditCardPayment))
                throw new NopException("Cannot do capture for case detail credit card payment.");

            var currentCustomer = await _workContext.GetCurrentCustomerAsync();

            var request = new CapturePaymentRequest();
            CapturePaymentResult result = null;
            try
            {
                var caseDetail = await GetCaseDetailById(caseDetailCreditCardPayment.CaseDetailId);

                //old info from placing order
                request.Order = new Order()
                {
                    OrderGuid = caseDetailCreditCardPayment.CreditCardPaymentGuid,
                    OrderTotal = caseDetailCreditCardPayment.AuthorizedAmount,
                    AuthorizationTransactionId = caseDetailCreditCardPayment.AuthorizationTransactionId,
                    AuthorizationTransactionCode = caseDetailCreditCardPayment.AuthorizationTransactionCode,
                    PaymentMethodSystemName = caseDetailCreditCardPayment.PaymentMethodSystemName,
                    PaymentStatusId = caseDetailCreditCardPayment.PaymentStatusId,
                };
                result = await _paymentService.CaptureAsync(request);

                if (result.Success)
                {
                    var captureDateUtc = caseDetailCreditCardPayment.CaptureDateUtc;
                    if (result.NewPaymentStatus == PaymentStatus.Paid)
                        captureDateUtc = DateTime.UtcNow;

                    caseDetailCreditCardPayment.CaptureTransactionId = result.CaptureTransactionId;
                    caseDetailCreditCardPayment.CaptureTransactionResult = result.CaptureTransactionResult;
                    caseDetailCreditCardPayment.PaymentStatus = result.NewPaymentStatus;
                    caseDetailCreditCardPayment.CaptureDateUtc = captureDateUtc;
                    await UpdateCaseDetailCreditCardPayment(caseDetailCreditCardPayment);

                    var caseDetailCardPayments = await GetAllCaseDetailCreditCardPayments(caseDetailId: caseDetailCreditCardPayment.CaseDetailId);
                    if (caseDetailCardPayments.Where(x => x.PaymentStatus == PaymentStatus.Paid).Sum(x => x.AuthorizedAmount) >= caseDetail.BailAmount)
                    {
                        caseDetail.PaidDateUtc = DateTime.UtcNow;
                        await UpdateCaseDetail(caseDetail); // updating paid status if all payments are done
                                                            //add a note
                        await InsertCaseDetailNote(new CaseDetailNote
                        {
                            CaseDetailId = caseDetailCreditCardPayment.CaseDetailId,
                            Note = "Case all payments paid successfully",
                            SystemGenerated = true,
                            DisplayToCustomer = true,
                            CreatedBy = currentCustomer.Id
                        });
                    }

                    //add a note
                    await InsertCaseDetailNote(new CaseDetailNote
                    {
                        CaseDetailId = caseDetailCreditCardPayment.CaseDetailId,
                        Note = "Case detail credit card payment #{caseDetailCreditCardPayment.Id} has been captured",
                        SystemGenerated = true,
                        DisplayToCustomer = true,
                        CreatedBy = currentCustomer.Id
                    });
                }
            }
            catch (Exception exc)
            {
                if (result == null)
                    result = new CapturePaymentResult();
                result.AddError($"Error: {exc.Message}. Full exception: {exc}");
            }

            //process errors
            var error = string.Empty;
            for (var i = 0; i < result.Errors.Count; i++)
            {
                error += $"Error {i}: {result.Errors[i]}";
                if (i != result.Errors.Count - 1)
                    error += ". ";
            }

            if (string.IsNullOrEmpty(error))
                return result.Errors;

            //add a note
            await InsertCaseDetailNote(new CaseDetailNote
            {
                CaseDetailId = caseDetailCreditCardPayment.CaseDetailId,
                Note = $"Unable to capture Case detail credit card payment #{caseDetailCreditCardPayment.Id}. {error}",
                SystemGenerated = true,
                DisplayToCustomer = true,
                CreatedBy = currentCustomer.Id
            });

            //log it
            var logError = $"Error capturing Case detail credit card payment #{caseDetailCreditCardPayment.Id}. Error: {error}";
            await _logger.InsertLogAsync(LogLevel.Error, logError, logError);
            return result.Errors;
        }

        #endregion

        #region Case Detail fee

        /// <summary>
        /// Calculate case service fee
        /// </summary>
        /// <param name="caseDetail">Case detail</param>
        /// <returns>Case service fee</returns>
        public virtual async Task<decimal> CalculateCaseServiceFee(CaseDetail caseDetail)
        {
            if (caseDetail == null)
                throw new ArgumentNullException("caseDetail");

            var percentage = await GetCaseServiceFeePercentageInternal(caseDetail);
            return percentage > 0
                ? CommonHelper.CalculateByPercentage(caseDetail.BailAmount, percentage)
                : 0;
        }

        /// <summary>
        /// Case service fee percentage
        /// </summary>
        /// <param name="caseDetail">Case detail</param>
        /// <returns>Case service fee percentage</returns>
        public virtual async Task<int> CaseServiceFeePercentage(CaseDetail caseDetail)
        {
            if (caseDetail == null)
                throw new ArgumentNullException("caseDetail");

            return await GetCaseServiceFeePercentageInternal(caseDetail);
        }

        /// <summary>
        /// Deletes a case detail fee
        /// </summary>
        /// <param name="caseDetailFee">Case detail fee</param>
        public virtual async Task DeleteCaseDetailFee(CaseDetailFee caseDetailFee)
        {
            if (caseDetailFee == null)
                throw new ArgumentNullException("caseDetailFee");

            await _caseDetailFeeRepository.DeleteAsync(caseDetailFee);
        }

        /// <summary>
        /// Gets list case detail fees
        /// </summary>
        /// <param name="caseDetailId">The case detail identifier</param>
        /// <param name="caseDetailDownloadId">The case detail download identifier</param>
        /// <param name="pageIndex">Page index</param>
        /// <param name="pageSize">Page size</param>
        /// <returns>Case detail fees</returns>
        public virtual async Task<IPagedList<CaseDetailFee>> GetAllCaseDetailFees(int caseDetailId = 0, 
            int caseDetailDownloadId = 0, int pageIndex = 0, int pageSize = int.MaxValue)
        {
            var query = _caseDetailFeeRepository.Table;
            if (caseDetailId > 0)
                query = query.Where(x => x.CaseDetailId == caseDetailId);
            if (caseDetailDownloadId > 0)
                query = query.Where(x => x.CaseDetailDownloadId == caseDetailDownloadId);

            query = query.OrderByDescending(con => con.Id);
            return await query.ToPagedListAsync(pageIndex, pageSize);
        }

        /// <summary>
        /// Gets a case detail fee
        /// </summary>
        /// <param name="caseDetailFeeId">Case detail fee identifier</param>
        /// <returns>Case detail fee</returns>
        public virtual async Task<CaseDetailFee> GetCaseDetailFeeById(int caseDetailFeeId)
        {
            if (caseDetailFeeId == 0)
                return null;

            return await _caseDetailFeeRepository.GetByIdAsync(caseDetailFeeId, cache => default);
        }

        /// <summary>
        /// Gets a Case detail fee
        /// </summary>
        /// <param name="caseGuid">Case fee guid</param>
        /// <returns>Case detail fee</returns>
        public virtual async Task<CaseDetailFee> GetCaseDetailFeeByGuid(Guid caseGuid)
        {
            var query = from c in _caseDetailFeeRepository.Table
                        where c.CaseDetailFeeGuid == caseGuid
                        select c;
            return await query.FirstOrDefaultAsync();
        }

        /// <summary>
        /// Gets a Case detail by fee guid
        /// </summary>
        /// <param name="caseGuid">Case fee guid</param>
        /// <returns>Case detail</returns>
        public virtual async Task<CaseDetail> GetCaseDetailByFeeGuid(Guid caseGuid)
        {
            var query = from c in _caseDetailFeeRepository.Table
                        join b in _caseDetailRepository.Table on c.CaseDetailId equals b.Id
                        where c.CaseDetailFeeGuid == caseGuid
                        select b;
            return await query.FirstOrDefaultAsync();
        }

        /// <summary>
        /// Gets a case detail fee
        /// </summary>
        /// <param name="caseDetailId">Case detail identifier</param>
        /// <returns>Case detail fee</returns>
        public virtual async Task<CaseDetailFee> GetCaseDetailFeeByCaseDetailId(int caseDetailId)
        {
            if (caseDetailId == 0)
                return null;

            var query = from cf in _caseDetailFeeRepository.Table
                        where cf.CaseDetailId == caseDetailId
                        select cf;

            return await query.FirstOrDefaultAsync();
        }

        /// <summary>
        /// Inserts a case detail fee
        /// </summary>
        /// <param name="inspectionDownload">Case detail fee</param>
        public virtual async Task InsertCaseDetailFee(CaseDetailFee caseDetailFee)
        {
            if (caseDetailFee == null)
                throw new ArgumentNullException("caseDetailFee");

            caseDetailFee.CreatedOnUtc = DateTime.UtcNow;
            caseDetailFee.UpdatedOnUtc = DateTime.UtcNow;
            await _caseDetailFeeRepository.InsertAsync(caseDetailFee);
        }

        /// <summary>
        /// Updates a case detail fee
        /// </summary>
        /// <param name="caseDetailFee">Case detail fee</param>
        public virtual async Task UpdateCaseDetailFee(CaseDetailFee caseDetailFee)
        {
            if (caseDetailFee == null)
                throw new ArgumentNullException("caseDetailFee");

            caseDetailFee.UpdatedOnUtc = DateTime.UtcNow;
            await _caseDetailFeeRepository.UpdateAsync(caseDetailFee);
        }

        #endregion

        #region Defendant Information / Cases

        /// <summary>
        /// Gets a Defendant information
        /// </summary>
        /// <param name="defendantInformationId">Defendant information identifier</param>
        /// <returns>Defendant information</returns>
        public virtual async Task<DefendantInformation> GetDefendantInformationById(int defendantInformationId)
        {
            if (defendantInformationId == 0)
                return null;

            return await _defendantInformationRepository.GetByIdAsync(defendantInformationId, cache => default);
        }

        /// <summary>
        /// Gets a Defendant information by using case detail identifier
        /// </summary>
        /// <param name="caseDetailId">Case detail identifier</param>
        /// <returns>Defendant information</returns>
        public virtual async Task<DefendantInformation> GetDefendantInformationByCaseDetailId(int caseDetailId)
        {
            if (caseDetailId == 0)
                return null;

            var query = from d in _defendantInformationRepository.Table
                        join dcase in _defendantCaseRepository.Table on d.CustomerId equals dcase.DefendantId
                        where dcase.CaseDetailId == caseDetailId
                        select d;

            return await query.FirstOrDefaultAsync();
        }

        /// <summary>
        /// Inserts a Defendant information
        /// </summary>
        /// <param name="defendantInformation">Defendant information</param>
        public virtual async Task InsertDefendantInformation(DefendantInformation defendantInformation)
        {
            if (defendantInformation == null)
                throw new ArgumentNullException(nameof(defendantInformation));

            await _defendantInformationRepository.InsertAsync(defendantInformation);
        }

        /// <summary>
        /// Updates the Defendant information
        /// </summary>
        /// <param name="defendantInformation">Defendant information</param>
        public virtual async Task UpdateDefendantInformation(DefendantInformation defendantInformation)
        {
            if (defendantInformation == null)
                throw new ArgumentNullException(nameof(defendantInformation));

            await _defendantInformationRepository.UpdateAsync(defendantInformation);
        }

        /// <summary>
        /// Gets a Defendant case
        /// </summary>
        /// <param name="defendantCaseId">Defendant case identifier</param>
        /// <returns>Defendant case</returns>
        public virtual async Task<DefendantCase> GetDefendantCaseById(int defendantCaseId)
        {
            if (defendantCaseId == 0)
                return null;

            return await _defendantCaseRepository.GetByIdAsync(defendantCaseId, cache => default);
        }

        /// <summary>
        /// Inserts a Defendant case
        /// </summary>
        /// <param name="defendantCase">Defendant case</param>
        public virtual async Task InsertDefendantCase(DefendantCase defendantCase)
        {
            if (defendantCase == null)
                throw new ArgumentNullException(nameof(defendantCase));

            await _defendantCaseRepository.InsertAsync(defendantCase);
        }

        /// <summary>
        /// Updates the Defendant case
        /// </summary>
        /// <param name="defendantCase">Defendant case</param>
        public virtual async Task UpdateDefendantCase(DefendantCase defendantCase)
        {
            if (defendantCase == null)
                throw new ArgumentNullException(nameof(defendantCase));

            await _defendantCaseRepository.UpdateAsync(defendantCase);
        }

        #endregion

        #region Mortgage detail / Cases

        /// <summary>
        /// Gets a Mortgage detail
        /// </summary>
        /// <param name="mortgageDetailId">Mortgage detail identifier</param>
        /// <returns>Mortgage detail</returns>
        public virtual async Task<MortgageDetail> GetMortgageDetailById(int mortgageDetailId)
        {
            if (mortgageDetailId == 0)
                return null;

            return await _mortgageDetailRepository.GetByIdAsync(mortgageDetailId, cache => default);
        }

        /// <summary>
        /// Gets a Mortgage detail by using case detail identifier
        /// </summary>
        /// <param name="caseDetailId">Case detail identifier</param>
        /// <returns>Mortgage detail</returns>
        public virtual async Task<MortgageDetail> GetMortgageDetailByCaseDetailId(int caseDetailId)
        {
            if (caseDetailId == 0)
                return null;

            var query = from d in _mortgageDetailRepository.Table
                        where d.CaseDetailId == caseDetailId
                        select d;

            return await query.FirstOrDefaultAsync();
        }

        /// <summary>
        /// Inserts a Mortgage detail
        /// </summary>
        /// <param name="mortgageDetail">Mortgage detail</param>
        public virtual async Task InsertMortgageDetail(MortgageDetail mortgageDetail)
        {
            if (mortgageDetail == null)
                throw new ArgumentNullException(nameof(mortgageDetail));

            await _mortgageDetailRepository.InsertAsync(mortgageDetail);
        }

        /// <summary>
        /// Updates the Mortgage detail
        /// </summary>
        /// <param name="mortgageDetail">Mortgage detail</param>
        public virtual async Task UpdateMortgageDetail(MortgageDetail mortgageDetail)
        {
            if (mortgageDetail == null)
                throw new ArgumentNullException(nameof(mortgageDetail));

            await _mortgageDetailRepository.UpdateAsync(mortgageDetail);
        }

        #endregion

        #region Payment proofs / Cases

        /// <summary>
        /// Gets a payment proof detail
        /// </summary>
        /// <param name="paymentProofId">Payment proof detail identifier</param>
        /// <returns>Payment proof detail</returns>
        public virtual async Task<CaseDetailPaymentProof> GetCaseDetailPaymentProofById(int paymentProofId)
        {
            if (paymentProofId == 0)
                return null;

            return await _caseDetailPaymentProofRepository.GetByIdAsync(paymentProofId, cache => default);
        }

        /// <summary>
        /// Gets all payment proofs
        /// </summary>
        /// <param name="caseDetailId">Case detail identifier</param>
        /// <param name="statusId">Payment proof status</param>
        /// <param name="typeId">Case payment proof type</param>
        /// <param name="pageIndex">Page index</param>
        /// <param name="pageSize">Page size</param>
        /// <param name="getOnlyTotalCount">A value in indicating whether you want to load only total number of records. Set to "true" if you don't want to load data from database</param>
        /// <returns>Payment proofs detail</returns>
        public virtual async Task<IPagedList<CaseDetailPaymentProof>> GetAllCaseDetailPaymentProofs(int caseDetailId, 
            int statusId = 0, int typeId = 0,
            int pageIndex = 0, int pageSize = int.MaxValue, bool getOnlyTotalCount = false)
        {
            if (caseDetailId == 0)
                return null;

            var query = from d in _caseDetailPaymentProofRepository.Table
                        where d.CaseDetailId == caseDetailId
                        && (statusId == 0 || d.CasePaymentProofStatusId == statusId)
                        && (typeId == 0 || d.CasePaymentProofTypeId == typeId)
                        select d;

            var proofs = await query.ToPagedListAsync(pageIndex, pageSize, getOnlyTotalCount);
            return proofs;
        }

        /// <summary>
        /// Gets a case detail payment proof linked with document download
        /// </summary>
        /// <param name="caseDetailDownloadId">Case detail download identifier</param>
        /// <returns>Case detail payment proof</returns>
        public virtual async Task<CaseDetailPaymentProof> GetCaseDetailPaymentProofByDownloadId(int caseDetailDownloadId)
        {
            var query = from cp in _caseDetailPaymentProofRepository.Table
                        where cp.CaseDetailDownloadId == caseDetailDownloadId
                        select cp;

            return await query.FirstOrDefaultAsync();
        }

        /// <summary>
        /// Gets a case detail payment proof linked with fee
        /// </summary>
        /// <param name="caseDetailFeeId">Case detail fee identifier</param>
        /// <returns>Case detail payment proof</returns>
        public virtual async Task<CaseDetailPaymentProof> GetCaseDetailPaymentProofByFeeIdAsync(int caseDetailFeeId)
        {
            var query = from cp in _caseDetailPaymentProofRepository.Table
                        where cp.CaseDetailFeeId == caseDetailFeeId
                        select cp;

            return await query.FirstOrDefaultAsync();
        }

        /// <summary>
        /// Inserts a payment proof detail
        /// </summary>
        /// <param name="mortgageDetail">Payment proof detail</param>
        public virtual async Task InsertCaseDetailPaymentProof(CaseDetailPaymentProof paymentProof)
        {
            if (paymentProof == null)
                throw new ArgumentNullException(nameof(paymentProof));

            paymentProof.CreatedOnUtc = DateTime.UtcNow;
            await _caseDetailPaymentProofRepository.InsertAsync(paymentProof);
        }

        /// <summary>
        /// Updates the payment proof detail
        /// </summary>
        /// <param name="mortgageDetail">Payment proof detail</param>
        public virtual async Task UpdateCaseDetailPaymentProof(CaseDetailPaymentProof paymentProof)
        {
            if (paymentProof == null)
                throw new ArgumentNullException(nameof(paymentProof));

            await _caseDetailPaymentProofRepository.UpdateAsync(paymentProof);
        }

        #endregion

        #region Contact person informations

        /// <summary>
        /// Delete a Contact person informations and set related customer deleted
        /// </summary>
        /// <param name="contactPerson">Contact person informations</param>
        public virtual async Task DeleteContactPerson(ContactPerson contactPerson)
        {
            if (contactPerson == null)
                throw new ArgumentNullException(nameof(contactPerson));

            await _contactPersonRepository.DeleteAsync(contactPerson);
        }

        /// <summary>
        /// Gets a Contact person informations
        /// </summary>
        /// <param name="caseDetailId">Contact person informations identifier</param>
        /// <returns>Contact person informations</returns>
        public virtual async Task<ContactPerson> GetContactPersonById(int contactPersonId)
        {
            if (contactPersonId == 0)
                return null;

            return await _contactPersonRepository.GetByIdAsync(contactPersonId, cache => default);
        }

        /// <summary>
        /// Gets all Contact person informations 
        /// </summary>
        /// <param name="applicantId">Applicant identifier; 0 if you want to get all records</param>
        /// <param name="caseDetailId">Case detail identifier; 0 if you want to get all records</param>
        /// <param name="customerId">Customer identifier; 0 if you want to get all records</param>
        /// <param name="pageIndex">Page index</param>
        /// <param name="pageSize">Page size</param>
        /// <param name="getOnlyTotalCount">A value in indicating whether you want to load only total number of records. Set to "true" if you don't want to load data from database</param>
        /// <returns>Contact person informations</returns>
        public virtual async Task<IPagedList<ContactPerson>> GetAllContactPersons(int applicantId = 0,
            int caseDetailId = 0, int customerId = 0, int pageIndex = 0, int pageSize = int.MaxValue,
            bool getOnlyTotalCount = false)
        {
            var key = _cacheManager.PrepareKeyForDefaultCache(NopCasesDefaults.ContactPersons_All_Key, applicantId, caseDetailId,
                customerId, pageIndex, pageSize, getOnlyTotalCount);
            return await _cacheManager.GetAsync(key, async () =>
            {
                var query = from cp in _contactPersonRepository.Table
                            join c in _customerRepository.Table on cp.CustomerId equals c.Id
                            where !c.Deleted
                            select cp;

                if (customerId > 0)
                    query = query.Where(x => x.CustomerId == customerId);
                if (applicantId > 0)
                    query = query.Where(x => x.ApplicantId == applicantId);

                if (caseDetailId > 0)
                {
                    // get contact persons based on case id
                    query = from con in query
                            join conper in _contactPersonCaseRepository.Table on con.Id equals conper.ContactPersonId
                            where conper.CaseId == caseDetailId && !conper.Deleted
                            select con;
                }

                query = query.OrderByDescending(con => con.Id);

                var players = await query.ToPagedListAsync(pageIndex, pageSize, getOnlyTotalCount);
                return players;
            });
        }

        /// <summary>
        /// Inserts a Contact person information
        /// </summary>
        /// <param name="contactPerson">Contact person information</param>
        public virtual async Task InsertContactPerson(ContactPerson contactPerson)
        {
            if (contactPerson == null)
                throw new ArgumentNullException(nameof(contactPerson));

            await _contactPersonRepository.InsertAsync(contactPerson);
        }

        /// <summary>
        /// Updates the Contact person information
        /// </summary>
        /// <param name="contactPerson">Contact person information</param>
        public virtual async Task UpdateContactPerson(ContactPerson contactPerson)
        {
            if (contactPerson == null)
                throw new ArgumentNullException(nameof(contactPerson));

            await _contactPersonRepository.UpdateAsync(contactPerson);
        }

        /// <summary>
        /// Delete a Contact person case
        /// </summary>
        /// <param name="contactPersonCase">Contact person case</param>
        public virtual async Task DeleteContactPersonCase(ContactPersonCase contactPersonCase)
        {
            if (contactPersonCase == null)
                throw new ArgumentNullException(nameof(contactPersonCase));

            await _contactPersonCaseRepository.DeleteAsync(contactPersonCase);
        }

        /// <summary>
        /// Gets a Contact person case
        /// </summary>
        /// <param name="contactPersonCaseId">Contact person case identifier</param>
        /// <returns>Contact person case</returns>
        public virtual async Task<ContactPersonCase> GetContactPersonCaseById(int contactPersonCaseId)
        {
            if (contactPersonCaseId == 0)
                return null;

            return await _contactPersonCaseRepository.GetByIdAsync(contactPersonCaseId, cache => default);
        }

        /// <summary>
        /// Gets all Contact person case 
        /// </summary>
        /// <param name="contactPersonId">ContactPerson identifier; 0 if you want to get all records</param>
        /// <param name="pageIndex">Page index</param>
        /// <param name="pageSize">Page size</param>
        /// <returns>Contact person informations</returns>
        public virtual async Task<IPagedList<ContactPersonCase>> GetAllContactPersonCases(int contactPersonId = 0, int pageIndex = 0, int pageSize = int.MaxValue)
        {
            var query = _contactPersonCaseRepository.Table;
            if (contactPersonId > 0)
                query = query.Where(x => x.ContactPersonId == contactPersonId);

            query = query.Where(con => !con.Deleted);
            query = query.OrderByDescending(con => con.Id);

            var contactCases = await query.ToPagedListAsync(pageIndex, pageSize);
            return contactCases;
        }

        /// <summary>
        /// Inserts a Contact person case
        /// </summary>
        /// <param name="contactPersonCase">Contact person case</param>
        public virtual async Task InsertContactPersonCase(ContactPersonCase contactPersonCase)
        {
            if (contactPersonCase == null)
                throw new ArgumentNullException(nameof(contactPersonCase));

            await _contactPersonCaseRepository.InsertAsync(contactPersonCase);
        }

        /// <summary>
        /// Updates the Contact person case
        /// </summary>
        /// <param name="contactPersonCase">Contact person case</param>
        public virtual async Task UpdateContactPersonCase(ContactPersonCase contactPersonCase)
        {
            if (contactPersonCase == null)
                throw new ArgumentNullException(nameof(contactPersonCase));

            await _contactPersonCaseRepository.UpdateAsync(contactPersonCase);
        }

        #endregion

        #region Case detail note

        /// <summary>
        /// Delete a case detail note
        /// </summary>
        /// <param name="caseDetailNote">Case detail note</param>
        public virtual async Task DeleteCaseDetailNote(CaseDetailNote caseDetailNote)
        {
            if (caseDetailNote == null)
                throw new ArgumentNullException(nameof(caseDetailNote));

            await _caseDetailNoteRepository.DeleteAsync(caseDetailNote);
        }

        /// <summary>
        /// Gets a case detail note
        /// </summary>
        /// <param name="caseDetailNoteId">Case detail note identifier</param>
        /// <returns>Case detail note</returns>
        public virtual async Task<CaseDetailNote> GetCaseDetailNoteById(int caseDetailNoteId)
        {
            if (caseDetailNoteId == 0)
                return null;

            return await _caseDetailNoteRepository.GetByIdAsync(caseDetailNoteId, cache => default);
        }

        /// <summary>
        /// Gets a case detail note
        /// </summary>
        /// <param name="note">Case detail note</param>
        /// <param name="caseDetailId">Case detail identifier, if 0 load any otherwise load from specified case</param>
        /// <returns>Case detail note</returns>
        public virtual async Task<CaseDetailNote> GetCaseDetailNoteByNote(string note, int caseDetailId = 0)
        {
            var query = from no in _caseDetailNoteRepository.Table
                        where no.Note == note
                        select no;

            if (caseDetailId > 0)
                query = query.Where(x => x.CaseDetailId == caseDetailId);

            return await query.FirstOrDefaultAsync();
        }

        /// <summary>
        /// Gets all case detail note 
        /// </summary>
        /// <param name="note">Note name if not have value load all</param>
        /// <param name="caseDetailId">Case Detail Id if not have value load all, or load for specific case</param>
        /// <param name="displayToCustomer">DisplayToCustomer if not have value load all</param>
        /// <param name="pageIndex">Page index</param>
        /// <param name="pageSize">Page size</param>
        /// <param name="showSystemGenerated">ShowSystemGenerated if true show system generated too otherwise only default</param>
        /// <returns>Contact person informations</returns>
        public virtual async Task<IPagedList<CaseDetailNote>> GetAllCaseDetailNotes(string note = null, int caseDetailId = 0,
            bool? displayToCustomer = null, int pageIndex = 0, int pageSize = int.MaxValue, bool showSystemGenerated = false)
        {
            var query = from cdn in _caseDetailNoteRepository.Table
                        where !cdn.Deleted
                        select cdn;
            if (!string.IsNullOrEmpty(note))
                query = query.Where(x => x.Note.Contains(note));

            if (caseDetailId > 0)
                query = query.Where(x => x.CaseDetailId == caseDetailId);

            if (displayToCustomer.HasValue)
                query = query.Where(x => x.DisplayToCustomer == displayToCustomer);

            if (!showSystemGenerated)
                query = query.Where(x => !x.SystemGenerated);

            query = query.OrderByDescending(con => con.CreatedOnUtc);
            var players = await query.ToPagedListAsync(pageIndex, pageSize);
            return players;
        }

        /// <summary>
        /// Inserts a case detail note
        /// </summary>
        /// <param name="caseDetailNote">Case detail note</param>
        public virtual async Task InsertCaseDetailNote(CaseDetailNote caseDetailNote)
        {
            if (caseDetailNote == null)
                throw new ArgumentNullException(nameof(caseDetailNote));

            caseDetailNote.CreatedOnUtc = DateTime.UtcNow;
            await _caseDetailNoteRepository.InsertAsync(caseDetailNote);
        }

        /// <summary>
        /// Updates the case detail note
        /// </summary>
        /// <param name="caseDetailNote">Case detail note</param>
        public virtual async Task UpdateCaseDetailNote(CaseDetailNote caseDetailNote)
        {
            if (caseDetailNote == null)
                throw new ArgumentNullException(nameof(caseDetailNote));

            await _caseDetailNoteRepository.UpdateAsync(caseDetailNote);
        }

        #endregion

        #region Case Detail Download

        /// <summary>
        /// Deletes a case detail download
        /// </summary>
        /// <param name="caseDetailDownload">Case detail download</param>
        public virtual async Task DeleteCaseDetailDownload(CaseDetailDownload caseDetailDownload)
        {
            if (caseDetailDownload == null)
                throw new ArgumentNullException("caseDetailDownload");

            await _caseDetailDownloadRepository.DeleteAsync(caseDetailDownload);
        }

        /// <summary>
        /// Gets list case detail downloads by case detail identifier
        /// </summary>
        /// <param name="caseDetailId">The case detail identifier</param>
        /// <param name="customerId">The customer identifier</param>
        /// <param name="accept">null to load all and 1 to load for accepted</param>
        /// <param name="pageIndex">Page index</param>
        /// <param name="pageSize">Page size</param>
        /// <param name="documentTypes">null to load all</param>
        /// <returns>Case detail downloads</returns>
        public virtual async Task<IPagedList<CaseDetailDownload>> GetAllCaseDetailDownloads(int caseDetailId = 0, int customerId = 0, bool? accept = null,
            int pageIndex = 0, int pageSize = int.MaxValue, int[] documentTypes = null)
        {
            var query = _caseDetailDownloadRepository.Table;
            if (caseDetailId > 0)
                query = query.Where(x => x.CaseDetailId == caseDetailId);

            if (customerId > 0)
                query = query.Where(x => x.CustomerId == customerId);

            if (accept.HasValue)
                query = query.Where(x => x.Accept == accept.Value);

            if (documentTypes != null)
                query = query.Where(x => documentTypes.Contains(x.DocumentUploadTypeId));

            if (customerId > 0)
                query = query.OrderBy(con => con.DisplayOrder);
            else
                query = query.OrderByDescending(con => con.Id);

            var dwnloads = await query.ToPagedListAsync(pageIndex, pageSize);
            return dwnloads;
        }

        /// <summary>
        /// Gets a case detail download
        /// </summary>
        /// <param name="caseDetailDownloadId">Case detail download identifier</param>
        /// <returns>Case detail download</returns>
        public virtual async Task<CaseDetailDownload> GetCaseDetailDownloadById(int caseDetailDownloadId)
        {
            if (caseDetailDownloadId == 0)
                return null;

            return await _caseDetailDownloadRepository.GetByIdAsync(caseDetailDownloadId, cache => default);
        }

        /// <summary>
        /// Inserts a case detail download
        /// </summary>
        /// <param name="inspectionDownload">Case detail download</param>
        public virtual async Task InsertCaseDetailDownload(CaseDetailDownload caseDetailDownload)
        {
            if (caseDetailDownload == null)
                throw new ArgumentNullException("caseDetailDownload");

            caseDetailDownload.CreatedOnUtc = DateTime.UtcNow;
            await _caseDetailDownloadRepository.InsertAsync(caseDetailDownload);
        }

        /// <summary>
        /// Updates a case detail download
        /// </summary>
        /// <param name="caseDetailDownload">Case detail download</param>
        public virtual async Task UpdateCaseDetailDownload(CaseDetailDownload caseDetailDownload)
        {
            if (caseDetailDownload == null)
                throw new ArgumentNullException("caseDetailDownload");

            if (caseDetailDownload.Accept)
                caseDetailDownload.ApprovedDateUtc = DateTime.UtcNow;

            await _caseDetailDownloadRepository.UpdateAsync(caseDetailDownload);
        }

        #endregion

        #endregion
    }
}