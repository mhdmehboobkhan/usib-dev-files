using Nop.Core;
using Nop.Core.Caching;
using Nop.Core.Domain.Cases;
using Nop.Core.Domain.Customers;
using Nop.Data;
using Nop.Data.Extensions;
using Nop.Plugin.Payments.AuthorizeNet.Domain;
using Nop.Services.Catalog;
using Nop.Services.Localization;

namespace Nop.Plugin.Payments.AuthorizeNet.Services
{
    /// <summary>
    /// Store customer card detail service
    /// </summary>
    public partial class AuthorizeNetService : IAuthorizeNetService
    {
        #region Fields

        private readonly IStaticCacheManager _cacheManager;
        private readonly IWorkContext _workContext;
        private readonly IRepository<CustomerCardDetail> _customerCardDetailRepository;
        private readonly IRepository<AuthorizeNetMerchantAccount> _authorizeNetMerchantAccountRepository;
        private readonly IRepository<CustomerCardDetailAuthorizeInfo> _customerCardDetailAuthorizeInfoRepository;
        private readonly IRepository<CardTransactionExpireDetail> _cardTransactionExpireDetailRepository;
        private readonly IRepository<CustomerAuthorizeTranscation> _customerAuthorizeTranscationRepository;
        private readonly IRepository<CaseDetailCreditCardPayment> _caseDetailCreditCardPaymentRepository;
        private readonly IRepository<CardSequence> _cardSequenceRepository;
        private readonly IRepository<Customer> _customerRepository;
        private readonly IRepository<CaseDetail> _caseDetailRepository;
        private readonly ILocalizationService _localizationService;
        private readonly IPriceFormatter _priceFormatter;
        private readonly INopDataProvider _dataProvider;

        #endregion

        #region Ctor

        /// <summary>
        /// Ctor
        /// </summary>
        /// <param name="cacheManager">Cache manager</param>
        /// <param name="storePickupPointRepository">Store customer card detail repository</param>
        public AuthorizeNetService(IStaticCacheManager cacheManager,
            IWorkContext workContext,
            IRepository<CustomerCardDetail> customerCardDetailRepository,
            IRepository<AuthorizeNetMerchantAccount> authorizeNetMerchantAccountRepository,
            IRepository<CustomerCardDetailAuthorizeInfo> customerCardDetailAuthorizeInfoRepository,
            IRepository<CardTransactionExpireDetail> cardTransactionExpireDetailRepository,
            IRepository<CustomerAuthorizeTranscation> customerAuthorizeTranscationRepository,
            IRepository<CaseDetailCreditCardPayment> caseDetailCreditCardPaymentRepository,
            IRepository<CardSequence> cardSequenceRepository,
            IRepository<Customer> customerRepository,
            IRepository<CaseDetail> caseDetailRepository,
            ILocalizationService localizationService,
            IPriceFormatter priceFormatter,
            INopDataProvider dataProvider)
        {
            _cacheManager = cacheManager;
            _workContext = workContext;
            _customerCardDetailRepository = customerCardDetailRepository;
            _authorizeNetMerchantAccountRepository = authorizeNetMerchantAccountRepository;
            _customerCardDetailAuthorizeInfoRepository = customerCardDetailAuthorizeInfoRepository;
            _cardTransactionExpireDetailRepository = cardTransactionExpireDetailRepository;
            _customerAuthorizeTranscationRepository = customerAuthorizeTranscationRepository;
            _caseDetailCreditCardPaymentRepository = caseDetailCreditCardPaymentRepository;
            _cardSequenceRepository = cardSequenceRepository;
            _customerRepository = customerRepository;
            _caseDetailRepository = caseDetailRepository;
            _localizationService = localizationService;
            _priceFormatter = priceFormatter;
            _dataProvider = dataProvider;
        }

        #endregion

        #region Merchant accounts

        /// <summary>
        /// Gets all authorize net merchant accounts
        /// </summary>
        /// <param name="storeId">The store identifier; pass 0 to load all records</param>
        /// <param name="pageIndex">Page index</param>
        /// <param name="pageSize">Page size</param>
        /// <param name="loginId">Login Iddentifier</param>
        /// <param name="active">Show all if not null, 0 for all unactive, 1 for all active</param>
        /// <returns>Authorize net merchant accounts</returns>
        public virtual async Task<IPagedList<AuthorizeNetMerchantAccount>> GetAllAuthorizeNetMerchantAccounts(int storeId = 0, int pageIndex = 0, int pageSize = int.MaxValue,
            string loginId = null, bool? active = null)
        {
            var key = _cacheManager.PrepareKeyForDefaultCache(AuthorizeNetConstants.AuthorizeNetMerchantAccountAllKey, pageIndex, pageSize, storeId, loginId,
                active.HasValue ? active.ToString() : "");

            return await _cacheManager.GetAsync(key, async () =>
            {
                var query = _authorizeNetMerchantAccountRepository.Table;
                query = query.Where(account => !account.Deleted);

                if (storeId > 0)
                    query = query.Where(account => account.StoreId == storeId || account.StoreId == 0);

                if (!string.IsNullOrEmpty(loginId))
                    query = query.Where(account => account.LoginId.Contains(loginId));

                if (active.HasValue)
                    query = query.Where(account => account.Active == active.Value);

                query = query.OrderByDescending(point => point.DisplayOrder);

                return await query.ToPagedListAsync(pageIndex, pageSize);
            });
        }

