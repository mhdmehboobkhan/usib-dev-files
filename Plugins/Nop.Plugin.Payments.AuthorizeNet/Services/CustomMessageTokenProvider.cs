using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.Routing;
using Nop.Core;
using Nop.Core.Domain;
using Nop.Core.Domain.Cases;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Directory;
using Nop.Core.Domain.Messages;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Core.Domain.Shipping;
using Nop.Core.Domain.Tax;
using Nop.Core.Domain.Vendors;
using Nop.Core.Events;
using Nop.Plugin.Payments.AuthorizeNet.Domain;
using Nop.Services.Attributes;
using Nop.Services.Blogs;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Customers;
using Nop.Services.Directory;
using Nop.Services.Helpers;
using Nop.Services.Html;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Media;
using Nop.Services.Messages;
using Nop.Services.News;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Services.Security;
using Nop.Services.Seo;
using Nop.Services.Shipping;
using Nop.Services.Stores;

namespace Nop.Plugin.Payments.AuthorizeNet.Services
{
    public class CustomMessageTokenProvider : MessageTokenProvider, ICustomMessageTokenProvider
    {
        #region Fields

        private readonly IAttributeFormatter<AddressAttribute, AddressAttributeValue> _addressAttributeFormatter;
        private readonly IAttributeFormatter<CustomerAttribute, CustomerAttributeValue> _customerAttributeFormatter;
        private readonly IAttributeFormatter<VendorAttribute, VendorAttributeValue> _vendorAttributeFormatter;
        private readonly ICurrencyService _currencyService;
        private readonly IDateTimeHelper _dateTimeHelper;
        private readonly IDownloadService _downloadService;
        private readonly IEventPublisher _eventPublisher;
        private readonly ILanguageService _languageService;
        private readonly ILocalizationService _localizationService;
        private readonly IOrderService _orderService;
        private readonly IPaymentService _paymentService;
        private readonly IPriceFormatter _priceFormatter;
        private readonly IProductAttributeParser _productAttributeParser;
        private readonly ISettingService _settingService;
        private readonly IStoreService _storeService;
        private readonly IStoreContext _storeContext;
        private readonly IWorkContext _workContext;
        private readonly IWebHelper _webHelper;
        private readonly IPaymentPluginManager _paymentPluginManager;
        private readonly CatalogSettings _catalogSettings;
        private readonly CurrencySettings _currencySettings;
        private readonly MessageTemplatesSettings _templatesSettings;
        private readonly ShippingSettings _shippingSettings;
        private readonly TaxSettings _taxSettings;
        private readonly OrderSettings _orderSettings;
        private readonly IAuthorizeNetService _authorizeNetService;
        private readonly IEncryptionService _encryptionService;

        #endregion

        #region Ctor

