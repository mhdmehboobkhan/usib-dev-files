using Microsoft.AspNetCore.Http;
using Nop.Core;
using Nop.Core.Domain.Cases;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Messages;
using Nop.Core.Events;
using Nop.Plugin.Payments.AuthorizeNet.Domain;
using Nop.Services.Affiliates;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Orders;
using Nop.Services.Stores;
using Nop.Services.Vendors;
using System.Threading.Tasks;

namespace Nop.Plugin.Payments.AuthorizeNet.Services
{
    public class CustomWorkflowMessageService : WorkflowMessageService, ICustomWorkflowMessageService
    {
        #region Fields

        private readonly ICustomerService _customerService;
        private readonly ICustomMessageTokenProvider _customMessageTokenProvider;
        private readonly IStoreContext _storeContext;
        private readonly IWorkContext _workContext;

        #endregion

        #region Constructor

        public CustomWorkflowMessageService(IVendorService vendorService,
            IAddressService addressService,
            IOrderService orderService,
            IProductService productService,
            IStoreMappingService storeMappingService,
            IWorkContext workContext,
            ICustomMessageTokenProvider customMessageTokenProvider,
            CommonSettings commonSettings,
            EmailAccountSettings emailAccountSettings,
            IAffiliateService affiliateService,
            ICustomerService customerService,
            IEmailAccountService emailAccountService,
            IEventPublisher eventPublisher,
            ILanguageService languageService,
            ILocalizationService localizationService,
            IMessageTemplateService messageTemplateService,
            IMessageTokenProvider messageTokenProvider,
            IQueuedEmailService queuedEmailService,
            IStoreContext storeContext,
            IStoreService storeService,
            ITokenizer tokenizer,
            IHttpContextAccessor httpContextAccessor,
            MessagesSettings messagesSettings)
                : base(commonSettings,
                emailAccountSettings,
                addressService,
                affiliateService,
                customerService,
                emailAccountService,
                eventPublisher,
                languageService,
                localizationService,
                messageTemplateService,
                messageTokenProvider,
                orderService,
                productService,
                queuedEmailService,
                storeContext,
                storeService,
                tokenizer,
                messagesSettings)
        {
            _customerService = customerService;
            _customMessageTokenProvider = customMessageTokenProvider;
            _storeContext = storeContext;
            _workContext = workContext;
        }

        #endregion

        #region Methods

        /// <summary>
        /// Sends a message to customer whenver his payment near to expire
        /// </summary>
        /// <param name="customer">Customer instance</param>
        /// <param name="authorizeTranscation">Authorize transcation instance</param>
        /// <param name="caseDetail">Case detail instance</param>
        /// <param name="languageId">Message language identifier</param>
        /// <returns>Queued email identifier</returns>
        public virtual async Task<IList<int>> SendExpireAuthorizeNetTransactionMessage(Customer customer, CustomerAuthorizeTranscation authorizeTranscation,
            CaseDetail caseDetail, int languageId)
        {
            if (customer == null)
                throw new ArgumentNullException(nameof(customer));

            var store = await _storeContext.GetCurrentStoreAsync();
            languageId = await EnsureLanguageIsActiveAsync(languageId, store.Id);

            var messageTemplates = await GetActiveMessageTemplatesAsync(AuthorizeNetConstants.SendAuthorizeNetTransactionExpireAdminNotification, store.Id);
            if (!messageTemplates.Any())
                return new List<int>();

            //tokens
            var commonTokens = new List<Token>();
            await _messageTokenProvider.AddCustomerTokensAsync(commonTokens, customer);
            await _messageTokenProvider.AddCaseDetailTokens(commonTokens, caseDetail);

            return await messageTemplates.SelectAwait(async messageTemplate =>
            {
                //email account
                var emailAccount = await GetEmailAccountOfMessageTemplateAsync(messageTemplate, languageId);

                var tokens = new List<Token>(commonTokens);
                await _messageTokenProvider.AddStoreTokensAsync(tokens, store, emailAccount, languageId);
                await _customMessageTokenProvider.AddAuthorizeTransactionTokens(tokens, authorizeTranscation, caseDetail);

                //event notification
                await _eventPublisher.MessageTokensAddedAsync(messageTemplate, tokens);

                var (toEmail, toName) = await GetStoreOwnerNameAndEmailAsync(emailAccount);

                return await SendNotificationAsync(messageTemplate, emailAccount, languageId, tokens, toEmail, toName);
            }).ToListAsync();
        }