        /// <summary>
        /// Gets a authorize net merchant account
        /// </summary>
        /// <param name="loginId">Login identifier</param>
        /// <returns>Authorize net merchant account</returns>
        public virtual async Task<AuthorizeNetMerchantAccount> GetAuthorizeNetMerchantAccountByLoginId(string loginId)
        {
            var key = _cacheManager.PrepareKeyForDefaultCache(AuthorizeNetConstants.AuthorizeNetMerchantAccountByLoginIdKey, loginId);

            return await _cacheManager.GetAsync(key, async () =>
            {
                var query = from account in _authorizeNetMerchantAccountRepository.Table
                            where account.LoginId == loginId
                            select account;

                return await query.FirstOrDefaultAsync();
            });
        }

        /// <summary>
        /// Gets a authorize net merchant account
        /// </summary>
        /// <param name="authorizeNetMerchantAccountId">Authorize net merchant account identifier</param>
        /// <returns>Authorize net merchant account</returns>
        public virtual async Task<AuthorizeNetMerchantAccount> GetAuthorizeNetMerchantAccountById(int authorizeNetMerchantAccountId)
        {
            return await _authorizeNetMerchantAccountRepository.GetByIdAsync(authorizeNetMerchantAccountId, cache => default);
        }

        /// <summary>
        /// Inserts a authorize net merchant account
        /// </summary>
        /// <param name="authorizeNetMerchantAccount">Authorize net merchant account</param>
        public virtual async Task InsertAuthorizeNetMerchantAccount(AuthorizeNetMerchantAccount authorizeNetMerchantAccount)
        {
            if (authorizeNetMerchantAccount == null)
                throw new ArgumentNullException(nameof(authorizeNetMerchantAccount));

            authorizeNetMerchantAccount.CreatedOnUtc = DateTime.UtcNow;
            await _authorizeNetMerchantAccountRepository.InsertAsync(authorizeNetMerchantAccount);
        }

        /// <summary>
        /// Updates the authorize net merchant account
        /// </summary>
        /// <param name="authorizeNetMerchantAccount">Authorize net merchant account</param>
        public virtual async Task UpdateAuthorizeNetMerchantAccount(AuthorizeNetMerchantAccount authorizeNetMerchantAccount)
        {
            if (authorizeNetMerchantAccount == null)
                throw new ArgumentNullException(nameof(authorizeNetMerchantAccount));

            await _authorizeNetMerchantAccountRepository.UpdateAsync(authorizeNetMerchantAccount);
        }

        /// <summary>
        /// Deletes a authorize net merchant account
        /// </summary>
        /// <param name="authorizeNetMerchantAccount">Authorize net merchant account</param>
        public virtual async Task DeleteAuthorizeNetMerchantAccount(AuthorizeNetMerchantAccount authorizeNetMerchantAccount)
        {
            if (authorizeNetMerchantAccount == null)
                throw new ArgumentNullException(nameof(authorizeNetMerchantAccount));

            await _authorizeNetMerchantAccountRepository.DeleteAsync(authorizeNetMerchantAccount);
        }

        #endregion

        #region Customer card detail

        /// <summary>
        /// Gets all customer card details
        /// </summary>
        /// <param name="storeId">The store identifier; pass 0 to load all records</param>
        /// <param name="customerId">The customer identifier; pass 0 to load all records</param>
        /// <param name="showWithoutExpireDetailOnly">Show only those cards whose transaction expire detail (bin) not set</param>
        /// <param name="showOnlyAvailable">Show only available based on already used with other transactions</param>
        /// <param name="pageIndex">Page index</param>
        /// <param name="pageSize">Page size</param>
        /// <returns>Customer card details</returns>
        public virtual async Task<IPagedList<CustomerCardDetail>> GetAllCustomerCardDetails(int storeId = 0,
            int customerId = 0, bool showWithoutExpireDetailOnly = false, bool showOnlyAvailable = false,
            int pageIndex = 0, int pageSize = int.MaxValue)
        {
            var query = from detail in _customerCardDetailRepository.Table
                        join ccdai in _customerCardDetailAuthorizeInfoRepository.Table on detail.Id equals ccdai.CustomerCardDetailId
                        where !detail.Deleted
                        select detail;
            if (storeId > 0)
                query = query.Where(ccd => ccd.StoreId == storeId || ccd.StoreId == 0);

            if (customerId > 0)
                query = query.Where(ccd => ccd.CustomerId == customerId);

            if (showWithoutExpireDetailOnly)
                query = query.Where(ccd => ccd.CardTransactionExpireDetailId == 0);

            if (showOnlyAvailable)
            {
                query = query.Where(ccd => !ccd.IsOnHold);
                query = from ccd in query
                        join cat in _customerAuthorizeTranscationRepository.Table on ccd.Id equals cat.CustomerCardDetailId into transactions
                        from t in transactions.Where(x => x.Active && x.TransactionStatusId == (int)AuthorizeTransactionStatus.Processing).DefaultIfEmpty()
                        where t == null  // No active processing transactions found
                        select ccd;
            }

            // Remove duplicates
            query = query.Distinct();
            query = query.OrderByDescending(ccd => ccd.CreatedOnUtc);

            return await query.ToPagedListAsync(pageIndex, pageSize);
        }