        public CustomMessageTokenProvider(ShippingSettings shippingSettings,
            IProductAttributeParser productAttributeParser,
            ISettingService settingService,
            OrderSettings orderSettings,
            IEncryptionService encryptionService,
            CatalogSettings catalogSettings,
            CurrencySettings currencySettings,
            IActionContextAccessor actionContextAccessor,
            IAddressService addressService,
            IAttributeFormatter<AddressAttribute, AddressAttributeValue> addressAttributeFormatter,
            IAttributeFormatter<CustomerAttribute, CustomerAttributeValue> customerAttributeFormatter,
            IAttributeFormatter<VendorAttribute, VendorAttributeValue> vendorAttributeFormatter,
            IBlogService blogService,
            ICountryService countryService,
            ICurrencyService currencyService,
            ICustomerService customerService,
            IDateTimeHelper dateTimeHelper,
            IDownloadService downloadService,
            IEventPublisher eventPublisher,
            IGenericAttributeService genericAttributeService,
            IGiftCardService giftCardService,
            IHtmlFormatter htmlFormatter,
            ILanguageService languageService,
            ILocalizationService localizationService,
            ILogger logger,
            INewsService newsService,
            IOrderService orderService,
            IPaymentPluginManager paymentPluginManager,
            IPaymentService paymentService,
            IPriceFormatter priceFormatter,
            IProductService productService,
            IRewardPointService rewardPointService,
            IShipmentService shipmentService,
            IStateProvinceService stateProvinceService,
            IStoreContext storeContext,
            IStoreService storeService,
            IUrlHelperFactory urlHelperFactory,
            IUrlRecordService urlRecordService,
            IWorkContext workContext,
            IWebHelper webHelper,
            MessageTemplatesSettings templatesSettings,
            PaymentSettings paymentSettings,
            StoreInformationSettings storeInformationSettings,
            TaxSettings taxSettings,
            IPictureService pictureService,
            IAuthorizeNetService authorizeNetService) : base(catalogSettings,
                currencySettings,
                actionContextAccessor,
                addressService,
                addressAttributeFormatter,
                customerAttributeFormatter,
                vendorAttributeFormatter,
                blogService,
                countryService,
                currencyService,
                customerService,
                dateTimeHelper,
                eventPublisher,
                genericAttributeService,
                giftCardService,
                htmlFormatter,
                languageService,
                localizationService,
                logger,
                newsService,
                orderService,
                paymentPluginManager,
                paymentService,
                priceFormatter,
                productService,
                rewardPointService,
                shipmentService,
                stateProvinceService,
                storeContext,
                storeService,
                urlHelperFactory,
                urlRecordService,
                workContext,
                templatesSettings,
                paymentSettings,
                storeInformationSettings,
                taxSettings,
                pictureService)
        {
            _orderSettings = orderSettings;
            _encryptionService = encryptionService;
            _languageService = languageService;
            _localizationService = localizationService;
            _dateTimeHelper = dateTimeHelper;
            _priceFormatter = priceFormatter;
            _currencyService = currencyService;
            _workContext = workContext;
            _downloadService = downloadService;
            _orderService = orderService;
            _paymentService = paymentService;
            _productAttributeParser = productAttributeParser;
            _addressAttributeFormatter = addressAttributeFormatter;
            _settingService = settingService;
            _storeService = storeService;
            _storeContext = storeContext;
            _templatesSettings = templatesSettings;
            _catalogSettings = catalogSettings;
            _taxSettings = taxSettings;
            _currencySettings = currencySettings;
            _shippingSettings = shippingSettings;
            _eventPublisher = eventPublisher;
            _webHelper = webHelper;
            _paymentPluginManager = paymentPluginManager;
            _authorizeNetService = authorizeNetService;
        }

        #endregion

        #region Methods

        public virtual async Task<string> RouteUrlDirectAsync(int storeId = 0, string urlLink = null)
        {
            //try to get a store by the passed identifier
            var store = await _storeService.GetStoreByIdAsync(storeId) ?? await _storeContext.GetCurrentStoreAsync()
                ?? throw new Exception("No store could be loaded");

            //ensure that the store URL is specified
            if (string.IsNullOrEmpty(store.Url))
                throw new Exception("URL cannot be null");

            // Compose the result using Uri
            var baseUri = new Uri(store.Url.TrimEnd('/') + "/");
            var fullUri = string.IsNullOrEmpty(urlLink) ? baseUri : new Uri(baseUri, urlLink);
            return fullUri.AbsoluteUri;
        }

