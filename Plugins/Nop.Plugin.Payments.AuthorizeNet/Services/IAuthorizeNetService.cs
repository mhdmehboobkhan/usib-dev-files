using Nop.Core;
using Nop.Plugin.Payments.AuthorizeNet.Domain;

namespace Nop.Plugin.Payments.AuthorizeNet.Services
{
    /// <summary>
    /// Authorize net service interface
    /// </summary>
    public partial interface IAuthorizeNetService
    {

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
        Task<IPagedList<AuthorizeNetMerchantAccount>> GetAllAuthorizeNetMerchantAccounts(int storeId = 0, int pageIndex = 0, int pageSize = int.MaxValue,
            string loginId = null, bool? active = null);

        /// <summary>
        /// Gets a authorize net merchant account
        /// </summary>
        /// <param name="loginId">Login identifier</param>
        /// <returns>Authorize net merchant account</returns>
        Task<AuthorizeNetMerchantAccount> GetAuthorizeNetMerchantAccountByLoginId(string loginId);

        /// <summary>
        /// Gets a authorize net merchant account
        /// </summary>
        /// <param name="authorizeNetMerchantAccountId">Authorize net merchant account identifier</param>
        /// <returns>Authorize net merchant account</returns>
        Task<AuthorizeNetMerchantAccount> GetAuthorizeNetMerchantAccountById(int authorizeNetMerchantAccountId);

        /// <summary>
        /// Inserts a authorize net merchant account
        /// </summary>
        /// <param name="authorizeNetMerchantAccount">Authorize net merchant account</param>
        Task InsertAuthorizeNetMerchantAccount(AuthorizeNetMerchantAccount authorizeNetMerchantAccount);

        /// <summary>
        /// Updates the authorize net merchant account
        /// </summary>
        /// <param name="authorizeNetMerchantAccount">Authorize net merchant account</param>
        Task UpdateAuthorizeNetMerchantAccount(AuthorizeNetMerchantAccount authorizeNetMerchantAccount);

        /// <summary>
        /// Deletes a authorize net merchant account
        /// </summary>
        /// <param name="authorizeNetMerchantAccount">Authorize net merchant account</param>
        Task DeleteAuthorizeNetMerchantAccount(AuthorizeNetMerchantAccount authorizeNetMerchantAccount);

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
        Task<IPagedList<CustomerCardDetail>> GetAllCustomerCardDetails(int storeId = 0,
            int customerId = 0, bool showWithoutExpireDetailOnly = false, bool showOnlyAvailable = false,
            int pageIndex = 0, int pageSize = int.MaxValue);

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
        Task<IPagedList<CustomerCardDetailWithTransaction>> GetCustomerCardDetailsWithTransactionDetail(int storeId = 0, int customerId = 0,
            int[] cardStatusIds = null, string applicantFirstName = "", string applicantLastName = "", string applicantEmail = "",
            bool leaveDaysLeft = false, int daysLeft = 0, int pageIndex = 0, int pageSize = int.MaxValue);

        ///// <summary>
        ///// Gets all customer card details for which need to send expire email
        ///// </summary>
        ///// <returns>Customer card details</returns>
        //IList<CustomerCardDetail> GetAllExpireCustomerCardDetails();

        /// <summary>
        /// Gets a customer card detail
        /// </summary>
        /// <param name="customerCardDetailId">Customer card detail identifier</param>
        /// <returns>Customer card detail</returns>
        Task<CustomerCardDetail> GetCustomerCardDetailById(int customerCardDetailId);

        /// <summary>
        /// Gets a customer card detail
        /// </summary>
        /// <param name="customerId">Customer identifier</param>
        /// <returns>Customer card detail</returns>
        Task<CustomerCardDetail> GetCustomerCardDetailByCustomerId(int customerId);

        /// <summary>
        /// Inserts a customer card detail
        /// </summary>
        /// <param name="customerCardDetail">Customer card detail</param>
        Task InsertCustomerCardDetail(CustomerCardDetail customerCardDetail);

        /// <summary>
        /// Updates a customer card detail
        /// </summary>
        /// <param name="customerCardDetail">Customer card detail</param>
        Task UpdateCustomerCardDetail(CustomerCardDetail customerCardDetail);

        /// <summary>
        /// Deletes a customer card detail
        /// </summary>
        /// <param name="customerCardDetail">Customer card detail</param>
        Task DeleteCustomerCardDetail(CustomerCardDetail customerCardDetail);

        #endregion

        #region Customer card detail authorize info