        /// <summary>
        /// Gets all customer card details with process transaction expiration details
        /// </summary>
        /// <param name="storeId">The store identifier; pass 0 to load all records</param>
        /// <param name="customerId">The customer identifier; pass 0 to load all records</param>
        /// <param name="cardStatusId">Card status identifier, pass 0 to load all</param>
        /// <param name="applicantFirstName">First name; null to load all customers</param>
        /// <param name="applicantLastName">Last name; null to load all customers</param>
        /// <param name="applicantEmail">Email; null to load all customers</param>
        /// <param name="leaveDaysLeft">Leave days left check, pass fals if want to check days left count</param>
        /// <param name="daysLeft">Days left count to get record</param>
        /// <param name="pageIndex">Page index</param>
        /// <param name="pageSize">Page size</param>
        /// <returns>Customer card details with process transaction</returns>
        public virtual async Task<IPagedList<CustomerCardDetailWithTransaction>> GetCustomerCardDetailsWithTransactionDetail(int storeId = 0, int customerId = 0,
            int[] cardStatusIds = null, string applicantFirstName = "", string applicantLastName = "", string applicantEmail = "",
            bool leaveDaysLeft = false, int daysLeft = 0, int pageIndex = 0, int pageSize = int.MaxValue)
        {
            //some databases don't support int.MaxValue
            if (pageSize == int.MaxValue)
                pageSize = int.MaxValue - 1;

            LinqToDB.Data.DataParameter[] parameters = {
                    _dataProvider.CreateParameter("StoreId", storeId, LinqToDB.DataType.Int32),
                    _dataProvider.CreateParameter("CustomerId", customerId, LinqToDB.DataType.Int32),
                    _dataProvider.CreateParameter("CardStatusIds", (cardStatusIds != null ? string.Join(",", cardStatusIds) : ""), LinqToDB.DataType.NVarChar),
                    _dataProvider.CreateParameter("CardHolderFirstName", applicantFirstName, LinqToDB.DataType.NVarChar),
                    _dataProvider.CreateParameter("CardHolderLastName", applicantLastName, LinqToDB.DataType.NVarChar),
                    _dataProvider.CreateParameter("CardHolderEmail", applicantEmail, LinqToDB.DataType.NVarChar),
                    _dataProvider.CreateParameter("LeaveDaysLeft", leaveDaysLeft, LinqToDB.DataType.Boolean),
                    _dataProvider.CreateParameter("DaysLeft", daysLeft, LinqToDB.DataType.Int32),
                    _dataProvider.CreateParameter("PageIndex", pageIndex, LinqToDB.DataType.Int32),
                    _dataProvider.CreateParameter("PageSize", pageSize, LinqToDB.DataType.Int32)
                };
            var transactions = await _dataProvider.QueryProcAsync<CustomerCardDetailWithTransaction>("GetCustomerCardDetailWithTransaction", parameters);

            var totalRecord = transactions.FirstOrDefault()?.TotalRecord ?? 0;
            return new PagedList<CustomerCardDetailWithTransaction>(transactions, pageIndex, pageSize, totalRecord);
        }

        /// <summary>
        /// Gets a customer card detail
        /// </summary>
        /// <param name="customerCardDetailId">Customer card detail identifier</param>
        /// <returns>Customer card detail</returns>
        public virtual async Task<CustomerCardDetail> GetCustomerCardDetailById(int customerCardDetailId)
        {
            return await _customerCardDetailRepository.GetByIdAsync(customerCardDetailId, cache => default);
        }

        /// <summary>
        /// Gets a customer card detail
        /// </summary>
        /// <param name="customerId">Customer identifier</param>
        /// <returns>Customer card detail</returns>
        public virtual async Task<CustomerCardDetail> GetCustomerCardDetailByCustomerId(int customerId)
        {
            var key = _cacheManager.PrepareKeyForDefaultCache(AuthorizeNetConstants.CustomerCardDetailByCustomerIdKey, customerId);

            return await _cacheManager.GetAsync(key, async () =>
            {
                var query = from carddetail in _customerCardDetailRepository.Table
                            where carddetail.CustomerId == customerId
                            select carddetail;

                return await query.FirstOrDefaultAsync();
            });
        }

        /// <summary>
        /// Inserts a customer card detail
        /// </summary>
        /// <param name="customerCardDetail">Customer card detail</param>
        public virtual async Task InsertCustomerCardDetail(CustomerCardDetail customerCardDetail)
        {
            if (customerCardDetail == null)
                throw new ArgumentNullException(nameof(customerCardDetail));

            customerCardDetail.CreatedBy = (await _workContext.GetCurrentCustomerAsync()).Id;
            customerCardDetail.CreatedOnUtc = DateTime.UtcNow;
            customerCardDetail.UpdatedOnUtc = DateTime.UtcNow;
            await _customerCardDetailRepository.InsertAsync(customerCardDetail);
        }