        /// <summary>
        /// Add Authorize transaction tokens
        /// </summary>
        /// <param name="tokens">List of already added tokens</param>
        /// <param name="authorizeTranscation">Customer authorize transcation</param>
        /// <param name="caseDetail">Case details</param>
        public virtual async Task AddAuthorizeTransactionTokens(IList<Token> tokens, CustomerAuthorizeTranscation authorizeTranscation, CaseDetail caseDetail)
        {
            if (authorizeTranscation == null)
                throw new ArgumentNullException(nameof(authorizeTranscation));

            var store = await _storeContext.GetCurrentStoreAsync();

            var maskedCreditCardNumber = string.Empty;
            var cardDetailObj = await _authorizeNetService.GetCustomerCardDetailById(authorizeTranscation.CustomerCardDetailId);
            if (cardDetailObj != null)
            {
                maskedCreditCardNumber = _encryptionService.DecryptText(cardDetailObj.MaskedCreditCardNumber);
            }

            tokens.Add(new Token("AuthorizeTranscation.CardNumber", maskedCreditCardNumber));
            tokens.Add(new Token("AuthorizeTranscation.AuthorizedAmount", await _priceFormatter.FormatPriceAsync(authorizeTranscation.AuthorizedAmount, true, false)));
            tokens.Add(new Token("AuthorizeTranscation.TransactionStatus", ((AuthorizeTransactionStatus)authorizeTranscation.TransactionStatusId).ToString()));
            tokens.Add(new Token("AuthorizeTranscation.CreatedOn", authorizeTranscation.CreatedOnUtc.ToString("D")));

            var adminUrl = string.Format("/Admin/Case/CaseCreditCardInfo?caseDetailId={0}&cardDetailId={1}&authorizeTransactionId={2}&authorizedAmount={3}",
                caseDetail.Id, authorizeTranscation.CustomerCardDetailId, authorizeTranscation.Id, authorizeTranscation.AuthorizedAmount);
            var reAuthorizeAdminUrl = await RouteUrlDirectAsync(store.Id, adminUrl);
            tokens.Add(new Token("CaseDetail.AdminReAuthorizeLink", reAuthorizeAdminUrl));

            var url = string.Format("/case/casecreditcardinfo/{0}?cardDetailId={1}&authorizeTransactionId={2}&authorizedAmount={3}",
                caseDetail.Id, authorizeTranscation.CustomerCardDetailId, authorizeTranscation.Id, authorizeTranscation.AuthorizedAmount);
            var reAuthorizeUrl = await RouteUrlDirectAsync(store.Id, url);
            tokens.Add(new Token("CaseDetail.ReAuthorizeLink", reAuthorizeUrl));
            //http://localhost:12576/case/casecreditcardinfo/18&cardDetailId=1&authorizeTransactionId=16&authorizedAmount=2000.0000

            //event notification
            await _eventPublisher.EntityTokensAddedAsync(authorizeTranscation, tokens);
        }

        /// <summary>
        /// Add customer card detail tokens
        /// </summary>
        /// <param name="tokens">List of already added tokens</param>
        /// <param name="customerCardDetail">Customer card detail</param>
        public virtual async Task AddCustomerCardDetailTokens(IList<Token> tokens, CustomerCardDetail customerCardDetail)
        {
            if (customerCardDetail == null)
                throw new ArgumentNullException(nameof(customerCardDetail));

            tokens.Add(new Token("CreditCard.Id", customerCardDetail.Id));
            tokens.Add(new Token("CreditCard.Name", customerCardDetail.CardName));
            tokens.Add(new Token("CreditCard.MaskNumber", _encryptionService.DecryptText(customerCardDetail.MaskedCreditCardNumber)));

            //event notification
            await _eventPublisher.EntityTokensAddedAsync(customerCardDetail, tokens);
        }

        /// <summary>
        /// Add case detail payment tokens
        /// </summary>
        /// <param name="tokens">List of already added tokens</param>
        /// <param name="emailAccount">Email account</param>
        public override async Task AddCaseDetailCreditCardPaymentTokens(IList<Token> tokens, CaseDetailCreditCardPayment caseDetailCreditCardPayment, string cardNumber = "")
        {
            if (caseDetailCreditCardPayment == null)
                throw new ArgumentNullException(nameof(caseDetailCreditCardPayment));

            if (string.IsNullOrWhiteSpace(cardNumber) && caseDetailCreditCardPayment.CreditCardPaymentGuid != Guid.Empty)
            {
                var customerAuthorizeTranscation = await _authorizeNetService.GetCustomerAuthorizeTranscationByGuid(caseDetailCreditCardPayment.CreditCardPaymentGuid);
                if (customerAuthorizeTranscation != null)
                {
                    var cardDetailObj = await _authorizeNetService.GetCustomerCardDetailById(customerAuthorizeTranscation.CustomerCardDetailId);
                    if (cardDetailObj != null)
                    {
                        cardNumber = _encryptionService.DecryptText(cardDetailObj.MaskedCreditCardNumber);
                    }
                }
            }

            tokens.Add(new Token("CaseDetailCreditCardPayment.CardNumber", cardNumber));
            tokens.Add(new Token("CaseDetailCreditCardPayment.AuthorizedAmount", _priceFormatter.FormatPriceAsync(caseDetailCreditCardPayment.AuthorizedAmount, true, false)));
            tokens.Add(new Token("CaseDetailCreditCardPayment.AuthorizedAmountWithoutTax", _priceFormatter.FormatPriceAsync(caseDetailCreditCardPayment.AuthorizedAmountWithoutTax, true, false)));
            tokens.Add(new Token("CaseDetailCreditCardPayment.TransactionFeeTax", _priceFormatter.FormatPriceAsync(caseDetailCreditCardPayment.TransactionFeeTax, true, false)));
            tokens.Add(new Token("CaseDetailCreditCardPayment.CreatedOn", caseDetailCreditCardPayment.CreatedOnUtc.ToString("D")));

            //event notification
            await _eventPublisher.EntityTokensAddedAsync(caseDetailCreditCardPayment, tokens);
        }