        /// <summary>
        /// Sends a message to customer whenver his payment near to expire
        /// </summary>
        /// <param name="customer">Customer instance</param>
        /// <param name="authorizeTranscation">Authorize transcation instance</param>
        /// <param name="caseDetail">Case detail instance</param>
        /// <param name="languageId">Message language identifier</param>
        /// <returns>Queued email identifier</returns>
        public virtual async Task<IList<int>> SendAuthorizeNetTransactionSuccessAdminMessage(Customer customer, CustomerAuthorizeTranscation authorizeTranscation,
            CaseDetail caseDetail, int languageId)
        {
            if (customer == null)
                throw new ArgumentNullException(nameof(customer));

            var store = await _storeContext.GetCurrentStoreAsync();
            languageId = await EnsureLanguageIsActiveAsync(languageId, store.Id);

            var messageTemplates = await GetActiveMessageTemplatesAsync(AuthorizeNetConstants.SendAuthorizeNetTransactionSuccessAdminNotification, store.Id);
            if (!messageTemplates.Any())
                return new List<int>();

            //tokens
            var commonTokens = new List<Token>();
            await _messageTokenProvider.AddCustomerTokensAsync(commonTokens, customer);
            await _messageTokenProvider.AddCaseDetailTokens(commonTokens, caseDetail);

            return await messageTemplates.SelectAwait(async messageTemplate =>
            {
                //email account
                var emailAccount = await GetEmailAccountOfMessageTemplateAsync(messageTemplate, languageId);

                var tokens = new List<Token>(commonTokens);
                await _messageTokenProvider.AddStoreTokensAsync(tokens, store, emailAccount, languageId);
                await _customMessageTokenProvider.AddAuthorizeTransactionTokens(tokens, authorizeTranscation, caseDetail);

                //event notification
                await _eventPublisher.MessageTokensAddedAsync(messageTemplate, tokens);

                var (toEmail, toName) = await GetStoreOwnerNameAndEmailAsync(emailAccount);

                return await SendNotificationAsync(messageTemplate, emailAccount, languageId, tokens, toEmail, toName);
            }).ToListAsync();
        }

        /// <summary>
        /// Sends a message to customer whenver his payment near to expire
        /// </summary>
        /// <param name="customer">Customer instance</param>
        /// <param name="authorizeTranscation">Authorize transcation instance</param>
        /// <param name="caseDetail">Case detail instance</param>
        /// <param name="languageId">Message language identifier</param>
        /// <returns>Queued email identifier</returns>
        public virtual async Task<IList<int>> SendAuthorizeNetTransactionWarningAdminMessage(Customer customer, CustomerAuthorizeTranscation authorizeTranscation,
            CaseDetail caseDetail, int languageId, int warningCount = 0)
        {
            if (customer == null)
                throw new ArgumentNullException(nameof(customer));

            var store = await _storeContext.GetCurrentStoreAsync();
            languageId = await EnsureLanguageIsActiveAsync(languageId, store.Id);

            var messageTemplates = await GetActiveMessageTemplatesAsync(AuthorizeNetConstants.SendAuthorizeNetTransactionFailureAdminNotification, store.Id);
            if (!messageTemplates.Any())
                return new List<int>();

            //tokens
            var commonTokens = new List<Token>();
            await _messageTokenProvider.AddCustomerTokensAsync(commonTokens, customer);
            await _messageTokenProvider.AddCaseDetailTokens(commonTokens, caseDetail);

            return await messageTemplates.SelectAwait(async messageTemplate =>
            {
                //email account
                var emailAccount = await GetEmailAccountOfMessageTemplateAsync(messageTemplate, languageId);

                var tokens = new List<Token>(commonTokens);
                await _messageTokenProvider.AddStoreTokensAsync(tokens, store, emailAccount, languageId);
                await _customMessageTokenProvider.AddAuthorizeTransactionTokens(tokens, authorizeTranscation, caseDetail);
                tokens.Add(new Token("EmailWarningCount", warningCount));

                //event notification
                await _eventPublisher.MessageTokensAddedAsync(messageTemplate, tokens);

                var (toEmail, toName) = await GetStoreOwnerNameAndEmailAsync(emailAccount);

                return await SendNotificationAsync(messageTemplate, emailAccount, languageId, tokens, toEmail, toName);
            }).ToListAsync();
        }

        /// <summary>
        /// Sends a message to authorized customer whenver his payment near to expire
        /// </summary>
        /// <param name="customer">Authorize customer instance</param>
        /// <param name="authorizeTranscation">Authorize transcation instance</param>
        /// <param name="caseDetail">Case detail instance</param>
        /// <param name="languageId">Message language identifier</param>
        /// <param name="ccEmails">CC emails</param>
        /// <returns>Queued email identifier</returns>
        public virtual async Task<IList<int>> SendAuthorizeNetTransactionFailureAuthorizedMessage(Customer customer, CustomerAuthorizeTranscation authorizeTranscation,
            CaseDetail caseDetail, int languageId, string messageTemplateName, string ccEmails = "")
        {
            if (customer == null)
                throw new ArgumentNullException(nameof(customer));

            var store = await _storeContext.GetCurrentStoreAsync();
            languageId = await EnsureLanguageIsActiveAsync(languageId, store.Id);

            var messageTemplates = await GetActiveMessageTemplatesAsync(messageTemplateName, store.Id);
            if (!messageTemplates.Any())
                return new List<int>();

            //tokens
            var commonTokens = new List<Token>();
            await _messageTokenProvider.AddCustomerTokensAsync(commonTokens, customer);
            await _messageTokenProvider.AddCaseDetailTokens(commonTokens, caseDetail);

            return await messageTemplates.SelectAwait(async messageTemplate =>
            {
                //email account
                var emailAccount = await GetEmailAccountOfMessageTemplateAsync(messageTemplate, languageId);

                var tokens = new List<Token>(commonTokens);
                await _messageTokenProvider.AddStoreTokensAsync(tokens, store, emailAccount, languageId);
                await _customMessageTokenProvider.AddAuthorizeTransactionTokens(tokens, authorizeTranscation, caseDetail);

                //event notification
                await _eventPublisher.MessageTokensAddedAsync(messageTemplate, tokens);

                var toEmail = customer.Email;
                var toName = await _customerService.GetCustomerFullNameAsync(customer);

                messageTemplate.BccEmailAddresses = ccEmails;
                return await SendNotificationAsync(messageTemplate, emailAccount, languageId, tokens, toEmail, toName);
            }).ToListAsync();
        }