        /// <summary>
        /// Updates the customer card detail
        /// </summary>
        /// <param name="customerCardDetail">Customer card detail</param>
        public virtual async Task UpdateCustomerCardDetail(CustomerCardDetail customerCardDetail)
        {
            if (customerCardDetail == null)
                throw new ArgumentNullException(nameof(customerCardDetail));

            customerCardDetail.UpdatedOnUtc = DateTime.UtcNow;
            await _customerCardDetailRepository.UpdateAsync(customerCardDetail);
        }

        /// <summary>
        /// Deletes a customer card detail
        /// </summary>
        /// <param name="customerCardDetail">Customer card detail</param>
        public virtual async Task DeleteCustomerCardDetail(CustomerCardDetail customerCardDetail)
        {
            if (customerCardDetail == null)
                throw new ArgumentNullException(nameof(customerCardDetail));

            await _customerCardDetailRepository.DeleteAsync(customerCardDetail);
        }

        #endregion

        #region Customer card detail authorize info

        /// <summary>
        /// Gets all record of customer card detail authorize infos 
        /// </summary>
        /// <param name="customerId">Customer identifier</param>
        /// <returns>Customer card detail authorize infos</returns>
        public virtual async Task<List<CustomerCardDetailAuthorizeInfo>> GetCustomerCardDetailAuthorizeInfosByCustomerId(int customerId)
        {
            var key = _cacheManager.PrepareKeyForDefaultCache(AuthorizeNetConstants.CustomerCardDetailAuthorizeInfoByCustomerIdKey, customerId);

            return await _cacheManager.GetAsync(key, async () =>
            {
                var query = from auth in _customerCardDetailAuthorizeInfoRepository.Table
                            where auth.CustomerId == customerId
                            select auth;

                return await query.ToListAsync();
            });
        }

        /// <summary>
        /// Gets all record of customer card detail authorize info
        /// </summary>
        /// <param name="cardDetailId">Card detail identifier</param>
        /// <returns>Customer card detail authorize infos</returns>
        public virtual async Task<List<CustomerCardDetailAuthorizeInfo>> GetCustomerCardDetailAuthorizeInfosByCardDetailId(int cardDetailId)
        {
            var authorizeInfo = from auth in _customerCardDetailAuthorizeInfoRepository.Table
                                where auth.CustomerCardDetailId == cardDetailId
                                select auth;

            return await authorizeInfo.ToListAsync();
        }

        /// <summary>
        /// Gets a customer card detail authorize info
        /// </summary>
        /// <param name="customerProfileId">Customer profile identifier</param>
        /// <param name="paymentProfileId">Payment profile identifier</param>
        /// <returns>Customer card detail authorize info</returns>
        public virtual async Task<CustomerCardDetailAuthorizeInfo> GetCustomerCardDetailAuthorizeInfoByCIM(string customerProfileId, string paymentProfileId)
        {
            var authorizeInfo = from auth in _customerCardDetailAuthorizeInfoRepository.Table
                                where auth.CIMPaymentProfileId == paymentProfileId && auth.CIMProfileId == customerProfileId
                                select auth;

            return await authorizeInfo.FirstOrDefaultAsync();
        }

        /// <summary>
        /// Inserts a customer card detail authorize info
        /// </summary>
        /// <param name="customerCardDetailAuthorizeInfo">Customer card detail authorize info</param>
        public virtual async Task InsertCustomerCardDetailAuthorizeInfo(CustomerCardDetailAuthorizeInfo customerCardDetailAuthorizeInfo)
        {
            if (customerCardDetailAuthorizeInfo == null)
                throw new ArgumentNullException(nameof(customerCardDetailAuthorizeInfo));

            await _customerCardDetailAuthorizeInfoRepository.InsertAsync(customerCardDetailAuthorizeInfo);
        }

        /// <summary>
        /// Updates the customer card detail authorize info
        /// </summary>
        /// <param name="customerCardDetailAuthorizeInfo">Customer card detail authorize info</param>
        public virtual async Task UpdateCustomerCardDetailAuthorizeInfo(CustomerCardDetailAuthorizeInfo customerCardDetailAuthorizeInfo)
        {
            if (customerCardDetailAuthorizeInfo == null)
                throw new ArgumentNullException(nameof(customerCardDetailAuthorizeInfo));

            await _customerCardDetailAuthorizeInfoRepository.UpdateAsync(customerCardDetailAuthorizeInfo);
        }

        #endregion

        #region Customer authorize transcations

        /// <summary>
        /// Get card in use transaction detail
        /// </summary>
        /// <param name="maskedCreditCardNumber">Masked credit card to get detail</param>
        /// <param name="cardType">Card type</param>
        /// <param name="cardName">Card holder name</param>
        /// <param name="cardExpirationMonth">Expiration month</param>
        /// <param name="cardExpirationYear">Expiration year</param>
        /// <returns></returns>
        public virtual async Task<CustomerAuthorizeTranscation> GetCardInUseTransaction(string maskedCreditCardNumber,
            string cardType, string cardName, string cardExpirationMonth, string cardExpirationYear)
        {
            var query = from tran in _customerAuthorizeTranscationRepository.Table
                        join cdetail in _customerCardDetailRepository.Table on tran.CustomerCardDetailId equals cdetail.Id
                        where tran.TransactionStatusId == (int)AuthorizeTransactionStatus.Processing
                        && cdetail.MaskedCreditCardNumber == maskedCreditCardNumber
                        && cdetail.CardType == cardType
                        && cdetail.CardName == cardName
                        && cdetail.CardExpirationMonth == cardExpirationMonth
                        && cdetail.CardExpirationYear == cardExpirationYear
                        select tran;
            return await query.FirstOrDefaultAsync();
        }