        /// <summary>
        /// Get collection of allowed (supported) message tokens
        /// </summary>
        /// <param name="tokenGroups">Collection of token groups; pass null to get all available tokens</param>
        /// <returns>
        /// A task that represents the asynchronous operation
        /// The task result contains the collection of allowed message tokens
        /// </returns>
        public override async Task<IEnumerable<string>> GetListOfAllowedTokensAsync(IList<string> tokenGroups = null)
        {
            var additionalTokens = new AdditionalTokensAddedEvent
            {
                TokenGroups = tokenGroups ?? new List<string>()
            };
            await _eventPublisher.PublishAsync(additionalTokens);

            var allowedTokens = AllowedTokens.Where(x => tokenGroups == null || tokenGroups.Contains(x.Key))
                .SelectMany(x => x.Value).ToList();

            allowedTokens.AddRange(additionalTokens.AdditionalTokens);


            var allowedTokensObj = new Dictionary<string, IEnumerable<string>>
            {
                {
                    CustomTokenGroupNames.CustomerAuthorizeTranscationTokens,
                    new[]
                    {
                        "%AuthorizeTranscation.CardNumber%",
                        "%AuthorizeTranscation.AuthorizedAmount%",
                        "%AuthorizeTranscation.TransactionStatus%",
                        "%AuthorizeTranscation.CreatedOn%",
                        "%CaseDetail.AdminReAuthorizeLink%",
                        "%CaseDetail.ReAuthorizeLink%",
                    }
                },
                {
                    CustomTokenGroupNames.CustomerCardDetailTokens,
                    new[]
                    {
                        "%CreditCard.Id%",
                        "%CreditCard.Name%",
                        "%CreditCard.MaskNumber%"
                    }
                },
                {
                    CustomTokenGroupNames.WarningTokens,
                    new[]
                    {
                        "%EmailWarningCount%"
                    }
                }
            };
            allowedTokens.AddRange(allowedTokensObj.Where(x => tokenGroups == null || tokenGroups.Contains(x.Key))
                .SelectMany(x => x.Value).ToList());

            return allowedTokens.Distinct();
        }