        /// <summary>
        /// Gets all record of customer card detail authorize infos 
        /// </summary>
        /// <param name="customerId">Customer identifier</param>
        /// <returns>Customer card detail authorize infos</returns>
        Task<List<CustomerCardDetailAuthorizeInfo>> GetCustomerCardDetailAuthorizeInfosByCustomerId(int customerId);

        /// <summary>
        /// Gets all record of customer card detail authorize info
        /// </summary>
        /// <param name="cardDetailId">Card detail identifier</param>
        /// <returns>Customer card detail authorize infos</returns>
        Task<List<CustomerCardDetailAuthorizeInfo>> GetCustomerCardDetailAuthorizeInfosByCardDetailId(int cardDetailId);

        /// <summary>
        /// Gets a customer card detail authorize info
        /// </summary>
        /// <param name="customerProfileId">Customer profile identifier</param>
        /// <param name="paymentProfileId">Payment profile identifier</param>
        /// <returns>Customer card detail authorize info</returns>
        Task<CustomerCardDetailAuthorizeInfo> GetCustomerCardDetailAuthorizeInfoByCIM(string customerProfileId, string paymentProfileId);

        /// <summary>
        /// Inserts a customer card detail authorize info
        /// </summary>
        /// <param name="customerCardDetailAuthorizeInfo">Customer card detail authorize info</param>
        Task InsertCustomerCardDetailAuthorizeInfo(CustomerCardDetailAuthorizeInfo customerCardDetailAuthorizeInfo);

        /// <summary>
        /// Updates the customer card detail authorize info
        /// </summary>
        /// <param name="customerCardDetailAuthorizeInfo">Customer card detail authorize info</param>
        Task UpdateCustomerCardDetailAuthorizeInfo(CustomerCardDetailAuthorizeInfo customerCardDetailAuthorizeInfo);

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
        Task<CustomerAuthorizeTranscation> GetCardInUseTransaction(string maskedCreditCardNumber,
            string cardType, string cardName, string cardExpirationMonth, string cardExpirationYear);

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
        Task<IPagedList<CustomerAuthorizeTranscation>> GetAllCustomerAuthorizeTransactionsWithSP(int pageIndex = 0, int pageSize = int.MaxValue,
            string caseNumber = null, int? transactionTypeId = null, decimal? authorizedAmount = null, DateTime? createdFromUtc = null,
            DateTime? createdToUtc = null, int customerId = 0, string customerName = "", int? transactionStatusId = null);

        /// <summary>
        /// Get customer authorized transactions by customer card detail identifier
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
        Task<List<CustomerAuthorizeTranscation>> GetAllCustomerAuthorizeTransactions(int caseDetailId = 0,
            int cardDetailId = 0, int transactionStatusId = 0, bool validDaysZero = false, bool? overrideActive = null);

        /// <summary>
        /// Gets a customer authorize transcation
        /// </summary>
        /// <param name="customerAuthorizeTranscationId">Customer authorize transcation identifier</param>
        /// <returns>Customer authorize transcation</returns>
        Task<CustomerAuthorizeTranscation> GetCustomerAuthorizeTranscationById(int customerAuthorizeTranscationId);

        /// <summary>
        /// Gets a customer authorize transcation
        /// </summary>
        /// <param name="authorizationTransactionCode">Authorize transcation code</param>
        /// <param name="captureTransactionId">Capture transcation identifier</param>
        /// <returns>Customer authorize transcation</returns>
        Task<CustomerAuthorizeTranscation> GetCustomerAuthorizeTranscation(string authorizationTransactionCode = null, string captureTransactionId = null);

        /// <summary>
        /// Gets a processing customer authorize transcation using card detail id
        /// </summary>
        /// <param name="cardDetailId">Customer card detail identifier</param>
        /// <returns>Customer authorize transcation</returns>
        Task<CustomerAuthorizeTranscation> GetProcessingCustomerAuthorizeTranscationByCardDetailId(int cardDetailId);

        /// <summary>
        /// Get customer latest authorized transaction by guid
        /// </summary>
        /// <param name="transactionGuid">Transaction guid</param>
        /// <returns></returns>
        Task<CustomerAuthorizeTranscation> GetCustomerAuthorizeTranscationByGuid(Guid transactionGuid);

        /// <summary>
        /// Inserts a customer authorize transcation
        /// </summary>
        /// <param name="customerAuthorizeTranscation">Customer authorize transcation</param>
        Task InsertCustomerAuthorizeTranscation(CustomerAuthorizeTranscation customerAuthorizeTranscation);