        /// <summary>
        /// Sends a message to applicant customer whenver payment near to expire
        /// </summary>
        /// <param name="customer">Applicant customer instance</param>
        /// <param name="authorizeTranscation">Authorize transcation instance</param>
        /// <param name="caseDetail">Case detail instance</param>
        /// <param name="languageId">Message language identifier</param>
        /// <returns>Queued email identifier</returns>
        public virtual async Task<IList<int>> SendAuthorizeNetTransactionFailureApplicantMessage(Customer customer, CustomerAuthorizeTranscation authorizeTranscation,
            CaseDetail caseDetail, int languageId, string messageTemplateName, string ccEmails = "", int warningCount = 0)
        {
            if (customer == null)
                throw new ArgumentNullException(nameof(customer));

            var store = await _storeContext.GetCurrentStoreAsync();
            languageId = await EnsureLanguageIsActiveAsync(languageId, store.Id);

            var messageTemplates = await GetActiveMessageTemplatesAsync(messageTemplateName, store.Id);
            if (!messageTemplates.Any())
                return new List<int>();

            //tokens
            var commonTokens = new List<Token>();
            await _messageTokenProvider.AddCustomerTokensAsync(commonTokens, customer);
            await _messageTokenProvider.AddCaseDetailTokens(commonTokens, caseDetail);

            return await messageTemplates.SelectAwait(async messageTemplate =>
            {
                //email account
                var emailAccount = await GetEmailAccountOfMessageTemplateAsync(messageTemplate, languageId);

                var tokens = new List<Token>(commonTokens);
                await _messageTokenProvider.AddStoreTokensAsync(tokens, store, emailAccount, languageId);
                await _customMessageTokenProvider.AddAuthorizeTransactionTokens(tokens, authorizeTranscation, caseDetail);
                tokens.Add(new Token("EmailWarningCount", warningCount));

                //event notification
                await _eventPublisher.MessageTokensAddedAsync(messageTemplate, tokens);

                var toEmail = customer.Email;
                var toName = await _customerService.GetCustomerFullNameAsync(customer);

                messageTemplate.BccEmailAddresses = ccEmails;
                return await SendNotificationAsync(messageTemplate, emailAccount, languageId, tokens, toEmail, toName);
            }).ToListAsync();
        }

        /// <summary>
        /// Sends a message to customer whenver his payment near to expire
        /// </summary>
        /// <param name="customer">Customer instance</param>
        /// <param name="customerCardDetail">Customer card detail object</param>
        /// <param name="languageId">Message language identifier</param>
        /// <returns>Queued email identifier</returns>
        public virtual async Task<IList<int>> SendCustomerCardDetailAddMessage(Customer customer, CustomerCardDetail customerCardDetail, int languageId)
        {
            if (customer == null)
                throw new ArgumentNullException(nameof(customer));

            var store = await _storeContext.GetCurrentStoreAsync();
            languageId = await EnsureLanguageIsActiveAsync(languageId, store.Id);

            var messageTemplates = await GetActiveMessageTemplatesAsync(AuthorizeNetConstants.SendCustomerCardDetailAddNotification, store.Id);
            if (!messageTemplates.Any())
                return new List<int>();

            //tokens
            var commonTokens = new List<Token>();
            await _messageTokenProvider.AddCustomerTokensAsync(commonTokens, customer);
            await _customMessageTokenProvider.AddCustomerCardDetailTokens(commonTokens, customerCardDetail);

            return await messageTemplates.SelectAwait(async messageTemplate =>
            {
                //email account
                var emailAccount = await GetEmailAccountOfMessageTemplateAsync(messageTemplate, languageId);

                var tokens = new List<Token>(commonTokens);
                await _messageTokenProvider.AddStoreTokensAsync(tokens, store, emailAccount, languageId);

                //event notification
                await _eventPublisher.MessageTokensAddedAsync(messageTemplate, tokens);

                var (toEmail, toName) = await GetStoreOwnerNameAndEmailAsync(emailAccount);

                return await SendNotificationAsync(messageTemplate, emailAccount, languageId, tokens, toEmail, toName);
            }).ToListAsync();
        }

        #endregion
    }
}