        /// <summary>
        /// Gets all card transaction expire details
        /// </summary>
        /// <param name="pageIndex">Page index</param>
        /// <param name="pageSize">Page size</param>
        /// <param name="caseNumber">Case number all if null</param>
        /// <param name="transactionTypeId">Transaction type all if null</param>
        /// <param name="authorizedAmount">Authorized amount all if null</param>
        /// <param name="createdFromUtc">Created date from (UTC); null to load all records</param>
        /// <param name="createdToUtc">Created date to (UTC); null to load all records</param>
        /// <param name="customerId">Customer Identifier</param>
        /// <param name="customerName">Customer name</param>
        /// <param name="transactionStatusId">Transaction type all if null</param>
        /// <returns>Card authorize transaction details</returns>
        public virtual async Task<IPagedList<CustomerAuthorizeTranscation>> GetAllCustomerAuthorizeTransactionsWithSP(int pageIndex = 0, int pageSize = int.MaxValue,
            string caseNumber = null, int? transactionTypeId = null, decimal? authorizedAmount = null, DateTime? createdFromUtc = null,
            DateTime? createdToUtc = null, int customerId = 0, string customerName = "", int? transactionStatusId = null)
        {
            var pTotalRecords = _dataProvider.GetOutputInt32Parameter("TotalRecords");

            LinqToDB.Data.DataParameter[] parameters = {
                _dataProvider.CreateParameter("CustomerId", customerId, LinqToDB.DataType.Int32),
                _dataProvider.CreateParameter("CustomerName", string.IsNullOrEmpty(customerName) ? "" : customerName, LinqToDB.DataType.NVarChar),
                _dataProvider.CreateParameter("CaseNumber", string.IsNullOrEmpty(caseNumber) ? "" : caseNumber, LinqToDB.DataType.NVarChar),
                _dataProvider.CreateParameter("TransactionStatusId", transactionStatusId.HasValue ? transactionStatusId.Value : 0, LinqToDB.DataType.Int32),
                _dataProvider.CreateParameter("TransactionTypeId", transactionTypeId.HasValue ? transactionTypeId.Value : 0, LinqToDB.DataType.Int32),
                _dataProvider.CreateParameter("AuthorizedAmount", authorizedAmount.HasValue ? authorizedAmount.Value : 0, LinqToDB.DataType.Decimal),
                _dataProvider.CreateParameter("CreatedFromUtc", createdFromUtc, LinqToDB.DataType.DateTime),
                _dataProvider.CreateParameter("CreatedToUtc", createdToUtc, LinqToDB.DataType.DateTime),
                _dataProvider.CreateParameter("PageIndex", pageIndex, LinqToDB.DataType.Int32),
                _dataProvider.CreateParameter("PageSize", pageSize, LinqToDB.DataType.Int32),
                pTotalRecords
            };
            var transactions = await _dataProvider.QueryProcAsync<CustomerAuthorizeTranscation>("GetCustomerAuthorizeTransaction", parameters);

            var totalRecords = pTotalRecords.Value != DBNull.Value ? Convert.ToInt32(pTotalRecords.Value) : 0;
            return new PagedList<CustomerAuthorizeTranscation>(transactions, pageIndex, pageSize, totalRecords);
        }

        /// <summary>
        /// Get customer authoriza transactions by customer card detail identifier
        /// </summary>
        /// <param name="caseDetailId">Case detail identifier</param>
        /// <param name="cardDetailId">Customer card detail identifier</param>
        /// <param name="transactionStatusId">transaction status identifier</param>
        /// <param name="validDaysZero">Show only those whose valid days are zero</param>
        /// <param name="overrideActive">
        /// null - return all
        /// true - load only "Active" data
        /// false - load only "in-active" data
        /// </param>
        /// <returns></returns>
        public virtual async Task<List<CustomerAuthorizeTranscation>> GetAllCustomerAuthorizeTransactions(int caseDetailId = 0,
            int cardDetailId = 0, int transactionStatusId = 0, bool validDaysZero = false, bool? overrideActive = null)
        {
            var query = _customerAuthorizeTranscationRepository.Table;
            if (cardDetailId > 0)
            {
                query = from cat in query
                         join ccdp in _caseDetailCreditCardPaymentRepository.Table on cat.TransactionGuid equals ccdp.CreditCardPaymentGuid
                         where ccdp.CaseDetailId == caseDetailId
                         select cat;
                query = query.Distinct();
            }
            if (cardDetailId > 0)
                query = query.Where(card => card.CustomerCardDetailId == cardDetailId);
            if (transactionStatusId > 0)
                query = query.Where(card => card.TransactionStatusId == transactionStatusId);
            if (validDaysZero)
                query = query.Where(card => card.ValidDays == 0);
            if (overrideActive.HasValue)
                query = query.Where(card => card.Active == overrideActive.Value);

            query = query.OrderBy(x => x.Id);

            return await query.ToListAsync();
        }