        /// <summary>
        /// Updates the customer authorize transcation
        /// </summary>
        /// <param name="customerAuthorizeTranscation">Customer authorize transcation</param>
        Task UpdateCustomerAuthorizeTranscation(CustomerAuthorizeTranscation customerAuthorizeTranscation);

        /// <summary>
        /// Deletes a customer authorize transcation
        /// </summary>
        /// <param name="customerAuthorizeTranscation">Customer authorize transcation</param>
        Task DeleteCustomerAuthorizeTranscation(CustomerAuthorizeTranscation customerAuthorizeTranscation);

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
        Task<IPagedList<CardTransactionExpireDetail>> GetAllCardTransactionExpireDetails(string name = null, bool? active = null, 
            string sequenceNumber = null, int pageIndex = 0, int pageSize = int.MaxValue);

        /// <summary>
        /// Gets a card transaction expire details using card number
        /// </summary>
        /// <param name="cardTypeId">Card type enumration value</param>
        /// <param name="cardNumber">Use only first 6 digits to verify the sequence</param>
        /// <returns>Card transaction expire details</returns>
        Task<CardTransactionExpireDetail> GetCardSequenceByCardNumber(int cardTypeId, string cardNumber);

        /// <summary>
        /// Gets card transaction expire details by name
        /// </summary>
        /// <returns>Card transaction expire details</returns>
        Task<CardTransactionExpireDetail> GetCardTransactionExpireDetailByName(string name);

        /// <summary>
        /// Gets default card transaction expire details
        /// </summary>
        /// <returns>Card transaction expire details</returns>
        Task<CardTransactionExpireDetail> GetDefaultCardTransactionExpireDetail();

        /// <summary>
        /// Gets a card transaction expire detail
        /// </summary>
        /// <param name="cardTransactionExpireDetailId">Card transaction expire detail identifier</param>
        /// <returns>Card transaction expire detail</returns>
        Task<CardTransactionExpireDetail> GetCardTransactionExpireDetailById(int cardTransactionExpireDetailId);

        /// <summary>
        /// Inserts a card transaction expire detail
        /// </summary>
        /// <param name="cardTransactionExpireDetail">Card transaction expire detail</param>
        Task InsertCardTransactionExpireDetail(CardTransactionExpireDetail cardTransactionExpireDetail);

        /// <summary>
        /// Updates the card transaction expire detail
        /// </summary>
        /// <param name="cardTransactionExpireDetail">Card transaction expire detail</param>
        Task UpdateCardTransactionExpireDetail(CardTransactionExpireDetail cardTransactionExpireDetail);

        /// <summary>
        /// Deletes a card transaction expire detail
        /// </summary>
        /// <param name="cardTransactionExpireDetail">Card transaction expire detail</param>
        Task DeleteCardTransactionExpireDetail(CardTransactionExpireDetail cardTransactionExpireDetail);

        #endregion

        #region Card sequence

        /// <summary>
        /// Gets card sequences
        /// </summary>
        /// <param name="cardTransactionExpireId">Show all for Card Transaction Expire Detail Identifier</param>
        /// <param name="pageIndex">Page index</param>
        /// <param name="pageSize">Page size</param>
        /// <returns>Card sequence numbers</returns>
        Task<IPagedList<CardSequence>> GetCardSequenceByCardTransactionExpireId(int cardTransactionExpireId, int pageIndex = 0,
            int pageSize = int.MaxValue);

        /// <summary>
        /// Gets a card sequence
        /// </summary>
        /// <param name="cardSequenceId">Card sequence identifier</param>
        /// <returns>Card sequence</returns>
        Task<CardSequence> GetCardSequenceById(int cardSequenceId);

        /// <summary>
        /// Gets a card sequence detail using number
        /// </summary>
        /// <param name="number">Sequence number </param>
        /// <returns>Card sequence</returns>
        Task<CardSequence> GetCardSequenceByNumber(string number);

        /// <summary>
        /// Inserts a card sequences
        /// </summary>
        /// <param name="cardSequence">Card sequences</param>
        Task InsertCardSequence(CardSequence cardSequence);

        /// <summary>
        /// Updates the card sequences
        /// </summary>
        /// <param name="cardSequence">Card sequences</param>
        Task UpdateCardSequence(CardSequence cardSequence);

        /// <summary>
        /// Deletes a card sequences
        /// </summary>
        /// <param name="cardSequence">Card transaction expire detail</param>
        Task DeleteCardSequence(CardSequence cardSequence);

        #endregion

    }
}