        /// <summary>
        /// Get token groups of message template
        /// </summary>
        /// <param name="messageTemplate">Message template</param>
        /// <returns>Collection of token group names</returns>
        public override IEnumerable<string> GetTokenGroups(MessageTemplate messageTemplate)
        {
            //groups depend on which tokens are added at the appropriate methods in IWorkflowMessageService
            return messageTemplate.Name switch
            {
                MessageTemplateSystemNames.CUSTOMER_REGISTERED_STORE_OWNER_NOTIFICATION or
                MessageTemplateSystemNames.CUSTOMER_WELCOME_MESSAGE or
                MessageTemplateSystemNames.CUSTOMER_EMAIL_VALIDATION_MESSAGE or
                MessageTemplateSystemNames.CUSTOMER_EMAIL_REVALIDATION_MESSAGE or
                MessageTemplateSystemNames.CUSTOMER_PASSWORD_RECOVERY_MESSAGE or
                MessageTemplateSystemNames.AdminUserLoginMessage or
                MessageTemplateSystemNames.DELETE_CUSTOMER_REQUEST_STORE_OWNER_NOTIFICATION => new[] { TokenGroupNames.StoreTokens, TokenGroupNames.CustomerTokens },

                MessageTemplateSystemNames.PayFeeOnlineAdminNotification or
                MessageTemplateSystemNames.PayFeeOnlineApplicantNotification or
                MessageTemplateSystemNames.UploadProofAdminNotification or
                MessageTemplateSystemNames.UploadProofApplicantNotification or
                MessageTemplateSystemNames.CaseDetailComposeAnEmailNotification => new[] { TokenGroupNames.StoreTokens, TokenGroupNames.CustomerTokens, TokenGroupNames.CaseDetailTokens, TokenGroupNames.DefendantTokens },

                MessageTemplateSystemNames.CaseDetailCreditCardPaymentContactPersonNotification or
                MessageTemplateSystemNames.CaseDetailCreditCardPaymentReAuthorizeNotification or
                MessageTemplateSystemNames.CaseDetailCreditCardPaymentReAuthorizeByAdminToCustomerNotification or
                MessageTemplateSystemNames.CaseDetailCreditCardPaymentAuthorizeAdminNotification or
                MessageTemplateSystemNames.CaseDetailCreditCardPaymentAuthorizeByAdminToCustomerNotification or
                MessageTemplateSystemNames.CaseDetailCreditCardPaymentDeclineAdminNotification or
                MessageTemplateSystemNames.CaseDetailCreditCardPaymentDeclineContactPersonNotification => new[] { TokenGroupNames.StoreTokens, TokenGroupNames.CustomerTokens, TokenGroupNames.CaseDetailTokens, TokenGroupNames.DefendantTokens, TokenGroupNames.CaseDetailCreditCardPaymentTokens },

                MessageTemplateSystemNames.CaseDetailDocuSignSigningRequest => new[] { TokenGroupNames.StoreTokens, TokenGroupNames.CustomerTokens, TokenGroupNames.CaseDetailTokens, TokenGroupNames.DefendantTokens, TokenGroupNames.DocuSignTokens },

                AuthorizeNetConstants.SendAuthorizeNetTransactionExpireAdminNotification or
                AuthorizeNetConstants.SendAuthorizeNetTransactionSuccessAdminNotification or
                AuthorizeNetConstants.SendAuthorizeNetTransactionFailureAuthorizedNotificationFirst or
                AuthorizeNetConstants.SendAuthorizeNetTransactionFailureAuthorizedNotificationSecond or
                AuthorizeNetConstants.SendAuthorizeNetTransactionFailureAuthorizedNotificationThird => new[] { TokenGroupNames.StoreTokens, TokenGroupNames.CustomerTokens, TokenGroupNames.CaseDetailTokens, TokenGroupNames.DefendantTokens, CustomTokenGroupNames.CustomerAuthorizeTranscationTokens },

                AuthorizeNetConstants.SendAuthorizeNetTransactionFailureAdminNotification => new[] { TokenGroupNames.StoreTokens, TokenGroupNames.CustomerTokens, TokenGroupNames.CaseDetailTokens, TokenGroupNames.DefendantTokens, CustomTokenGroupNames.CustomerAuthorizeTranscationTokens, CustomTokenGroupNames.WarningTokens },

                MessageTemplateSystemNames.ORDER_PLACED_VENDOR_NOTIFICATION or
                MessageTemplateSystemNames.ORDER_PLACED_STORE_OWNER_NOTIFICATION or
                MessageTemplateSystemNames.ORDER_PLACED_AFFILIATE_NOTIFICATION or
                MessageTemplateSystemNames.ORDER_PAID_STORE_OWNER_NOTIFICATION or
                MessageTemplateSystemNames.ORDER_PAID_CUSTOMER_NOTIFICATION or
                MessageTemplateSystemNames.ORDER_PAID_VENDOR_NOTIFICATION or
                MessageTemplateSystemNames.ORDER_PAID_AFFILIATE_NOTIFICATION or
                MessageTemplateSystemNames.ORDER_PLACED_CUSTOMER_NOTIFICATION or
                MessageTemplateSystemNames.ORDER_PROCESSING_CUSTOMER_NOTIFICATION or
                MessageTemplateSystemNames.ORDER_COMPLETED_CUSTOMER_NOTIFICATION or
                MessageTemplateSystemNames.ORDER_COMPLETED_STORE_OWNER_NOTIFICATION or
                MessageTemplateSystemNames.ORDER_CANCELLED_VENDOR_NOTIFICATION or
                MessageTemplateSystemNames.ORDER_CANCELLED_CUSTOMER_NOTIFICATION or
                MessageTemplateSystemNames.ORDER_CANCELLED_STORE_OWNER_NOTIFICATION => [TokenGroupNames.StoreTokens, TokenGroupNames.OrderTokens, TokenGroupNames.CustomerTokens],

                MessageTemplateSystemNames.SHIPMENT_SENT_CUSTOMER_NOTIFICATION or
                MessageTemplateSystemNames.SHIPMENT_READY_FOR_PICKUP_CUSTOMER_NOTIFICATION or
                MessageTemplateSystemNames.SHIPMENT_DELIVERED_CUSTOMER_NOTIFICATION => [TokenGroupNames.StoreTokens, TokenGroupNames.ShipmentTokens, TokenGroupNames.OrderTokens, TokenGroupNames.CustomerTokens],

                MessageTemplateSystemNames.ORDER_REFUNDED_STORE_OWNER_NOTIFICATION or
                MessageTemplateSystemNames.ORDER_REFUNDED_CUSTOMER_NOTIFICATION => [TokenGroupNames.StoreTokens, TokenGroupNames.OrderTokens, TokenGroupNames.RefundedOrderTokens, TokenGroupNames.CustomerTokens],

                MessageTemplateSystemNames.NEW_ORDER_NOTE_ADDED_CUSTOMER_NOTIFICATION => [TokenGroupNames.StoreTokens, TokenGroupNames.OrderNoteTokens, TokenGroupNames.OrderTokens, TokenGroupNames.CustomerTokens],

                MessageTemplateSystemNames.RECURRING_PAYMENT_CANCELLED_STORE_OWNER_NOTIFICATION or
                MessageTemplateSystemNames.RECURRING_PAYMENT_CANCELLED_CUSTOMER_NOTIFICATION or
                MessageTemplateSystemNames.RECURRING_PAYMENT_FAILED_CUSTOMER_NOTIFICATION => [TokenGroupNames.StoreTokens, TokenGroupNames.OrderTokens, TokenGroupNames.CustomerTokens, TokenGroupNames.RecurringPaymentTokens],

                MessageTemplateSystemNames.NEWSLETTER_SUBSCRIPTION_ACTIVATION_MESSAGE or
                MessageTemplateSystemNames.NEWSLETTER_SUBSCRIPTION_DEACTIVATION_MESSAGE => [TokenGroupNames.StoreTokens, TokenGroupNames.SubscriptionTokens],

                MessageTemplateSystemNames.EMAIL_A_FRIEND_MESSAGE => [TokenGroupNames.StoreTokens, TokenGroupNames.CustomerTokens, TokenGroupNames.ProductTokens, TokenGroupNames.EmailAFriendTokens],
                MessageTemplateSystemNames.WISHLIST_TO_FRIEND_MESSAGE => [TokenGroupNames.StoreTokens, TokenGroupNames.CustomerTokens, TokenGroupNames.WishlistToFriendTokens],

                MessageTemplateSystemNames.NEW_RETURN_REQUEST_STORE_OWNER_NOTIFICATION or
                MessageTemplateSystemNames.NEW_RETURN_REQUEST_CUSTOMER_NOTIFICATION or
                MessageTemplateSystemNames.RETURN_REQUEST_STATUS_CHANGED_CUSTOMER_NOTIFICATION => [TokenGroupNames.StoreTokens, TokenGroupNames.OrderTokens, TokenGroupNames.CustomerTokens, TokenGroupNames.ReturnRequestTokens],

                MessageTemplateSystemNames.NEW_FORUM_TOPIC_MESSAGE => [TokenGroupNames.StoreTokens, TokenGroupNames.ForumTopicTokens, TokenGroupNames.ForumTokens, TokenGroupNames.CustomerTokens],
                MessageTemplateSystemNames.NEW_FORUM_POST_MESSAGE => [TokenGroupNames.StoreTokens, TokenGroupNames.ForumPostTokens, TokenGroupNames.ForumTopicTokens, TokenGroupNames.ForumTokens, TokenGroupNames.CustomerTokens],
                MessageTemplateSystemNames.PRIVATE_MESSAGE_NOTIFICATION => [TokenGroupNames.StoreTokens, TokenGroupNames.PrivateMessageTokens, TokenGroupNames.CustomerTokens],
                MessageTemplateSystemNames.NEW_VENDOR_ACCOUNT_APPLY_STORE_OWNER_NOTIFICATION => [TokenGroupNames.StoreTokens, TokenGroupNames.CustomerTokens, TokenGroupNames.VendorTokens],
                MessageTemplateSystemNames.VENDOR_INFORMATION_CHANGE_STORE_OWNER_NOTIFICATION => [TokenGroupNames.StoreTokens, TokenGroupNames.VendorTokens],
                MessageTemplateSystemNames.GIFT_CARD_NOTIFICATION => [TokenGroupNames.StoreTokens, TokenGroupNames.GiftCardTokens],

                MessageTemplateSystemNames.PRODUCT_REVIEW_STORE_OWNER_NOTIFICATION or
                MessageTemplateSystemNames.PRODUCT_REVIEW_REPLY_CUSTOMER_NOTIFICATION => [TokenGroupNames.StoreTokens, TokenGroupNames.ProductReviewTokens, TokenGroupNames.CustomerTokens],

                MessageTemplateSystemNames.QUANTITY_BELOW_STORE_OWNER_NOTIFICATION => [TokenGroupNames.StoreTokens, TokenGroupNames.ProductTokens],
                MessageTemplateSystemNames.QUANTITY_BELOW_VENDOR_NOTIFICATION => [TokenGroupNames.StoreTokens, TokenGroupNames.ProductTokens],
                MessageTemplateSystemNames.QUANTITY_BELOW_ATTRIBUTE_COMBINATION_STORE_OWNER_NOTIFICATION => [TokenGroupNames.StoreTokens, TokenGroupNames.ProductTokens, TokenGroupNames.AttributeCombinationTokens],
                MessageTemplateSystemNames.QUANTITY_BELOW_ATTRIBUTE_COMBINATION_VENDOR_NOTIFICATION => [TokenGroupNames.StoreTokens, TokenGroupNames.ProductTokens, TokenGroupNames.AttributeCombinationTokens],
                MessageTemplateSystemNames.NEW_VAT_SUBMITTED_STORE_OWNER_NOTIFICATION => [TokenGroupNames.StoreTokens, TokenGroupNames.CustomerTokens, TokenGroupNames.VatValidation],
                MessageTemplateSystemNames.BLOG_COMMENT_STORE_OWNER_NOTIFICATION => [TokenGroupNames.StoreTokens, TokenGroupNames.BlogCommentTokens, TokenGroupNames.CustomerTokens],
                MessageTemplateSystemNames.NEWS_COMMENT_STORE_OWNER_NOTIFICATION => [TokenGroupNames.StoreTokens, TokenGroupNames.NewsCommentTokens, TokenGroupNames.CustomerTokens],
                MessageTemplateSystemNames.BACK_IN_STOCK_NOTIFICATION => [TokenGroupNames.StoreTokens, TokenGroupNames.CustomerTokens, TokenGroupNames.ProductBackInStockTokens],
                MessageTemplateSystemNames.CONTACT_US_MESSAGE => [TokenGroupNames.StoreTokens, TokenGroupNames.ContactUs],
                MessageTemplateSystemNames.CONTACT_VENDOR_MESSAGE => [TokenGroupNames.StoreTokens, TokenGroupNames.ContactVendor],
                _ => [],
            };
        }

        #endregion
    }
}