        /// <summary>
        /// Gets a customer authorize transcation
        /// </summary>
        /// <param name="customerAuthorizeTranscationId">Customer authorize transcation identifier</param>
        /// <returns>Customer authorize transcation</returns>
        public virtual async Task<CustomerAuthorizeTranscation> GetCustomerAuthorizeTranscationById(int customerAuthorizeTranscationId)
        {
            return await _customerAuthorizeTranscationRepository.GetByIdAsync(customerAuthorizeTranscationId, cache => default);
        }

        /// <summary>
        /// Gets a customer authorize transcation
        /// </summary>
        /// <param name="authorizationTransactionCode">Authorize transcation code</param>
        /// <param name="captureTransactionId">Capture transcation identifier</param>
        /// <returns>Customer authorize transcation</returns>
        public virtual async Task<CustomerAuthorizeTranscation> GetCustomerAuthorizeTranscation(string authorizationTransactionCode = null, string captureTransactionId = null)
        {
            if (string.IsNullOrEmpty(authorizationTransactionCode) && string.IsNullOrEmpty(captureTransactionId))
                return null;

            var query = _customerAuthorizeTranscationRepository.Table;

            if (!string.IsNullOrEmpty(authorizationTransactionCode))
                query = query.Where(card => card.AuthorizationTransactionCode == authorizationTransactionCode);

            if (!string.IsNullOrEmpty(captureTransactionId))
                query = query.Where(card => card.CaptureTransactionId == captureTransactionId);

            return await query.FirstOrDefaultAsync();
        }

        /// <summary>
        /// Gets a processing customer authorize transcation using card detail id
        /// </summary>
        /// <param name="cardDetailId">Customer card detail identifier</param>
        /// <returns>Customer authorize transcation</returns>
        public virtual async Task<CustomerAuthorizeTranscation> GetProcessingCustomerAuthorizeTranscationByCardDetailId(int cardDetailId)
        {
            var query = from cat in _customerAuthorizeTranscationRepository.Table
                        where cat.CustomerCardDetailId == cardDetailId && cat.TransactionStatusId == (int)AuthorizeTransactionStatus.Processing
                        && cat.Active
                        select cat;
            return await query.FirstOrDefaultAsync();
        }

        /// <summary>
        /// Get customer latest authorized transaction by guid
        /// </summary>
        /// <param name="transactionGuid">Transaction guid</param>
        /// <returns></returns>
        public virtual async Task<CustomerAuthorizeTranscation> GetCustomerAuthorizeTranscationByGuid(Guid transactionGuid)
        {
            var query = from cat in _customerAuthorizeTranscationRepository.Table
                        where cat.TransactionGuid == transactionGuid
                        select cat;

            return await query.FirstOrDefaultAsync();
        }

        /// <summary>
        /// Inserts a customer authorize transcation
        /// </summary>
        /// <param name="customerAuthorizeTranscation">Customer authorize transcation</param>
        public virtual async Task InsertCustomerAuthorizeTranscation(CustomerAuthorizeTranscation customerAuthorizeTranscation)
        {
            if (customerAuthorizeTranscation == null)
                throw new ArgumentNullException(nameof(customerAuthorizeTranscation));

            customerAuthorizeTranscation.CreatedOnUtc = DateTime.UtcNow;
            customerAuthorizeTranscation.UpdatedOnUtc = DateTime.UtcNow;
            await _customerAuthorizeTranscationRepository.InsertAsync(customerAuthorizeTranscation);
        }

        /// <summary>
        /// Updates the customer authorize transcation
        /// </summary>
        /// <param name="customerAuthorizeTranscation">Customer authorize transcation</param>
        public virtual async Task UpdateCustomerAuthorizeTranscation(CustomerAuthorizeTranscation customerAuthorizeTranscation)
        {
            if (customerAuthorizeTranscation == null)
                throw new ArgumentNullException(nameof(customerAuthorizeTranscation));

            customerAuthorizeTranscation.UpdatedOnUtc = DateTime.UtcNow;
            await _customerAuthorizeTranscationRepository.UpdateAsync(customerAuthorizeTranscation);
        }

        /// <summary>
        /// Deletes a customer authorize transcation
        /// </summary>
        /// <param name="customerAuthorizeTranscation">Customer authorize transcation</param>
        public virtual async Task DeleteCustomerAuthorizeTranscation(CustomerAuthorizeTranscation customerAuthorizeTranscation)
        {
            if (customerAuthorizeTranscation == null)
                throw new ArgumentNullException(nameof(customerAuthorizeTranscation));

            await _customerAuthorizeTranscationRepository.DeleteAsync(customerAuthorizeTranscation);
        }

        #endregion

        #region Card transaction expire details

        /// <summary>
        /// Gets all card transaction expire details
        /// </summary>
        /// <param name="name">Card name</param>
        /// <param name="active">Show all if not null, 0 for all unactive, 1 for all active</param>
        /// <param name="sequenceNumber">Card sequence number</param>
        /// <param name="pageIndex">Page index</param>
        /// <param name="pageSize">Page size</param>
        /// <returns>Card transaction expire details</returns>
        public virtual async Task<IPagedList<CardTransactionExpireDetail>> GetAllCardTransactionExpireDetails(string name = null, bool? active = null,
            string sequenceNumber = null, int pageIndex = 0, int pageSize = int.MaxValue)
        {
            var key = _cacheManager.PrepareKeyForDefaultCache(AuthorizeNetConstants.CardTransactionExpireDetailAllKey, name,
                active, sequenceNumber, pageIndex, pageSize);

            return await _cacheManager.GetAsync(key, async () =>
            {
                var query = _cardTransactionExpireDetailRepository.Table;
                query = query.Where(card => !card.Deleted);

                if (!string.IsNullOrEmpty(name))
                    query = query.Where(card => card.CardName.Contains(name));

                if (active.HasValue)
                    query = query.Where(card => card.Active == active.Value);

                if (!string.IsNullOrEmpty(sequenceNumber))
                {
                    query = from c in query
                            join s in _cardSequenceRepository.Table on c.Id equals s.CardTransactionExpireDetailId
                            where !s.Deleted && s.SequenceNumber.Contains(sequenceNumber)
                            select c;
                }

                query = query.Distinct().OrderBy(c => c.CardName);

                return await query.ToPagedListAsync(pageIndex, pageSize);
            });
        }

        /// <summary>
        /// Gets a card transaction expire details using card number
        /// </summary>
        /// <param name="cardTypeId">Card type enumration value</param>
        /// <param name="cardNumber">Use only first 6 digits to verify the sequence</param>
        /// <returns>Card transaction expire details</returns>
        public virtual async Task<CardTransactionExpireDetail> GetCardSequenceByCardNumber(int cardTypeId, string cardNumber)
        {
            if (!string.IsNullOrEmpty(cardNumber) && cardNumber.Length > 6)
                cardNumber = cardNumber.Substring(0, 6);

            var key = _cacheManager.PrepareKeyForDefaultCache(AuthorizeNetConstants.CardTransactionExpireDetailBySequenceKey, cardTypeId, cardNumber);
            var cardExpireDetail = await _cacheManager.GetAsync(key, async () =>
            {
                var obj = from s in _cardSequenceRepository.Table
                          join c in _cardTransactionExpireDetailRepository.Table on s.CardTransactionExpireDetailId equals c.Id
                          where !s.Deleted && !c.Deleted && s.SequenceNumber.StartsWith(cardNumber) //&& c.CardTypeId == cardTypeId
                          select c;

                return await obj.FirstOrDefaultAsync();
            });

            // loads default detail if not found by sequence
            if (cardExpireDetail == null)
                cardExpireDetail = await GetDefaultCardTransactionExpireDetail();

            return cardExpireDetail;
        }

        /// <summary>
        /// Gets card transaction expire details by name
        /// </summary>
        /// <returns>Card transaction expire details</returns>
        public virtual async Task<CardTransactionExpireDetail> GetCardTransactionExpireDetailByName(string name)
        {
            var key = _cacheManager.PrepareKeyForDefaultCache(AuthorizeNetConstants.CardTransactionExpireDetailByNameKey, name);
            return await _cacheManager.GetAsync(key, async () =>
            {
                var obj = from c in _cardTransactionExpireDetailRepository.Table
                          where !c.Deleted && c.CardName == name
                          select c;

                return await obj.FirstOrDefaultAsync();
            });
        }

        /// <summary>
        /// Gets default card transaction expire details
        /// </summary>
        /// <returns>Card transaction expire details</returns>
        public virtual async Task<CardTransactionExpireDetail> GetDefaultCardTransactionExpireDetail()
        {
            var key = _cacheManager.PrepareKeyForDefaultCache(AuthorizeNetConstants.CardTransactionExpireDetailIsDefaultKey);
            return await _cacheManager.GetAsync(key, async () =>
            {
                var obj = from c in _cardTransactionExpireDetailRepository.Table
                          where c.Active && c.IsDefault && !c.Deleted
                          select c;

                return await obj.FirstOrDefaultAsync();
            });
        }

        /// <summary>
        /// Gets a card transaction expire detail
        /// </summary>
        /// <param name="cardTransactionExpireDetailId">Card transaction expire detail identifier</param>
        /// <returns>Card transaction expire detail</returns>
        public virtual async Task<CardTransactionExpireDetail> GetCardTransactionExpireDetailById(int cardTransactionExpireDetailId)
        {
            var obj = await _cardTransactionExpireDetailRepository.GetByIdAsync(cardTransactionExpireDetailId, cache => default);
            return obj is { Deleted: false } ? obj : null;
        }

        /// <summary>
        /// Inserts a card transaction expire detail
        /// </summary>
        /// <param name="cardTransactionExpireDetail">Card transaction expire detail</param>
        public virtual async Task InsertCardTransactionExpireDetail(CardTransactionExpireDetail cardTransactionExpireDetail)
        {
            if (cardTransactionExpireDetail == null)
                throw new ArgumentNullException(nameof(cardTransactionExpireDetail));

            cardTransactionExpireDetail.CreatedBy = (await _workContext.GetCurrentCustomerAsync()).Id;
            cardTransactionExpireDetail.CreatedOnUtc = DateTime.UtcNow;
            cardTransactionExpireDetail.UpdatedOnUtc = DateTime.UtcNow;
            await _cardTransactionExpireDetailRepository.InsertAsync(cardTransactionExpireDetail);
        }

        /// <summary>
        /// Updates the card transaction expire detail
        /// </summary>
        /// <param name="cardTransactionExpireDetail">Card transaction expire detail</param>
        public virtual async Task UpdateCardTransactionExpireDetail(CardTransactionExpireDetail cardTransactionExpireDetail)
        {
            if (cardTransactionExpireDetail == null)
                throw new ArgumentNullException(nameof(cardTransactionExpireDetail));

            cardTransactionExpireDetail.UpdatedOnUtc = DateTime.UtcNow;
            await _cardTransactionExpireDetailRepository.UpdateAsync(cardTransactionExpireDetail);
        }

        /// <summary>
        /// Deletes a card transaction expire detail
        /// </summary>
        /// <param name="cardTransactionExpireDetail">Card transaction expire detail</param>
        public virtual async Task DeleteCardTransactionExpireDetail(CardTransactionExpireDetail cardTransactionExpireDetail)
        {
            if (cardTransactionExpireDetail == null)
                throw new ArgumentNullException(nameof(cardTransactionExpireDetail));

            await _cardTransactionExpireDetailRepository.DeleteAsync(cardTransactionExpireDetail);
        }

        #endregion

        #region Card sequence

        /// <summary>
        /// Gets card sequences
        /// </summary>
        /// <param name="cardTransactionExpireId">Show all for Card Transaction Expire Detail Identifier</param>
        /// <param name="pageIndex">Page index</param>
        /// <param name="pageSize">Page size</param>
        /// <returns>Card sequence numbers</returns>
        public virtual async Task<IPagedList<CardSequence>> GetCardSequenceByCardTransactionExpireId(int cardTransactionExpireId, int pageIndex = 0,
            int pageSize = int.MaxValue)
        {
            var key = _cacheManager.PrepareKeyForDefaultCache(AuthorizeNetConstants.CardSequenceAllKey, cardTransactionExpireId,
                pageIndex, pageSize);

            return await _cacheManager.GetAsync(key, async () =>
            {
                var query = from card in _cardSequenceRepository.Table
                            where !card.Deleted && card.CardTransactionExpireDetailId == cardTransactionExpireId
                            select card;

                query = query.OrderBy(point => point.SequenceNumber);
                return await query.ToPagedListAsync(pageIndex, pageSize);
            });
        }

        /// <summary>
        /// Gets a card sequence
        /// </summary>
        /// <param name="cardSequenceId">Card sequence identifier</param>
        /// <returns>Card sequence</returns>
        public virtual async Task<CardSequence> GetCardSequenceById(int cardSequenceId)
        {
            var obj = await _cardSequenceRepository.GetByIdAsync(cardSequenceId, cache => default);
            return obj is { Deleted: false } ? obj : null;
        }

        /// <summary>
        /// Gets a card sequence detail using number
        /// </summary>
        /// <param name="number">Sequence number </param>
        /// <returns>Card sequence</returns>
        public virtual async Task<CardSequence> GetCardSequenceByNumber(string number)
        {
            var key = _cacheManager.PrepareKeyForDefaultCache(AuthorizeNetConstants.CardSequenceByNumberKey, number);
            return await _cacheManager.GetAsync(key, async () =>
            {
                var query = from s in _cardSequenceRepository.Table
                            join c in _cardTransactionExpireDetailRepository.Table on s.CardTransactionExpireDetailId equals c.Id
                            where !s.Deleted && !c.Deleted && s.SequenceNumber == number
                            select s;

                return await query.FirstOrDefaultAsync();
            });
        }

        /// <summary>
        /// Inserts a card sequences
        /// </summary>
        /// <param name="cardSequence">Card sequences</param>
        public virtual async Task InsertCardSequence(CardSequence cardSequence)
        {
            if (cardSequence == null)
                throw new ArgumentNullException(nameof(cardSequence));

            await _cardSequenceRepository.InsertAsync(cardSequence);
        }

        /// <summary>
        /// Updates the card sequences
        /// </summary>
        /// <param name="cardSequence">Card sequences</param>
        public virtual async Task UpdateCardSequence(CardSequence cardSequence)
        {
            if (cardSequence == null)
                throw new ArgumentNullException(nameof(cardSequence));

            await _cardSequenceRepository.UpdateAsync(cardSequence);
        }

        /// <summary>
        /// Deletes a card sequences
        /// </summary>
        /// <param name="cardSequence">Card transaction expire detail</param>
        public virtual async Task DeleteCardSequence(CardSequence cardSequence)
        {
            if (cardSequence == null)
                throw new ArgumentNullException(nameof(cardSequence));

            await _cardSequenceRepository.DeleteAsync(cardSequence);
        }

        #endregion
    }
}