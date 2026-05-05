using AuthorizeNet.Api.Contracts.V1;
using AuthorizeNet.Api.Controllers;
using AuthorizeNet.Api.Controllers.Bases;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using Nop.Core;
using Nop.Core.Domain.Cases;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Directory;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Core.Domain.ScheduleTasks;
using Nop.Plugin.Payments.AuthorizeNet.Components;
using Nop.Plugin.Payments.AuthorizeNet.Domain;
using Nop.Plugin.Payments.AuthorizeNet.Models;
using Nop.Plugin.Payments.AuthorizeNet.Services;
using Nop.Plugin.Payments.AuthorizeNet.Validators;
using Nop.Plugin.Widgets.AuthorizeNet.Components;
using Nop.Services.Cases;
using Nop.Services.Cms;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Customers;
using Nop.Services.Directory;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Services.Plugins;
using Nop.Services.ScheduleTasks;
using Nop.Services.Security;
using Nop.Web.Framework.Infrastructure;
using System.Text.RegularExpressions;
using AuthorizeNetSDK = AuthorizeNet;

namespace Nop.Plugin.Payments.AuthorizeNet
{
    /// <summary>
    /// AuthorizeNet payment processor
    /// </summary>
    public class AuthorizeNetPaymentProcessor : BasePlugin, IPaymentMethod, IWidgetPlugin
    {
        #region Fields

        private readonly AuthorizeNetPaymentSettings _authorizeNetPaymentSettings;
        private readonly CurrencySettings _currencySettings;
        private readonly ICurrencyService _currencyService;
        private readonly ICustomerService _customerService;
        private readonly IEncryptionService _encryptionService;
        private readonly ILocalizationService _localizationService;
        private readonly ILogger _logger;
        private readonly IOrderProcessingService _orderProcessingService;
        private readonly IOrderService _orderService;
        private readonly IPaymentService _paymentService;
        private readonly ISettingService _settingService;
        private readonly IWebHelper _webHelper;
        private readonly IAuthorizeNetService _authorizeNetService;
        private readonly IWorkContext _workContext;
        private readonly IStoreContext _storeContext;
        private readonly IGenericAttributeService _genericAttributeService;
        private readonly ICountryService _countryService;
        private readonly IAddressService _addressService;
        private readonly IStateProvinceService _stateProvinceService;
        private readonly AddressSettings _addressSettings;
        private readonly ICaseService _caseService;
        private readonly CaseSettings _caseSettings;
        private readonly IScheduleTaskService _scheduleTaskService;
        private readonly IOrderTotalCalculationService _orderTotalCalculationService;

        #endregion

        #region Ctor

        public AuthorizeNetPaymentProcessor(AuthorizeNetPaymentSettings authorizeNetPaymentSettings,
            CurrencySettings currencySettings,
            ICurrencyService currencyService,
            ICustomerService customerService,
            IEncryptionService encryptionService,
            ILocalizationService localizationService,
            ILogger logger,
            IOrderProcessingService orderProcessingService,
            IOrderService orderService,
            IPaymentService paymentService,
            ISettingService settingService,
            IWebHelper webHelper,
            IAuthorizeNetService authorizeNetService,
            IWorkContext workContext,
            IStoreContext storeContext,
            IGenericAttributeService genericAttributeService,
            ICountryService countryService,
            IAddressService addressService,
            IStateProvinceService stateProvinceService,
            AddressSettings addressSettings,
            ICaseService caseService,
            CaseSettings caseSettings,
            IScheduleTaskService scheduleTaskService,
            IOrderTotalCalculationService orderTotalCalculationService)
        {
            _authorizeNetPaymentSettings = authorizeNetPaymentSettings;
            _currencySettings = currencySettings;
            _currencyService = currencyService;
            _customerService = customerService;
            _encryptionService = encryptionService;
            _localizationService = localizationService;
            _logger = logger;
            _orderProcessingService = orderProcessingService;
            _orderService = orderService;
            _paymentService = paymentService;
            _settingService = settingService;
            _webHelper = webHelper;
            _authorizeNetService = authorizeNetService;
            _workContext = workContext;
            _storeContext = storeContext;
            _genericAttributeService = genericAttributeService;
            _countryService = countryService;
            _addressService = addressService;
            _stateProvinceService = stateProvinceService;
            _addressSettings = addressSettings;
            _caseService = caseService;
            _caseSettings = caseSettings;
            _scheduleTaskService = scheduleTaskService;
            _orderTotalCalculationService = orderTotalCalculationService;
        }

        #endregion

        #region Utilities

        private static readonly Regex CardRegex = new Regex(
            @"^(?:(?<Visa>4\d{3})|(?<MasterCard>5[1-5]\d{2})|(?<Discover>6011)|(?<DinersClub>(?:3[68]\d{2})|(?:30[0-5]\d))|(?<Amex>3[47]\d{2}))([ -]?)(?(DinersClub)(?:\d{6}\1\d{4})|(?(Amex)(?:\d{6}\1\d{5})|(?:\d{4}\1\d{4}\1\d{4})))$",
            RegexOptions.Compiled
        );

        /// <summary>
        /// Get card type name using card number
        /// </summary>
        /// <param name="cardNum"></param>
        /// <returns></returns>
        private string GetCreditCardType(string cardNum)
        {
            if (string.IsNullOrWhiteSpace(cardNum))
                return CreditCardsTypes.Other.ToString();

            cardNum = cardNum.Replace(" ", "").Replace("-", "");

            var match = CardRegex.Match(cardNum);
            if (!match.Success)
                return CreditCardsTypes.Other.ToString();

            string cardType = "";
            if (match.Groups[CreditCardsTypes.Amex.ToString()].Success)
            {
                cardType = "American Express";
                // cardType = CreditCardTypeType.Amex.ToString();
            }
            else if (match.Groups[CreditCardsTypes.MasterCard.ToString()].Success)
            {
                cardType = "MasterCard";
                //cardType = CreditCardTypeType.MasterCard.ToString();
            }
            else if (match.Groups[CreditCardsTypes.Visa.ToString()].Success)
            {
                cardType = "Visa";
                //cardType = CreditCardTypeType.Visa.ToString();
            }
            else if (match.Groups[CreditCardsTypes.DinersClub.ToString()].Success)
            {
                cardType = "DinersClub";
                //cardType = CreditCardTypeType.Visa.ToString();
            }
            else if (match.Groups[CreditCardsTypes.Discover.ToString()].Success)
            {
                cardType = "Discover";
                //cardType = CreditCardTypeType.Discover.ToString();
            }
            else if (!string.IsNullOrEmpty(cardNum))
            {
                cardType = CreditCardsTypes.Other.ToString();
            }

            return cardType;
        }

        private int[] GetNumberFromString(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return Array.Empty<int>();

            return Regex.Matches(text, @"\d+")
                .Select(m => int.TryParse(m.Value, out var n) ? n : (int?)null)
                .Where(n => n.HasValue)
                .Select(n => n.Value)
                .ToArray();
        }

        private async Task<AuthorizeNetMerchantAccount> PrepareAuthorizeNet(AuthorizeNetMerchantAccount merchantAccount = null)
        {
            if (merchantAccount == null)
                merchantAccount = (await _authorizeNetService.GetAllAuthorizeNetMerchantAccounts(active: true)).FirstOrDefault();

            ApiOperationBase<ANetApiRequest, ANetApiResponse>.RunEnvironment = merchantAccount.UseSandbox
                ? AuthorizeNetSDK.Environment.SANDBOX
                : AuthorizeNetSDK.Environment.PRODUCTION;

            // define the merchant information (authentication / transaction id)
            ApiOperationBase<ANetApiRequest, ANetApiResponse>.MerchantAuthentication = new merchantAuthenticationType
            {
                name = merchantAccount.LoginId,
                ItemElementName = ItemChoiceType.transactionKey,
                Item = merchantAccount.TransactionKey
            };

            return merchantAccount;
        }

        private createTransactionResponse GetApiResponse(createTransactionController controller, IList<ErrorModel> errors)
        {
            var response = controller.GetApiResponse();

            if (response != null)
            {
                if (response.transactionResponse?.errors != null)
                {
                    foreach (var transactionResponseError in response.transactionResponse.errors)
                    {
                        errors.Add(new ErrorModel()
                        {
                            Error = $"Error #{transactionResponseError.errorCode}: {transactionResponseError.errorText}",
                            Code = transactionResponseError.errorCode
                        });
                    }

                    return null;
                }

                if (response.transactionResponse != null && response.messages.resultCode == messageTypeEnum.Ok)
                {
                    switch (response.transactionResponse.responseCode)
                    {
                        case "1":
                            {
                                return response;
                            }
                        case "2":
                            {
                                var description = response.transactionResponse.messages.Any()
                                    ? response.transactionResponse.messages.First().description
                                    : string.Empty;

                                errors.Add(new ErrorModel()
                                {
                                    Error = $"Declined ({response.transactionResponse.responseCode}: {description})".TrimEnd(':', ' '),
                                    Code = response.transactionResponse.responseCode
                                });
                                return null;
                            }
                    }
                }
                else if (response.transactionResponse != null && response.messages.resultCode == messageTypeEnum.Error)
                {
                    if (response.messages?.message != null && response.messages.message.Any())
                    {
                        var message = response.messages.message.First();

                        errors.Add(new ErrorModel()
                        {
                            Error = $"Error #{message.code}: {message.text}",
                            Code = message.code
                        });
                        return null;
                    }
                }
            }
            else
            {
                var error = controller.GetErrorResponse();
                if (error?.messages?.message != null && error.messages.message.Any())
                {
                    var message = error.messages.message.First();

                    errors.Add(new ErrorModel()
                    {
                        Error = $"Error #{message.code}: {message.text}",
                        Code = message.code
                    });
                    return null;
                }
            }
            var controllerResult = controller.GetResults().FirstOrDefault();
            const string unknownError = "Authorize.NET unknown error";

            errors.Add(new ErrorModel()
            {
                Error = string.IsNullOrEmpty(controllerResult) ? unknownError : $"{unknownError} ({controllerResult})",
            });
            return null;
        }

        private async Task<customerAddressType> GetTransactionRequestAddress(Address address)
        {
            var transactionRequestAddress = new customerAddressType
            {
                firstName = address.FirstName,
                lastName = address.LastName,
                email = address.Email,
                address = address.Address1,
                city = address.City,
                zip = address.ZipPostalCode,
                phoneNumber = address.PhoneNumber
            };

            if (!string.IsNullOrEmpty(address.Company))
                transactionRequestAddress.company = address.Company;

            var stateProvince = await _stateProvinceService.GetStateProvinceByIdAsync(address.StateProvinceId ?? 0);
            if (stateProvince != null)
                transactionRequestAddress.state = stateProvince.Abbreviation;

            var country = await _countryService.GetCountryByIdAsync(address.CountryId ?? 0);
            if (country != null)
                transactionRequestAddress.country = country.ThreeLetterIsoCode;

            return transactionRequestAddress;
        }

        private async Task<nameAndAddressType> GetRecurringTransactionRequestAddress(Address address)
        {
            var transactionRequestAddress = new nameAndAddressType
            {
                firstName = address.FirstName,
                lastName = address.LastName,
                address = address.Address1,
                city = address.City,
                zip = address.ZipPostalCode
            };

            if (!string.IsNullOrEmpty(address.Company))
                transactionRequestAddress.company = address.Company;

            var stateProvince = await _stateProvinceService.GetStateProvinceByIdAsync(address.StateProvinceId ?? 0);
            if (stateProvince != null)
                transactionRequestAddress.state = stateProvince.Abbreviation;

            var country = await _countryService.GetCountryByIdAsync(address.CountryId ?? 0);
            if (country != null)
                transactionRequestAddress.country = country.TwoLetterIsoCode;

            return transactionRequestAddress;
        }

        private async Task AddCaseNoteAsync(int caseId, string note, int customerId, bool displayToCustomer = false)
        {
            await _caseService.InsertCaseDetailNote(new CaseDetailNote
            {
                CaseDetailId = caseId,
                Note = note,
                DisplayToCustomer = displayToCustomer,
                SystemGenerated = true,
                CreatedBy = customerId,
            });
        }

        #endregion

        #region Methods

        public async Task<bool> GetCustomerProfile(AuthorizeNetMerchantAccount merchantAccount, string customerProfileId)
        {
            var validationMode = merchantAccount.UseSandbox ? validationModeEnum.testMode : validationModeEnum.liveMode;
            await PrepareAuthorizeNet(merchantAccount);
            var request = new getCustomerProfileRequest();
            request.customerProfileId = customerProfileId;

            // instantiate the controller that will call the service
            var controller = new getCustomerProfileController(request);
            controller.Execute();

            // get the response from the service (errors contained if any)
            var response = controller.GetApiResponse();

            if (response != null && response.messages.resultCode == messageTypeEnum.Ok)
            {
                return true;
            }

            return false;
        }

        /// <summary>
        /// Save or update customer card detail at Authorize .Net Portal
        /// </summary>
        /// <param name="customer">Customer identifier</param>
        /// <returns>Return the card detail object</returns>
        public async Task<CustomerCardDetail> GetCustomerCardDetail(int customerId)
        {
            var customerCardDetail = await _authorizeNetService.GetCustomerCardDetailByCustomerId(customerId);
            return customerCardDetail;
        }

        /// <summary>
        /// Save or update customer card detail at Authorize .Net Portal
        /// </summary>
        /// <param name="customerCardDetail">Card detail object</param>
        /// <param name="customer">Customer entity</param>
        /// <param name="updateCustomerProfile">Update customer profile only will work if customer already exist</param>
        /// <param name="updatePaymentProfile">Update customer payment profile only will work if customer & payment profile already exist</param>
        /// <returns>Return the card detail object if no error exist</returns>
        public async Task<CustomerCardDetailResultModel> SaveCustomerAndPaymentProfile(CustomerCardDetail customerCardDetail,
            Customer customer, Address billingAddress,
            bool updateCustomerProfile = false, bool updatePaymentProfile = false)
        {
            var result = new CustomerCardDetailResultModel();

            var enteredDate = new DateTime(CommonHelper.ConvertToInteger(customerCardDetail.CardExpirationYear), CommonHelper.ConvertToInteger(customerCardDetail.CardExpirationMonth),
                _authorizeNetPaymentSettings.ExpireDateOfMonth);

            if (DateTime.UtcNow.Date > enteredDate.Date)
            {
                result.Errors.Add(await _localizationService.GetResourceAsync("Plugins.Payments.AuthorizeNet.CardExpireSoon"));
            }

            if (result.Errors.Count() == 0)
            {
                if (customerCardDetail.Id == 0)
                {
                    result = await CreateCustomerProfile(customerCardDetail, customer, billingAddress);
                }
                else
                {
                    if (updateCustomerProfile)
                    {
                        result = await UpdateCustomerProfile(customerCardDetail, billingAddress);
                    }
                    if (updatePaymentProfile)
                    {
                        if (!updateCustomerProfile)
                            result = await UpdateCustomerPaymentProfile(customerCardDetail, customer, billingAddress);
                        else if (updateCustomerProfile && result.Errors.Count() == 0)
                            result = await UpdateCustomerPaymentProfile(customerCardDetail, customer, billingAddress);
                    }
                }
            }

            return result;
        }

        public async Task<CustomerCardDetailResultModel> CreateCustomerProfile(CustomerCardDetail customerCardDetail,
            Customer customer, Address billingAddress, int merchantAccountId = 0)
        {
            var resultModel = new CustomerCardDetailResultModel();

            var country = await _countryService.GetCountryByIdAsync(billingAddress.CountryId ?? 0);
            if (country == null)
            {
                resultModel.Errors.Add("Country is required for processing the Card detail!");
                return resultModel;
            }

            var creditCard = new creditCardType
            {
                cardNumber = customerCardDetail.CardNumber, //"4111111111111111"
                expirationDate = customerCardDetail.CardExpirationMonth + customerCardDetail.CardExpirationYear.ToString().Substring(2, 2), //"1028"
                cardCode = customerCardDetail.CardCvv2
            };
            // standard api call to retrieve response
            paymentType cc = new paymentType { Item = creditCard };
            var firstSixDigits = _encryptionService.EncryptText(CommonHelper.GetFirstSixDigitsOfCard(creditCard.cardNumber));
            var lastFourDigits = _encryptionService.EncryptText(CommonHelper.GetLastFourDigitsOfCard(creditCard.cardNumber));

            var billTo = await GetTransactionRequestAddress(billingAddress);

            List<customerPaymentProfileType> paymentProfileList = new List<customerPaymentProfileType>();
            customerPaymentProfileType ccPaymentProfile = new customerPaymentProfileType()
            {
                payment = cc,
                billTo = billTo
            };
            paymentProfileList.Add(ccPaymentProfile);

            List<customerAddressType> addressInfoList = new List<customerAddressType>();
            customerAddressType homeAddress = new customerAddressType() // ask brenden if we need to save customer register detail in shipping adree or customer profile
            {
                firstName = billingAddress.FirstName,
                lastName = billingAddress.LastName,
                country = country.ThreeLetterIsoCode,
                address = billingAddress.Address1,
                city = billingAddress.City,
                zip = billingAddress.ZipPostalCode,
                phoneNumber = billingAddress.PhoneNumber
            };

            var stateProvince = await _stateProvinceService.GetStateProvinceByIdAsync(billingAddress.StateProvinceId ?? 0);
            if (stateProvince != null)
            {
                homeAddress.state = stateProvince.Name;
            }

            addressInfoList.Add(homeAddress);

            var customerProfile = new customerProfileType
            {
                merchantCustomerId = customer.Id.ToString(),
                email = customer.Email,
                paymentProfiles = paymentProfileList.ToArray(),
                shipToList = addressInfoList.ToArray(),
            };

            var exisitingAuthorizeInfos = await _authorizeNetService.GetCustomerCardDetailAuthorizeInfosByCustomerId(customer.Id);
            var exisitingCardDetails = await _authorizeNetService.GetAllCustomerCardDetails(customerId: customer.Id);
            var authorizeInfoList = new List<CustomerCardDetailAuthorizeInfo>();

            var merchantAccounts = (await _authorizeNetService.GetAllAuthorizeNetMerchantAccounts(active: true)).ToList();
            if (merchantAccountId > 0)
                merchantAccounts = merchantAccounts.Where(x => x.Id == merchantAccountId).ToList();

            foreach (var merchantAccount in merchantAccounts)
            {
                var validationMode = merchantAccount.UseSandbox ? validationModeEnum.testMode : validationModeEnum.liveMode;
                await PrepareAuthorizeNet(merchantAccount);

                //check if customer profile already exist then only add new payment profile.
                var existingCardDetail = exisitingCardDetails.Where(x => x.MaskedCreditCardFirstSixNumber == firstSixDigits
                    && x.MaskedCreditCardNumber == lastFourDigits).FirstOrDefault();
                CustomerCardDetailAuthorizeInfo existingAuthorizeInfo = null;

                if (existingCardDetail != null)
                    existingAuthorizeInfo = exisitingAuthorizeInfos.Where(x => x.MerchantAccountId == merchantAccount.Id
                        && x.CustomerCardDetailId == existingCardDetail.Id).FirstOrDefault();

                if (existingAuthorizeInfo != null)
                {
                    var request = new createCustomerPaymentProfileRequest
                    {
                        customerProfileId = existingAuthorizeInfo.CIMProfileId,
                        paymentProfile = ccPaymentProfile,
                        validationMode = validationMode
                    };
                    // instantiate the controller that will call the service
                    var controller = new createCustomerPaymentProfileController(request);
                    controller.Execute();

                    // get the response from the service (errors contained if any)
                    createCustomerPaymentProfileResponse response = controller.GetApiResponse();
                    // validate response 
                    if (response != null)
                    {
                        if (response.messages.resultCode == messageTypeEnum.Ok)
                        {
                            if (response.messages.message != null)
                            {
                                var customerCardDetailAuthorizeInfo = new CustomerCardDetailAuthorizeInfo()
                                {
                                    CustomerId = customer.Id,
                                    MerchantAccountId = merchantAccount.Id,
                                    CIMProfileId = existingAuthorizeInfo.CIMProfileId,
                                    CIMPaymentProfileId = response.customerPaymentProfileId,
                                    CIMShippingProfileId = existingAuthorizeInfo.CIMShippingProfileId,
                                };
                                authorizeInfoList.Add(customerCardDetailAuthorizeInfo);
                            }
                        }
                        else
                        {
                            // if customer payment profile is duplicate then check in database and pick the detail so that we can update for customer
                            if (response.messages.message[0].code == "E00039")
                            {
                                var existingAuthorizeInfoByResponse = await _authorizeNetService.GetCustomerCardDetailAuthorizeInfoByCIM(response.customerProfileId, response.customerPaymentProfileId);
                                if (existingAuthorizeInfoByResponse == null)
                                {
                                    existingAuthorizeInfoByResponse = new CustomerCardDetailAuthorizeInfo()
                                    {
                                        CustomerId = customer.Id,
                                        MerchantAccountId = merchantAccount.Id,
                                        CIMProfileId = existingAuthorizeInfo.CIMProfileId,
                                        CIMPaymentProfileId = response.customerPaymentProfileId,
                                        CIMShippingProfileId = existingAuthorizeInfo.CIMShippingProfileId,
                                    };
                                }

                                authorizeInfoList.Add(existingAuthorizeInfoByResponse);
                            }
                            else
                            {
                                var error = $"Authorize.NET: Customer Profile Creation Failed, Error Code: " + response.messages.message[0].code +
                                    ", Error message: " + response.messages.message[0].text;
                                await _logger.ErrorAsync(error, customer: customer);
                                resultModel.Errors.Add(error);
                            }
                        }
                    }
                    else
                    {
                        if (controller.GetErrorResponse().messages.message.Length > 0)
                        {
                            var error = $"Authorize.NET: Customer Profile Creation Failed, Error Code: " + controller.GetErrorResponse().messages.message[0].code +
                                ", Error message: " + controller.GetErrorResponse().messages.message[0].text;
                            await _logger.ErrorAsync(error, customer: customer);
                            resultModel.Errors.Add(error);
                        }
                        else
                        {
                            await _logger.ErrorAsync($"Authorize.NET: Null Response", customer: customer);
                            resultModel.Errors.Add($"Authorize.NET: Null Response");
                        }
                    }
                }
                else
                {
                    var request = new createCustomerProfileRequest { profile = customerProfile, validationMode = validationMode };
                    // instantiate the controller that will call the service
                    var controller = new createCustomerProfileController(request);
                    controller.Execute();

                    // get the response from the service (errors contained if any)
                    createCustomerProfileResponse response = controller.GetApiResponse();
                    // validate response 
                    if (response != null)
                    {
                        if (response.messages.resultCode == messageTypeEnum.Ok)
                        {
                            if (response.messages.message != null)
                            {
                                var customerCardDetailAuthorizeInfo = new CustomerCardDetailAuthorizeInfo()
                                {
                                    CustomerId = customer.Id,
                                    MerchantAccountId = merchantAccount.Id,
                                    CIMProfileId = response.customerProfileId,
                                    CIMPaymentProfileId = response.customerPaymentProfileIdList[0],
                                    CIMShippingProfileId = response.customerShippingAddressIdList[0],
                                };
                                authorizeInfoList.Add(customerCardDetailAuthorizeInfo);
                            }
                        }
                        else
                        {
                            if (response.messages.message[0].code == "E00039")
                            {
                                // checking the customer profile id in duplicate error code , use foreach loop if more than one integre values exist
                                var customerProfileIds = GetNumberFromString(response.messages.message[0].text);
                                if (customerProfileIds.Count() > 0)
                                {
                                    var customerProfileFound = false;
                                    foreach (var customerProfileId in customerProfileIds)
                                    {
                                        // verifying the number if it's customer profile
                                        var customerProfileExist = await GetCustomerProfile(merchantAccount, customerProfileId.ToString());
                                        if (customerProfileExist)
                                        {
                                            customerProfileFound = true;
                                            var requestPaymentProfile = new createCustomerPaymentProfileRequest
                                            {
                                                customerProfileId = customerProfileId.ToString(),
                                                paymentProfile = ccPaymentProfile,
                                                validationMode = validationMode
                                            };
                                            // instantiate the controller that will call the service
                                            var controllerPaymentProfile = new createCustomerPaymentProfileController(requestPaymentProfile);
                                            controllerPaymentProfile.Execute();

                                            // get the response from the service (errors contained if any)
                                            createCustomerPaymentProfileResponse responsePaymentProfile = controllerPaymentProfile.GetApiResponse();
                                            // validate response 
                                            if (responsePaymentProfile != null)
                                            {
                                                if (responsePaymentProfile.messages.resultCode == messageTypeEnum.Ok)
                                                {
                                                    if (responsePaymentProfile.messages.message != null)
                                                    {
                                                        var customerCardDetailAuthorizeInfo = new CustomerCardDetailAuthorizeInfo()
                                                        {
                                                            CustomerId = customer.Id,
                                                            MerchantAccountId = merchantAccount.Id,
                                                            CIMProfileId = responsePaymentProfile.customerProfileId,
                                                            CIMPaymentProfileId = responsePaymentProfile.customerPaymentProfileId,
                                                            //CIMShippingProfileId = existingAuthorizeInfo.CIMShippingProfileId,
                                                        };
                                                        authorizeInfoList.Add(customerCardDetailAuthorizeInfo);
                                                    }
                                                }
                                                else
                                                {
                                                    // if customer payment profile is duplicate then check in database and pick the detail so that we can update for customer
                                                    if (responsePaymentProfile.messages.message[0].code == "E00039")
                                                    {
                                                        var existingAuthorizeInfoByResponse = await _authorizeNetService.GetCustomerCardDetailAuthorizeInfoByCIM(responsePaymentProfile.customerProfileId, responsePaymentProfile.customerPaymentProfileId);
                                                        if (existingAuthorizeInfoByResponse == null)
                                                        {
                                                            existingAuthorizeInfoByResponse = new CustomerCardDetailAuthorizeInfo()
                                                            {
                                                                CustomerId = customer.Id,
                                                                MerchantAccountId = merchantAccount.Id,
                                                                CIMProfileId = responsePaymentProfile.customerProfileId,
                                                                CIMPaymentProfileId = responsePaymentProfile.customerPaymentProfileId,
                                                                //CIMShippingProfileId = existingAuthorizeInfo.CIMShippingProfileId,
                                                            };
                                                        }

                                                        authorizeInfoList.Add(existingAuthorizeInfoByResponse);
                                                    }
                                                    else
                                                    {
                                                        var error = $"Authorize.NET: Customer Profile Creation Failed, Error Code: " + responsePaymentProfile.messages.message[0].code +
                                                            ", Error message: " + responsePaymentProfile.messages.message[0].text;
                                                        await _logger.ErrorAsync(error, customer: customer);
                                                        resultModel.Errors.Add(error);
                                                    }
                                                }
                                            }
                                            else
                                            {
                                                if (controllerPaymentProfile.GetErrorResponse().messages.message.Length > 0)
                                                {
                                                    var error = $"Authorize.NET: Customer Profile Creation Failed, Error Code: " + controllerPaymentProfile.GetErrorResponse().messages.message[0].code +
                                                        ", Error message: " + controllerPaymentProfile.GetErrorResponse().messages.message[0].text;
                                                    await _logger.ErrorAsync(error, customer: customer);
                                                    resultModel.Errors.Add(error);
                                                }
                                                else
                                                {
                                                    await _logger.ErrorAsync($"Authorize.NET: Null Response", customer: customer);
                                                    resultModel.Errors.Add($"Authorize.NET: Null Response");
                                                }
                                            }
                                        }
                                    }

                                    if (!customerProfileFound)
                                    {
                                        var error = $"Authorize.NET: Customer Profile Creation Failed, Error Code: " + response.messages.message[0].code +
                                        ", Error message: " + response.messages.message[0].text;
                                        await _logger.ErrorAsync(error, customer: customer);
                                        resultModel.Errors.Add(error);
                                    }
                                }
                            }
                            else
                            {
                                var error = $"Authorize.NET: Customer Profile Creation Failed, Error Code: " + response.messages.message[0].code +
                                    ", Error message: " + response.messages.message[0].text;
                                await _logger.ErrorAsync(error, customer: customer);
                                resultModel.Errors.Add(error);
                            }
                        }
                    }
                    else
                    {
                        if (controller.GetErrorResponse().messages.message.Length > 0)
                        {
                            var error = $"Authorize.NET: Customer Profile Creation Failed, Error Code: " + controller.GetErrorResponse().messages.message[0].code +
                                ", Error message: " + controller.GetErrorResponse().messages.message[0].text;
                            await _logger.ErrorAsync(error, customer: customer);
                            resultModel.Errors.Add(error);
                        }
                        else
                        {
                            _logger.Error($"Authorize.NET: Null Response");
                            resultModel.Errors.Add($"Authorize.NET: Null Response");
                        }
                    }
                }

                //activity log
                //_customerActivityService.InsertActivity("EditMessageTemplate",
                //    string.Format(await _localizationService.GetResourceAsync("ActivityLog.EditMessageTemplate"), messageTemplate.Id), messageTemplate);
            }

            if (resultModel.Errors.Count() == 0)
            {
                var cardNumber = customerCardDetail.CardNumber;
                customerCardDetail.CardNumber = ""; // _encryptionService.EncryptText(creditCard.cardNumber);
                customerCardDetail.MaskedCreditCardFirstSixNumber = firstSixDigits;
                customerCardDetail.MaskedCreditCardNumber = lastFourDigits;
                customerCardDetail.CardCvv2 = "";
                //CardExpirationMonth = model.ExpireMonth,
                //CardExpirationYear = model.ExpireYear,
                //CardName = model.CardholderName,
                //CardCvv2 = model.CardCode,
                customerCardDetail.CardType = GetCreditCardType(creditCard.cardNumber);

                // assigning expire detail id to use for transaction expie period
                var cardTypeId = (int)Enum.Parse(typeof(CreditCardsTypes), customerCardDetail.CardType);
                var cardExpireDetail = await _authorizeNetService.GetCardSequenceByCardNumber(cardTypeId, creditCard.cardNumber);
                if (cardExpireDetail != null)
                    customerCardDetail.CardTransactionExpireDetailId = cardExpireDetail.Id;

                CustomerCardDetail customerCardDetailObj = null;

                //checking the existing customer data to avoid duplicate card detail
                var customerAuthorizeInfoObj = authorizeInfoList.Where(x => x.Id > 0 && x.CustomerId == customer.Id).FirstOrDefault();
                if (customerAuthorizeInfoObj != null && customerAuthorizeInfoObj.CustomerCardDetailId > 0)
                {
                    customerCardDetailObj = await _authorizeNetService.GetCustomerCardDetailById(customerAuthorizeInfoObj.CustomerCardDetailId);
                    if (customerCardDetailObj != null)
                    {
                        customerCardDetailObj.CardTransactionExpireDetailId = customerCardDetail.CardTransactionExpireDetailId;
                        customerCardDetailObj.MaskedCreditCardFirstSixNumber = customerCardDetail.MaskedCreditCardFirstSixNumber;
                        customerCardDetailObj.MaskedCreditCardNumber = customerCardDetail.MaskedCreditCardNumber;
                        customerCardDetailObj.CardType = customerCardDetail.CardType;
                        customerCardDetailObj.CardStatusId = (int)CustomerCardDetailStatus.Good;

                        await _authorizeNetService.UpdateCustomerCardDetail(customerCardDetailObj);
                    }
                }
                else
                {
                    customerCardDetail.CardStatusId = (int)CustomerCardDetailStatus.Good;
                    await _authorizeNetService.InsertCustomerCardDetail(customerCardDetail);
                    customerCardDetailObj = customerCardDetail;
                }

                foreach (var authorizeInfo in authorizeInfoList)
                {
                    // checking if authorize info already exist but not with current customer. Then save for this customer as new entry
                    if (authorizeInfo.Id > 0 && authorizeInfo.CustomerId != customer.Id)
                    {
                        var authorizeInfoObj = new CustomerCardDetailAuthorizeInfo()
                        {
                            CustomerId = customer.Id,
                            MerchantAccountId = authorizeInfo.MerchantAccountId,
                            CIMProfileId = authorizeInfo.CIMProfileId,
                            CIMPaymentProfileId = authorizeInfo.CIMPaymentProfileId,
                            CIMShippingProfileId = authorizeInfo.CIMShippingProfileId,
                        };
                        authorizeInfo.CustomerCardDetailId = customerCardDetailObj.Id;
                        await _authorizeNetService.InsertCustomerCardDetailAuthorizeInfo(authorizeInfo);
                    }
                    else
                    {
                        if (authorizeInfo.Id > 0)
                        {
                            await _authorizeNetService.UpdateCustomerCardDetailAuthorizeInfo(authorizeInfo);
                        }
                        else
                        {
                            authorizeInfo.CustomerCardDetailId = customerCardDetailObj.Id;
                            await _authorizeNetService.InsertCustomerCardDetailAuthorizeInfo(authorizeInfo);
                        }
                    }
                }

                resultModel.CustomerCardDetail = customerCardDetailObj;
            }

            return resultModel;
        }

        /// <summary>
        /// Update customer profile at authorize .net info at all merchant accounts where card detail exist
        /// </summary>
        /// <param name="customerCardDetail">Send update object with new values where call this method</param>
        /// <returns></returns>
        public async Task<CustomerCardDetailResultModel> UpdateCustomerProfile(CustomerCardDetail customerCardDetail, Address billingAddress)
        {
            var resultModel = new CustomerCardDetailResultModel();

            var merchantAccounts = await _authorizeNetService.GetAllAuthorizeNetMerchantAccounts(active: true);
            var customer = await _customerService.GetCustomerByIdAsync(customerCardDetail.CustomerId);
            var customerCardDetailAuthorizeInfoList = await _authorizeNetService.GetCustomerCardDetailAuthorizeInfosByCardDetailId(customerCardDetail.Id);

            foreach (var merchantAccount in merchantAccounts)
            {
                await PrepareAuthorizeNet(merchantAccount);
                var authorizeInfo = customerCardDetailAuthorizeInfoList.Where(x => x.MerchantAccountId == merchantAccount.Id).FirstOrDefault();
                if (authorizeInfo == null)
                {
                    var createResult = await CreateCustomerProfile(customerCardDetail, customer, billingAddress, merchantAccountId: merchantAccount.Id);
                    resultModel.Errors.AddRange(createResult.Errors);
                }
                else
                {
                    var customerProfile = new customerProfileExType
                    {
                        merchantCustomerId = customerCardDetail.CustomerId.ToString(),
                        //description = "some description",
                        email = customer.Email,
                        customerProfileId = authorizeInfo.CIMProfileId
                    };
                    var request = new updateCustomerProfileRequest { profile = customerProfile };
                    // instantiate the controller that will call the service
                    var controller = new updateCustomerProfileController(request);
                    controller.Execute();

                    // get the response from the service (errors contained if any)
                    var response = controller.GetApiResponse();
                    if (response != null && response.messages.resultCode != messageTypeEnum.Ok)
                    {
                        var error = $"Authorize.NET: Customer Profile Update Failed, Error Code: " + response.messages.message[0].code +
                                ", Error message: " + response.messages.message[0].text;
                        _logger.Error(error);
                        resultModel.Errors.Add(error);
                    }
                }
            }

            return resultModel;
        }

        /// <summary>
        /// Update customer payment profile at all merchant accounts where card detail exist
        /// </summary>
        /// <param name="customerCardDetail">Send update object with new values where call this method</param>
        /// <param name="customer">Customer object</param>
        /// <returns></returns>
        public async Task<CustomerCardDetailResultModel> UpdateCustomerPaymentProfile(CustomerCardDetail customerCardDetail, Customer customer, Address billingAddress)
        {
            var resultModel = new CustomerCardDetailResultModel();

            var country = await _countryService.GetCountryByIdAsync(billingAddress.CountryId ?? 0);
            if (country == null)
            {
                resultModel.Errors.Add("Country is required for processing the Card detail!");
                return resultModel;
            }

            var merchantAccounts = await _authorizeNetService.GetAllAuthorizeNetMerchantAccounts(active: true);
            var customerCardDetailAuthorizeInfoList = await _authorizeNetService.GetCustomerCardDetailAuthorizeInfosByCardDetailId(customerCardDetail.Id);

            var creditCard = new creditCardType
            {
                cardNumber = customerCardDetail.CardNumber, //"4111111111111111"
                expirationDate = customerCardDetail.CardExpirationMonth + customerCardDetail.CardExpirationYear.ToString().Substring(2, 2), //"1028"
                cardCode = customerCardDetail.CardCvv2
            };

            foreach (var merchantAccount in merchantAccounts)
            {
                await PrepareAuthorizeNet(merchantAccount);
                var validationMode = merchantAccount.UseSandbox ? validationModeEnum.testMode : validationModeEnum.liveMode;
                var authorizeInfo = customerCardDetailAuthorizeInfoList.Where(x => x.MerchantAccountId == merchantAccount.Id).FirstOrDefault();
                if (authorizeInfo == null)
                    continue;

                // standard api call to retrieve response
                var paymentType = new paymentType { Item = creditCard };
                var paymentProfile = new customerPaymentProfileExType
                {
                    billTo = await GetTransactionRequestAddress(billingAddress),
                    payment = paymentType,
                    customerPaymentProfileId = authorizeInfo.CIMPaymentProfileId
                };

                var request = new updateCustomerPaymentProfileRequest
                {
                    customerProfileId = authorizeInfo.CIMProfileId,
                    paymentProfile = paymentProfile,
                    validationMode = validationMode
                };

                // instantiate the controller that will call the service
                var controller = new updateCustomerPaymentProfileController(request);
                controller.Execute();

                // get the response from the service (errors contained if any)
                var response = controller.GetApiResponse();
                if (response != null && response.messages.resultCode != messageTypeEnum.Ok)
                {
                    var error = $"Authorize.NET: Customer Payment Profile Update Failed, Error Code: " + response.messages.message[0].code +
                        ", Error message: " + response.messages.message[0].text;
                    _logger.Error(error);
                    resultModel.Errors.Add(error);
                }
            }

            if (resultModel.Errors.Count() == 0)
            {
                var cardNumber = customerCardDetail.CardNumber;
                customerCardDetail.CardNumber = ""; // _encryptionService.EncryptText(creditCard.cardNumber);
                customerCardDetail.CardCvv2 = "";

                var firstSixDigits = creditCard.cardNumber.Substring(0, 6);
                var isFirstSixDigs = int.TryParse(firstSixDigits, out int firstSixDigs);
                if (isFirstSixDigs)
                    customerCardDetail.MaskedCreditCardFirstSixNumber = _encryptionService.EncryptText(CommonHelper.GetFirstSixDigitsOfCard(creditCard.cardNumber));

                var lastFourDigits = creditCard.cardNumber.Substring(creditCard.cardNumber.Length - 4, 4);
                var isLastFourDigs = int.TryParse(lastFourDigits, out int lastFourDigs);
                if (isLastFourDigs)
                    customerCardDetail.MaskedCreditCardNumber = _encryptionService.EncryptText(CommonHelper.GetLastFourDigitsOfCard(creditCard.cardNumber));

                //customerCardDetail.CardExpirationMonth = model.ExpireMonth;
                //customerCardDetail.CardExpirationYear = model.ExpireYear;
                //customerCardDetail.CardName = model.CardholderName;
                //customerCardDetail.CardCvv2 = model.CardCode;
                if (isFirstSixDigs && isLastFourDigs)
                    customerCardDetail.CardType = GetCreditCardType(creditCard.cardNumber);

                await _authorizeNetService.UpdateCustomerCardDetail(customerCardDetail);
                resultModel.CustomerCardDetail = customerCardDetail;
            }

            return resultModel;
        }

        /// <summary>
        /// Process a payment
        /// </summary>
        /// <param name="processPaymentRequest">Payment info required for an order processing</param>
        /// <returns>Process payment result</returns>
        public async Task<ProcessPaymentResult> ProcessPaymentAsync(ProcessPaymentRequest processPaymentRequest)
        {
            var result = new ProcessPaymentResult();
            try
            {
                var merchantAccount = await PrepareAuthorizeNet();
                result = await ProcessPaymentWithMerchantAccount(processPaymentRequest, merchantAccount);
            }
            catch (Exception ex)
            {
                _logger.Error(string.IsNullOrEmpty(ex.Message) ? "Authorize net error." : ex.Message, ex);
                result.Errors.Add(ex.Message);
            }
            return result;
        }

        /// <summary>
        /// Process a payment with given merchant account
        /// </summary>
        /// <param name="processPaymentRequest">Payment info required for an order processing</param>
        /// <param name="merchantAccount">Merchant Account to proscess payment</param>
        /// <returns>Process payment result</returns>
        public async Task<ProcessPaymentResult> ProcessPaymentWithMerchantAccount(ProcessPaymentRequest processPaymentRequest, AuthorizeNetMerchantAccount merchantAccount)
        {
            var result = new ProcessPaymentResult();

            var currentCustomer = await _workContext.GetCurrentCustomerAsync();
            var isCurrentAdmin = await _customerService.IsAdminAsync(currentCustomer);
            var customer = await _customerService.GetCustomerByIdAsync(processPaymentRequest.CustomerId);

            int paymentTransactionTypeId = 0;
            if (processPaymentRequest.CustomValues.TryGetValue("PaymentTransactionTypeId", out var paymentTransactionTypeObj))
            {
                paymentTransactionTypeId = CommonHelper.ConvertToInteger(paymentTransactionTypeObj);
            }

            var warningNumber = 0;
            if (processPaymentRequest.CustomValues.TryGetValue("WarningNumber", out var warningNumberObj))
            {
                warningNumber = CommonHelper.ConvertToInteger(warningNumberObj);
            }

            CustomerAuthorizeTranscation previousTransation = null;
            processPaymentRequest.CustomValues.TryGetValue("AuthorizeTransactionId", out var authorizeTransactionIdObj);
            if (authorizeTransactionIdObj != null)
            {
                var authorizeTransactionId = CommonHelper.ConvertToInteger(authorizeTransactionIdObj);
                if (authorizeTransactionId > 0)
                {
                    previousTransation = await _authorizeNetService.GetCustomerAuthorizeTranscationById(authorizeTransactionId);
                    if (previousTransation != null)
                    {
                        // by passing the check for admin
                        if (previousTransation.TransactionStatusId != (int)AuthorizeTransactionStatus.Reauthorized)
                        {
                            var selectedMerchantAccountId = 0;
                            if (processPaymentRequest.CustomValues.TryGetValue("AvailableMerchantAccountId", out var merchantAccountId))
                            {
                                selectedMerchantAccountId = CommonHelper.ConvertToInteger(merchantAccountId.ToString());
                            }

                            var merchantAccounts = await _authorizeNetService.GetAllAuthorizeNetMerchantAccounts(active: true);
                            if (selectedMerchantAccountId > 0)
                            {
                                if (selectedMerchantAccountId != merchantAccount.Id)
                                {
                                    var newMerchantAccount = merchantAccounts.Where(x => x.Id == selectedMerchantAccountId).FirstOrDefault();
                                    if (newMerchantAccount != null)
                                        merchantAccount = newMerchantAccount;
                                }
                            }
                            else
                            {
                                if (merchantAccount.Id == previousTransation.MerchantAccountId)
                                {
                                    var newMerchantAccount = merchantAccounts.Where(x => x.Id != merchantAccount.Id).FirstOrDefault();
                                    if (newMerchantAccount != null)
                                        merchantAccount = newMerchantAccount;
                                }
                            }
                        }
                    }
                }
            }

            // use other card except the previous one which used before for this re authorize transaction
            await PrepareAuthorizeNet(merchantAccount);
            var request = new createTransactionRequest();

            transactionTypeEnum transactionType;

            switch (merchantAccount.TransactModeId)
            {
                case (int)TransactMode.Authorize:
                    transactionType = transactionTypeEnum.authOnlyTransaction;
                    break;
                case (int)TransactMode.AuthorizeAndCapture:
                    transactionType = transactionTypeEnum.authCaptureTransaction;
                    break;
                default:
                    throw new NopException("Not supported transaction mode");
            }

            if (paymentTransactionTypeId == (int)PaymentTransactionType.ServiceFee)  // we have to authorize and capture at starting it that's why
            {
                transactionType = transactionTypeEnum.authCaptureTransaction;
            }

            Address address = null;

            var customerCardDetailId = 0;
            //try to get previously stored card details
            if (processPaymentRequest.CustomValues.TryGetValue("StoredCardId", out var storedCardId) && !storedCardId.ToString().Equals(Guid.Empty.ToString()))
            {
                var stCardId = CommonHelper.ConvertToInteger(storedCardId);
                var creditCardDetail = await _authorizeNetService.GetCustomerCardDetailById(stCardId);
                if (paymentTransactionTypeId == (int)PaymentTransactionType.CreditCardCollateral) //&& !merchantAccount.UseSandbox // implement this only for case bail amount
                {
                    //check if pending transaction already exist with selected card then ask to enter new card
                    var customerAuthorizeTranscation = await _authorizeNetService.GetCardInUseTransaction(
                        maskedCreditCardNumber: creditCardDetail.MaskedCreditCardNumber,
                        cardType: creditCardDetail.CardType,
                        cardName: creditCardDetail.CardName,
                        cardExpirationMonth: creditCardDetail.CardExpirationMonth,
                        cardExpirationYear: creditCardDetail.CardExpirationYear);

                    if (customerAuthorizeTranscation != null && customerAuthorizeTranscation.TransactionGuid != processPaymentRequest.OrderGuid)
                    {
                        result.Errors.Add(await _localizationService.GetResourceAsync("Plugins.Payments.AuthorizeNet.CardInUse"));
                        return result;
                    }
                }

                if (processPaymentRequest.CaseDetail != null)
                {
                    var note = $"Payment processing initiated using stored card {_encryptionService.DecryptText(creditCardDetail.MaskedCreditCardNumber)} for a transaction {processPaymentRequest.OrderGuid}, Amount: {processPaymentRequest.OrderTotal} by {currentCustomer.Email}.";
                    if (processPaymentRequest.IsRequestByTask)
                    {
                        note = $" Payment processing initiated by scheduled task using stored card ending with {_encryptionService.DecryptText(creditCardDetail.MaskedCreditCardNumber)}, Amount: {processPaymentRequest.OrderTotal}.";
                    }

                    if (previousTransation != null)
                    {
                        note += $" Previous transaction id: {previousTransation.Id}.";
                    }
                    await AddCaseNoteAsync(processPaymentRequest.CaseDetail.Id, note, customer.Id, false);
                }

                //check whether customer exists in card detail
                var authorizeInfos = await _authorizeNetService.GetCustomerCardDetailAuthorizeInfosByCardDetailId(stCardId);
                var authorizeInfo = authorizeInfos.Where(x => x.MerchantAccountId == merchantAccount.Id).FirstOrDefault();

                //use previously stored card to charge
                customerProfilePaymentType profileToCharge = new customerProfilePaymentType
                {
                    customerProfileId = authorizeInfo.CIMProfileId,
                    paymentProfile = new paymentProfile { paymentProfileId = authorizeInfo.CIMPaymentProfileId }
                };

                var transactionRequest = new transactionRequestType
                {
                    transactionType = transactionType.ToString(),
                    amount = Math.Round(processPaymentRequest.OrderTotal, 2),
                    profile = profileToCharge,
                    customerIP = _webHelper.GetCurrentIpAddress(),
                    order = new orderType
                    {
                        //x_invoice_num is 20 chars maximum. hece we also pass x_description
                        invoiceNumber = processPaymentRequest.OrderGuid.ToString().Substring(0, 20),
                        description = $"Full order #{processPaymentRequest.OrderGuid}"
                    }
                };
                request = new createTransactionRequest { transactionRequest = transactionRequest };
                customerCardDetailId = authorizeInfo.CustomerCardDetailId;

                address = await _addressService.GetAddressByIdAsync(creditCardDetail.AddressId);
            }
            else
            {
                //try to get previously stored card details
                if (processPaymentRequest.CustomValues.TryGetValue("AvailableAddressId", out var availableAddressId) && !availableAddressId.ToString().Equals(Guid.Empty.ToString()))
                {
                    address = await _addressService.GetAddressByIdAsync(CommonHelper.ConvertToInteger(availableAddressId));
                }

                //if (address == null)
                //{
                //    address = await _addressService.GetAddressByIdAsync(customer.BillingAddressId ?? 0);
                //    if (merchantAccount.UseShippingAddressAsBilling && customer.ShippingAddressId.HasValue)
                //        address = await _addressService.GetAddressByIdAsync(customer.ShippingAddressId ?? 0);
                //}

                var lastFourDigits = CommonHelper.GetLastFourDigitsOfCard(processPaymentRequest.CreditCardNumber);

                if (paymentTransactionTypeId == (int)PaymentTransactionType.CreditCardCollateral) //&& !merchantAccount.UseSandbox // implement this only for case bail amount
                {
                    var creditCardType = GetCreditCardType(processPaymentRequest.CreditCardNumber);
                    var cardName = GetCreditCardType(processPaymentRequest.CreditCardName);

                    string maskedCreditCardNumber = _encryptionService.EncryptText(lastFourDigits);
                    //check if pending transaction already exist with selected card then ask to enter new card
                    var customerAuthorizeTranscation = await _authorizeNetService.GetCardInUseTransaction(
                        maskedCreditCardNumber: maskedCreditCardNumber,
                        cardType: creditCardType,
                        cardName: processPaymentRequest.CreditCardName,
                        cardExpirationMonth: processPaymentRequest.CreditCardExpireMonth.ToString(),
                        cardExpirationYear: processPaymentRequest.CreditCardExpireYear.ToString());

                    if (customerAuthorizeTranscation != null)
                    {
                        result.Errors.Add(await _localizationService.GetResourceAsync("Plugins.Payments.AuthorizeNet.CardInUse"));
                        return result;
                    }
                }

                if (processPaymentRequest.CaseDetail != null)
                {
                    var note = $"Payment processing initiated using a new card {lastFourDigits} for a transaction {processPaymentRequest.OrderGuid}, Amount: {processPaymentRequest.OrderTotal} by {currentCustomer.Email}.";
                    await AddCaseNoteAsync(processPaymentRequest.CaseDetail.Id, note, customer.Id, false);
                }

                var customerCardDetailObj = new CustomerCardDetail()
                {
                    StoreId = (await _storeContext.GetCurrentStoreAsync()).Id,
                    CustomerId = customer.Id,
                    CardName = processPaymentRequest.CreditCardName,
                    CardNumber = processPaymentRequest.CreditCardNumber,
                    CardCvv2 = processPaymentRequest.CreditCardCvv2,
                    CardExpirationMonth = processPaymentRequest.CreditCardExpireMonth.ToString("00"),
                    CardExpirationYear = processPaymentRequest.CreditCardExpireYear.ToString()
                };

                // creating profile if not exist otherwise update and send back customer card detail profile
                var resultModel = await CreateCustomerProfile(customerCardDetailObj, customer, address); //merchantAccount.Id

                if (resultModel.Errors.Count() == 0)
                {
                    await PrepareAuthorizeNet(merchantAccount);
                    //check whether customer exists in card detail
                    var authorizeInfos = await _authorizeNetService.GetCustomerCardDetailAuthorizeInfosByCardDetailId(resultModel.CustomerCardDetail.Id);
                    var authorizeInfo = authorizeInfos.Where(x => x.MerchantAccountId == merchantAccount.Id).FirstOrDefault();

                    //use previously stored card to charge
                    customerProfilePaymentType profileToCharge = new customerProfilePaymentType
                    {
                        customerProfileId = authorizeInfo.CIMProfileId,
                        paymentProfile = new paymentProfile { paymentProfileId = authorizeInfo.CIMPaymentProfileId }
                    };

                    var transactionRequest = new transactionRequestType
                    {
                        transactionType = transactionType.ToString(),
                        amount = Math.Round(processPaymentRequest.OrderTotal, 2),
                        profile = profileToCharge,
                        customerIP = _webHelper.GetCurrentIpAddress(),
                        order = new orderType
                        {
                            //x_invoice_num is 20 chars maximum. hece we also pass x_description
                            invoiceNumber = processPaymentRequest.OrderGuid.ToString().Substring(0, 20),
                            description = $"Full order #{processPaymentRequest.OrderGuid}"
                        }
                    };
                    request = new createTransactionRequest { transactionRequest = transactionRequest };
                    customerCardDetailId = authorizeInfo.CustomerCardDetailId;
                }
                else
                {
                    result.Errors = resultModel.Errors; // any error at creating the profile
                    return result;
                }
            }

            // instantiate the contoller that will call the service
            var controller = new createTransactionController(request);
            controller.Execute();

            // get the response from the service (errors contained if any)
            var errors = new List<ErrorModel>();
            var response = GetApiResponse(controller, errors);
            result.Errors = errors.Select(x => x.Error).ToList();

            //validate
            if (response == null)
            {
                // in case transaction got error and transaction was done by task we will update warning number and mark active = false
                if (previousTransation != null && warningNumber == (int)WarningNumber.Third)
                {
                    var caseDetailCardPayment = await _caseService.GetCaseDetailCreditCardPaymentByGuid(previousTransation.TransactionGuid);
                    if (caseDetailCardPayment != null && caseDetailCardPayment.PaymentStatus != PaymentStatus.Voided)
                    {
                        caseDetailCardPayment.PaymentStatusId = (int)PaymentStatus.VoidFailed;
                        await _caseService.UpdateCaseDetailCreditCardPayment(caseDetailCardPayment);
                    }

                    previousTransation.Active = false;
                    previousTransation.TransactionStatusId = (int)AuthorizeTransactionStatus.Expired;
                    previousTransation.WarningNumber = warningNumber;
                    await _authorizeNetService.UpdateCustomerAuthorizeTranscation(previousTransation);
                }

                return result;
            }

            var transactionModeId = merchantAccount.TransactModeId;
            if (paymentTransactionTypeId == (int)PaymentTransactionType.ServiceFee) // we have to authorize and capture at starting it that's why
                transactionModeId = (int)TransactMode.AuthorizeAndCapture;

            if (transactionModeId == (int)TransactMode.Authorize)
            {
                result.AuthorizationTransactionId = response.transactionResponse.transId;
                result.AuthorizationTransactionCode =
                    $"{response.transactionResponse.transId},{response.transactionResponse.authCode}";
            }
            else if (transactionModeId == (int)TransactMode.AuthorizeAndCapture)
                result.CaptureTransactionId =
                    $"{response.transactionResponse.transId},{response.transactionResponse.authCode}";

            result.AuthorizationTransactionResult =
                $"Approved ({response.transactionResponse.responseCode}: {response.transactionResponse.messages[0].description})";
            result.AvsResult = response.transactionResponse.avsResultCode;
            result.NewPaymentStatus = transactionModeId == (int)TransactMode.Authorize ? PaymentStatus.Authorized : PaymentStatus.Paid;

            var authorizeTransactionInfo = new CustomerAuthorizeTranscation()
            {
                TransactionGuid = processPaymentRequest.OrderGuid,
                MerchantAccountId = merchantAccount.Id,
                CustomerId = customer.Id,
                BillingAddressId = address != null ? address.Id : 0,
                CustomerCardDetailId = customerCardDetailId,
                CIMProfileId = request.transactionRequest.profile.customerProfileId,
                CIMPaymentProfileId = request.transactionRequest.profile.paymentProfile.paymentProfileId,
                AuthorizationTransactionId = result.AuthorizationTransactionId,
                AuthorizationTransactionCode = result.AuthorizationTransactionCode,
                CaptureTransactionId = result.CaptureTransactionId,
                AuthorizationTransactionResult = result.AuthorizationTransactionResult,
                AuthorizedAmount = processPaymentRequest.OrderTotal,
                TransactionTypeId = paymentTransactionTypeId,
                PendingValidDaysUpdateOn = DateTime.UtcNow,
                Active = true
            };

            var customerCardDetail = await _authorizeNetService.GetCustomerCardDetailById(customerCardDetailId);
            if (customerCardDetail != null)
            {
                var cardTransactionExpireDetail = await _authorizeNetService.GetCardTransactionExpireDetailById(customerCardDetail.CardTransactionExpireDetailId);
                if (cardTransactionExpireDetail != null)
                {
                    authorizeTransactionInfo.ValidDays = cardTransactionExpireDetail.Days;
                    authorizeTransactionInfo.PendingValidDays = cardTransactionExpireDetail.Days;

                    var cardExpireDate = new DateTime(CommonHelper.ConvertToInteger(customerCardDetail.CardExpirationYear), CommonHelper.ConvertToInteger(customerCardDetail.CardExpirationMonth),
                        DateTime.DaysInMonth(CommonHelper.ConvertToInteger(customerCardDetail.CardExpirationYear), CommonHelper.ConvertToInteger(customerCardDetail.CardExpirationMonth)));

                    var expireInDays = (cardExpireDate.Date - DateTime.UtcNow.Date).TotalDays;
                    if (expireInDays < authorizeTransactionInfo.ValidDays)
                    {
                        authorizeTransactionInfo.ValidDays = (int)expireInDays;
                        authorizeTransactionInfo.PendingValidDays = (int)expireInDays;
                    }
                }
                else
                {
                    authorizeTransactionInfo.ValidDays = _caseSettings.DefaultTransactionExpireDays;
                    authorizeTransactionInfo.PendingValidDays = _caseSettings.DefaultTransactionExpireDays;
                }
            }

            if (transactionModeId == (int)TransactMode.AuthorizeAndCapture)
            {
                authorizeTransactionInfo.TransactionStatusId = (int)AuthorizeTransactionStatus.Completed;
            }
            else if (transactionModeId == (int)TransactMode.Authorize)
            {
                authorizeTransactionInfo.TransactionStatusId = (int)AuthorizeTransactionStatus.Processing;
            }
            //authorizeTransactionInfo.AuthorizedOnUtc = (int)AuthorizeTransactionStatus.Processing;

            await _authorizeNetService.InsertCustomerAuthorizeTranscation(authorizeTransactionInfo);

            if (previousTransation != null)
            {
                var caseDetailCardPayment = await _caseService.GetCaseDetailCreditCardPaymentByGuid(previousTransation.TransactionGuid);
                if (caseDetailCardPayment != null && caseDetailCardPayment.PaymentStatus != PaymentStatus.Voided)
                {
                    caseDetailCardPayment.PaymentStatusId = (int)PaymentStatus.VoidFailed;
                    await _caseService.UpdateCaseDetailCreditCardPayment(caseDetailCardPayment);
                }

                previousTransation.TransactionStatusId = (int)AuthorizeTransactionStatus.Reauthorized;
                previousTransation.Active = false;
                await _authorizeNetService.UpdateCustomerAuthorizeTranscation(previousTransation);
            }
            else
            {
                if (processPaymentRequest.CaseDetail != null)
                {
                    var existingExpiredActiveTrans = await _authorizeNetService.GetAllCustomerAuthorizeTransactions(caseDetailId: processPaymentRequest.CaseDetail.Id,
                        transactionStatusId: (int)AuthorizeTransactionStatus.Expired, overrideActive: true);
                    if (existingExpiredActiveTrans.Any())
                    {
                        foreach (var transaction in existingExpiredActiveTrans)
                        {
                            transaction.Active = false;
                            await _authorizeNetService.UpdateCustomerAuthorizeTranscation(transaction);
                        }

                        var note = $"Previous expired transaction(s) with id(s) {string.Join(",", existingExpiredActiveTrans.Select(x => x.Id))} are marked as inactive as new transaction is processed for this case.";
                        await _caseService.InsertCaseDetailNote(new CaseDetailNote
                        {
                            CaseDetailId = processPaymentRequest.CaseDetail.Id,
                            Note = note,
                            CreatedBy = customer.Id,
                            SystemGenerated = true,
                            CreatedOnUtc = DateTime.UtcNow
                         });
                    }
                }
            }

            // need to set expire previous transaction 
            // can check at capture if transaction expire then pick other based on guid who is active in this we can avoid calling case object here
            // need to discuss for the email notification do we need to tell him which case payment will expire or not?
            // or we can give a page to admin there he can see every transaction with his status to keep plugin generic for all
            return result;
        }

        /// <summary>
        /// Post process payment (used by payment gateways that require redirecting to a third-party URL)
        /// </summary>
        /// <param name="postProcessPaymentRequest">Payment info required for an order processing</param>
        public Task PostProcessPaymentAsync(PostProcessPaymentRequest postProcessPaymentRequest)
        {
            //nothing
            return Task.CompletedTask;
        }

        /// <summary>
        /// Process a payment
        /// </summary>
        /// <param name="processPaymentRequest">Payment info required for an order processing</param>
        /// <returns>Process payment result</returns>
        public async Task<getTransactionDetailsResponse> GetTransactionDetailByAuthorizeNet(string transactionId, int merchantId)
        {
            var response = new getTransactionDetailsResponse();

            try
            {
                var merchantAccount = await _authorizeNetService.GetAuthorizeNetMerchantAccountById(merchantId);
                if (!merchantAccount.Deleted)
                {
                    await PrepareAuthorizeNet(merchantAccount);
                    var request = new getTransactionDetailsRequest { transId = transactionId };

                    // instantiate the contoller that will call the service
                    var controller = new getTransactionDetailsController(request);
                    controller.Execute();

                    // get the response from the service (errors contained if any)
                    response = controller.GetApiResponse();
                }
            }
            catch (Exception ex)
            {
                await _logger.InsertLogAsync(Core.Domain.Logging.LogLevel.Error, "Error calling authorize .net", ex.ToString());
            }

            return response;
        }

        /// <summary>
        /// Returns a value indicating whether payment method should be hidden during checkout
        /// </summary>
        /// <param name="cart">Shoping cart</param>
        /// <returns>true - hide; false - display.</returns>
        public Task<bool> HidePaymentMethodAsync(IList<ShoppingCartItem> cart)
        {
            //you can put any logic here
            //for example, hide this payment method if all products in the cart are downloadable
            //or hide this payment method if current customer is from certain country
            return Task.FromResult(false);
        }

        /// <summary>
        /// Gets additional handling fee
        /// </summary>
        /// <param name="cart">Shoping cart</param>
        /// <returns>Additional handling fee</returns>
        public async Task<decimal> GetAdditionalHandlingFeeAsync(IList<ShoppingCartItem> cart)
        {
            var merchantAccount = await PrepareAuthorizeNet();
            var result = await _orderTotalCalculationService.CalculatePaymentAdditionalFeeAsync(cart,
                merchantAccount.AdditionalFee, merchantAccount.AdditionalFeePercentage);
            return result;
        }

        /// <summary>
        /// Captures payment
        /// </summary>
        /// <param name="capturePaymentRequest">Capture payment request</param>
        /// <returns>Capture payment result</returns>
        public async Task<CapturePaymentResult> CaptureAsync(CapturePaymentRequest capturePaymentRequest)
        {
            var result = new CapturePaymentResult();

            var authorizeTransactionInfo = await _authorizeNetService.GetCustomerAuthorizeTranscation(authorizationTransactionCode: capturePaymentRequest.Order.AuthorizationTransactionCode);

            var merchantAccount = await _authorizeNetService.GetAuthorizeNetMerchantAccountById(authorizeTransactionInfo.MerchantAccountId);
            await PrepareAuthorizeNet(merchantAccount);

            var codes = capturePaymentRequest.Order.AuthorizationTransactionCode.Split(',');
            var transactionRequest = new transactionRequestType
            {
                transactionType = transactionTypeEnum.priorAuthCaptureTransaction.ToString(),
                amount = Math.Round(capturePaymentRequest.Order.OrderTotal, 2),
                refTransId = codes[0],
                currencyCode = (await _currencyService.GetCurrencyByIdAsync(_currencySettings.PrimaryStoreCurrencyId)).CurrencyCode,
            };

            var request = new createTransactionRequest { transactionRequest = transactionRequest };

            // instantiate the contoller that will call the service
            var controller = new createTransactionController(request);
            controller.Execute();

            // get the response from the service (errors contained if any)
            var errors = new List<ErrorModel>();
            var response = GetApiResponse(controller, errors);
            result.Errors = errors.Select(x => x.Error).ToList();

            //validate
            if (response == null)
                return result;

            result.CaptureTransactionId =
                $"{response.transactionResponse.transId},{response.transactionResponse.authCode}";
            result.CaptureTransactionResult =
                $"Approved ({response.transactionResponse.responseCode}: {response.transactionResponse.messages[0].description})";
            result.NewPaymentStatus = PaymentStatus.Paid;

            //update the transaction history record
            authorizeTransactionInfo.CaptureTransactionId = result.CaptureTransactionId;
            authorizeTransactionInfo.CaptureTransactionResult = result.CaptureTransactionResult;
            authorizeTransactionInfo.TransactionStatusId = (int)AuthorizeTransactionStatus.Completed;
            await _authorizeNetService.UpdateCustomerAuthorizeTranscation(authorizeTransactionInfo);

            return result;
        }

        /// <summary>
        /// Refunds a payment
        /// </summary>
        /// <param name="refundPaymentRequest">Request</param>
        /// <returns>Result</returns>
        public async Task<RefundPaymentResult> RefundAsync(RefundPaymentRequest refundPaymentRequest)
        {
            var result = new RefundPaymentResult();

            await PrepareAuthorizeNet();

            var maskedCreditCardNumberDecrypted = _encryptionService.DecryptText(refundPaymentRequest.Order.MaskedCreditCardNumber);

            if (string.IsNullOrEmpty(maskedCreditCardNumberDecrypted) || maskedCreditCardNumberDecrypted.Length < 4)
            {
                result.AddError("Last four digits of Credit Card Not Available");
                return result;
            }

            var lastFourDigitsCardNumber = maskedCreditCardNumberDecrypted.Substring(maskedCreditCardNumberDecrypted.Length - 4);
            var creditCard = new creditCardType
            {
                cardNumber = lastFourDigitsCardNumber,
                expirationDate = "XXXX"
            };

            var codes = (string.IsNullOrEmpty(refundPaymentRequest.Order.CaptureTransactionId) ? refundPaymentRequest.Order.AuthorizationTransactionCode : refundPaymentRequest.Order.CaptureTransactionId).Split(',');
            var transactionRequest = new transactionRequestType
            {
                transactionType = transactionTypeEnum.refundTransaction.ToString(),
                amount = Math.Round(refundPaymentRequest.AmountToRefund, 2),
                refTransId = codes[0],
                currencyCode = (await _currencyService.GetCurrencyByIdAsync(_currencySettings.PrimaryStoreCurrencyId)).CurrencyCode,

                order = new orderType
                {
                    //x_invoice_num is 20 chars maximum. hece we also pass x_description
                    invoiceNumber = refundPaymentRequest.Order.OrderGuid.ToString().Substring(0, 20),
                    description = $"Full order #{refundPaymentRequest.Order.OrderGuid}"
                },

                payment = new paymentType { Item = creditCard }
            };

            var request = new createTransactionRequest { transactionRequest = transactionRequest };

            // instantiate the contoller that will call the service
            var controller = new createTransactionController(request);
            controller.Execute();

            var errors = new List<ErrorModel>();
            var response = GetApiResponse(controller, errors);
            result.Errors = errors.Select(x => x.Error).ToList();

            if (response == null)
                return result;

            result.NewPaymentStatus = PaymentStatus.PartiallyRefunded;

            return result;
        }

        /// <summary>
        /// Voids a payment
        /// </summary>
        /// <param name="voidPaymentRequest">Request</param>
        /// <returns>Result</returns>
        public async Task<VoidPaymentResult> VoidAsync(VoidPaymentRequest voidPaymentRequest)
        {
            var result = new VoidPaymentResult();

            try
            {
                var transactionId = string.Empty;

                CustomerAuthorizeTranscation transaction = null;
                if (voidPaymentRequest.Order != null)
                {
                    transactionId = string.IsNullOrEmpty(voidPaymentRequest.Order.CaptureTransactionId) ? voidPaymentRequest.Order.AuthorizationTransactionId : voidPaymentRequest.Order.CaptureTransactionId;
                    await PrepareAuthorizeNet();
                }
                else
                {
                    if (voidPaymentRequest.CaseDetailCreditCardPayment != null)
                    {
                        transaction = await _authorizeNetService.GetCustomerAuthorizeTranscationByGuid(voidPaymentRequest.CaseDetailCreditCardPayment.CreditCardPaymentGuid);
                    }
                    else
                    {
                        transaction = await _authorizeNetService.GetCustomerAuthorizeTranscationById(voidPaymentRequest.CustomerAuthorizeTranscationId);
                    }

                    if (transaction == null)
                    {
                        result.AddError("No transaction found to void.");
                        return result;
                    }

                    var merchantAccount = await _authorizeNetService.GetAuthorizeNetMerchantAccountById(transaction.MerchantAccountId);
                    await PrepareAuthorizeNet(merchantAccount);

                    transactionId = string.IsNullOrEmpty(transaction.CaptureTransactionId) ? transaction.AuthorizationTransactionId : transaction.CaptureTransactionId;
                }

                var transactionRequest = new transactionRequestType
                {
                    transactionType = transactionTypeEnum.voidTransaction.ToString(),
                    refTransId = transactionId,
                };

                var request = new createTransactionRequest { transactionRequest = transactionRequest };

                // instantiate the contoller that will call the service
                var controller = new createTransactionController(request);
                controller.Execute();

                var errors = new List<ErrorModel>();
                var response = GetApiResponse(controller, errors);
                result.Errors = errors.Where(x => x.Code != AuthorizeNetDefaults.TransactionNotFoundCode
                    && x.Code != AuthorizeNetDefaults.TransactionAlreadyVoidedCode).Select(x => x.Error).ToList();

                //validate
                if (response == null)
                {
                    if (result.Errors.Count() > 0)
                        return result;
                }

                result.NewPaymentStatus = PaymentStatus.Voided;

                // update the transaction history record on demand
                if (voidPaymentRequest.CustomerAuthorizeTranscationId > 0 && transaction != null)
                {
                    var creditCardPayment = await _caseService.GetCaseDetailCreditCardPaymentByGuid(transaction.TransactionGuid);
                    if (creditCardPayment != null)
                    {
                        creditCardPayment.PaymentStatusId = (int)PaymentStatus.Voided;
                        await _caseService.UpdateCaseDetailCreditCardPayment(creditCardPayment);

                        transaction.Active = false;
                        transaction.TransactionStatusId = (int)AuthorizeTransactionStatus.Expired;
                        await _authorizeNetService.UpdateCustomerAuthorizeTranscation(transaction);

                        var note = $"{(await _workContext.GetCurrentCustomerAsync()).Email} marked transaction #{transaction.Id} as voided successfully.";
                        await AddCaseNoteAsync(creditCardPayment.CaseDetailId, note, (await _workContext.GetCurrentCustomerAsync()).Id, false);
                    }
                }
            }
            catch (Exception ex)
            {
                result.Errors.Add(ex.Message);
            }

            return result;
        }

        /// <summary>
        /// Process recurring payment
        /// </summary>
        /// <param name="processPaymentRequest">Payment info required for an order processing</param>
        /// <returns>Process payment result</returns>
        public Task<ProcessPaymentResult> ProcessRecurringPaymentAsync(ProcessPaymentRequest processPaymentRequest)
        {
            var result = new ProcessPaymentResult();
            return Task.FromResult(result);
        }

        /// <summary>
        /// Process recurring payment
        /// </summary>
        /// <param name="transactionId">AuthorizeNet transaction ID</param>
        public async Task ProcessRecurringPayment(string transactionId)
        {
            await PrepareAuthorizeNet();
            var request = new getTransactionDetailsRequest { transId = transactionId };

            // instantiate the controller that will call the service
            var controller = new getTransactionDetailsController(request);
            controller.Execute();

            // get the response from the service (errors contained if any)
            var response = controller.GetApiResponse();

            if (response == null)
            {
                _logger.Error($"Authorize.NET unknown error (transactionId: {transactionId})");
                return;
            }

            var transaction = response.transaction;
            if (transaction == null)
            {
                _logger.Error($"Authorize.NET: Transaction data is missing (transactionId: {transactionId})");
                return;
            }

            if (transaction.transactionStatus == "refundTransaction")
            {
                return;
            }

            var orderDescriptions = transaction.order.description.Split('#');

            if (orderDescriptions.Length < 2)
            {
                _logger.Error($"Authorize.NET: Missing order GUID (transactionId: {transactionId})");
                return;
            }

            if (orderDescriptions[0].Contains("Full order"))
                return;

            var order = await _orderService.GetOrderByGuidAsync(new Guid(orderDescriptions[1]));
            if (order == null)
            {
                _logger.Error($"Authorize.NET: Order cannot be loaded (order GUID: {orderDescriptions[1]})");
                return;
            }

            var recurringPayments = await _orderService.SearchRecurringPaymentsAsync(initialOrderId: order.Id);

            foreach (var rp in recurringPayments)
            {
                if (response.messages.resultCode == messageTypeEnum.Ok)
                {
                    var recurringPaymentHistory = await _orderService.GetRecurringPaymentHistoryAsync(rp);
                    var orders = (await _orderService.GetOrdersByIdsAsync(recurringPaymentHistory.Select(rph => rph.OrderId).ToArray())).ToList();

                    var transactionsIds = new List<string>();
                    transactionsIds.AddRange(orders.Select(o => o.AuthorizationTransactionId).Where(tId => !string.IsNullOrEmpty(tId)));
                    transactionsIds.AddRange(orders.Select(o => o.CaptureTransactionId).Where(tId => !string.IsNullOrEmpty(tId)));

                    //skip the re-processing of transactions
                    if (transactionsIds.Contains(transactionId))
                        continue;

                    var newPaymentStatus = transaction.transactionType == "authOnlyTransaction" ? PaymentStatus.Authorized : PaymentStatus.Paid;

                    if (recurringPaymentHistory.Count == 0)
                    {
                        //first payment
                        var rph = new RecurringPaymentHistory
                        {
                            RecurringPaymentId = rp.Id,
                            OrderId = order.Id,
                            CreatedOnUtc = DateTime.UtcNow
                        };
                        await _orderService.InsertRecurringPaymentHistoryAsync(rph);

                        var initialOrder = await _orderService.GetOrderByIdAsync(rp.InitialOrderId);
                        if (newPaymentStatus == PaymentStatus.Authorized)
                            initialOrder.AuthorizationTransactionId = transactionId;
                        else
                            initialOrder.CaptureTransactionId = transactionId;

                        await _orderService.UpdateOrderAsync(initialOrder);
                    }
                    else
                    {
                        //next payments
                        var processPaymentResult = new ProcessPaymentResult
                        {
                            NewPaymentStatus = newPaymentStatus
                        };

                        if (newPaymentStatus == PaymentStatus.Authorized)
                            processPaymentResult.AuthorizationTransactionId = transactionId;
                        else
                            processPaymentResult.CaptureTransactionId = transactionId;

                        await _orderProcessingService.ProcessNextRecurringPaymentAsync(rp, processPaymentResult);
                    }
                }
                else
                {
                    var processPaymentResult = new ProcessPaymentResult();
                    processPaymentResult.AuthorizationTransactionId = processPaymentResult.CaptureTransactionId = transactionId;
                    processPaymentResult.RecurringPaymentFailed = true;
                    processPaymentResult.Errors.Add(
                        $"Authorize.Net Error: {response.messages.message[0].code} - {response.messages.message[0].text} (transactionId: {transactionId})");
                    await _orderProcessingService.ProcessNextRecurringPaymentAsync(rp, processPaymentResult);
                }
            }
        }

        /// <summary>
        /// Cancels a recurring payment
        /// </summary>
        /// <param name="cancelPaymentRequest">Request</param>
        /// <returns>Result</returns>
        public async Task<CancelRecurringPaymentResult> CancelRecurringPaymentAsync(CancelRecurringPaymentRequest cancelPaymentRequest)
        {
            var result = new CancelRecurringPaymentResult();
            await PrepareAuthorizeNet();

            var request = new ARBCancelSubscriptionRequest { subscriptionId = cancelPaymentRequest.Order.SubscriptionTransactionId };
            var controller = new ARBCancelSubscriptionController(request);
            controller.Execute();

            var response = controller.GetApiResponse();

            //validate
            if (response != null && response.messages.resultCode == messageTypeEnum.Ok)
                return result;

            if (response != null)
            {
                foreach (var responseMessage in response.messages.message)
                {
                    result.AddError(
                        $"Error processing recurring payment #{responseMessage.code}: {responseMessage.text}");
                }
            }
            else
            {
                result.AddError("Authorize.NET unknown error");
            }

            return result;
        }

        /// <summary>
        /// Gets a value indicating whether customers can complete a payment after order is placed but not completed (for redirection payment methods)
        /// </summary>
        /// <param name="order">Order</param>
        /// <returns>Result</returns>
        public Task<bool> CanRePostProcessPaymentAsync(Order order)
        {
            if (order == null)
                throw new ArgumentNullException(nameof(order));

            //it's not a redirection payment method. So we always return false
            return Task.FromResult(false);
        }

        /// <summary>
        /// Validate payment form
        /// </summary>
        /// <param name="form">The parsed form values</param>
        /// <returns>List of validating errors</returns>
        public async Task<IList<string>> ValidatePaymentFormAsync(IFormCollection form)
        {
            var warnings = new List<string>();

            form.TryGetValue("StoredCardId", out StringValues storedCardId);
            var isStoredCardSelected = !StringValues.IsNullOrEmpty(storedCardId) && !storedCardId.Equals(Guid.Empty.ToString());
            if (!isStoredCardSelected)
            {
                var validator = new PaymentInfoValidator(_localizationService);
                var model = new PaymentInfoModel
                {
                    CardholderName = form["CardholderName"],
                    CardNumber = CommonHelper.CleanCardNumber(form["CardNumber"]),
                    CardCode = form["CardCode"],
                    ExpireMonth = form["ExpireMonth"],
                    ExpireYear = form["ExpireYear"]
                };
                var validationResult = validator.Validate(model);

                if (!validationResult.IsValid)
                    warnings.AddRange(validationResult.Errors.Select(error => error.ErrorMessage));
                else
                {
                    var enteredDate = new DateTime(CommonHelper.ConvertToInteger(model.ExpireYear), CommonHelper.ConvertToInteger(model.ExpireMonth), _authorizeNetPaymentSettings.ExpireDateOfMonth);
                    if (DateTime.UtcNow.Date > enteredDate.Date)
                        warnings.Add(await _localizationService.GetResourceAsync("Plugins.Payments.AuthorizeNet.CardExpireSoon"));
                }
            }
            else
            {
                var cardDetail = await _authorizeNetService.GetCustomerCardDetailById(CommonHelper.ConvertToInteger(storedCardId));
                if (cardDetail == null)
                    warnings.Add(await _localizationService.GetResourceAsync("Plugins.Payments.AuthorizeNet.CardExpireSoon"));

                var enteredDate = new DateTime(CommonHelper.ConvertToInteger(cardDetail.CardExpirationYear), CommonHelper.ConvertToInteger(cardDetail.CardExpirationMonth), _authorizeNetPaymentSettings.ExpireDateOfMonth);
                if (DateTime.UtcNow.Date > enteredDate.Date)
                    warnings.Add(await _localizationService.GetResourceAsync("Plugins.Payments.AuthorizeNet.CardExpireSoon"));
            }

            if (!isStoredCardSelected)
            {
                if (form.TryGetValue("AvailableAddressId", out StringValues availableAddressId) && !StringValues.IsNullOrEmpty(availableAddressId) &&
                    availableAddressId.Equals(Guid.Empty.ToString()))

                {
                    var addressValidator = new AddressValidator(_localizationService, _stateProvinceService, _addressSettings);
                    var addressModel = new AddressModel
                    {
                        FirstName = form["BillingNewAddressAuthorizeNet.FirstName"],
                        LastName = form["BillingNewAddressAuthorizeNet.LastName"],
                        Email = form["BillingNewAddressAuthorizeNet.Email"],
                        Company = form["BillingNewAddressAuthorizeNet.Company"],
                        County = form["BillingNewAddressAuthorizeNet.County"],
                        City = form["BillingNewAddressAuthorizeNet.City"],
                        Address1 = form["BillingNewAddressAuthorizeNet.Address1"],
                        Address2 = form["BillingNewAddressAuthorizeNet.Address2"],
                        ZipPostalCode = form["BillingNewAddressAuthorizeNet.ZipPostalCode"],
                        PhoneNumber = form["BillingNewAddressAuthorizeNet.PhoneNumber"],
                        FaxNumber = form["BillingNewAddressAuthorizeNet.FaxNumber"],
                    };

                    if (form.TryGetValue("BillingNewAddressAuthorizeNet.CountryId", out StringValues countryId)
                        && !StringValues.IsNullOrEmpty(countryId))
                    {
                        addressModel.CountryId = CommonHelper.ConvertToInteger(countryId);
                    }

                    if (form.TryGetValue("BillingNewAddressAuthorizeNet.StateProvinceId", out StringValues stateProvinceId)
                        && !StringValues.IsNullOrEmpty(stateProvinceId))
                    {
                        addressModel.StateProvinceId = CommonHelper.ConvertToInteger(stateProvinceId);
                    }

                    var addressValidationResult = addressValidator.Validate(addressModel);
                    if (!addressValidationResult.IsValid)
                        warnings.AddRange(addressValidationResult.Errors.Select(error => error.ErrorMessage));
                }
            }

            return warnings;
        }

        /// <summary>
        /// Get payment information
        /// </summary>
        /// <param name="form">The parsed form values</param>
        /// <returns>Payment info holder</returns>
        public async Task<ProcessPaymentRequest> GetPaymentInfoAsync(IFormCollection form)
        {
            var paymentInfo = new ProcessPaymentRequest
            {
                //CreditCardType is not used by Authorize.NET
                CreditCardName = form["CardholderName"],
                CreditCardNumber = CommonHelper.CleanCardNumber(form["CardNumber"]),
                CreditCardCvv2 = form["CardCode"]
            };

            var isExpireMonth = int.TryParse(form["ExpireMonth"], out int expireMonth);
            if (isExpireMonth)
                paymentInfo.CreditCardExpireMonth = expireMonth;

            var isExpireYear = int.TryParse(form["ExpireYear"], out int expireYear);
            if (isExpireMonth)
                paymentInfo.CreditCardExpireYear = expireYear;

            if (form.TryGetValue("AvailableMerchantAccountId", out StringValues availableMerchantAccountId) && !StringValues.IsNullOrEmpty(availableMerchantAccountId))
                paymentInfo.CustomValues.Add(new CustomValue("AvailableMerchantAccountId", availableMerchantAccountId.ToString()));

            // First check if stored card is selected
            var isStoredCardSelected = form.TryGetValue("StoredCardId", out StringValues storedCardId)
                && !StringValues.IsNullOrEmpty(storedCardId)
                && !storedCardId.Equals(Guid.Empty.ToString());

            if (isStoredCardSelected)
            {
                // Just pass stored card id and skip address handling completely
                paymentInfo.CustomValues.Add(new CustomValue("StoredCardId", storedCardId.ToString()));
            }
            else
            {
                if (form.TryGetValue("AvailableAddressId", out StringValues availableAddressId)
                    && !StringValues.IsNullOrEmpty(availableAddressId)
                    && !availableAddressId.Equals(Guid.Empty.ToString()))
                {
                    paymentInfo.CustomValues.Add(new CustomValue("AvailableAddressId", availableAddressId.ToString()));
                }
                else
                {
                    var newAddress = new Address
                    {
                        FirstName = form["BillingNewAddressAuthorizeNet.FirstName"],
                        LastName = form["BillingNewAddressAuthorizeNet.LastName"],
                        Email = form["BillingNewAddressAuthorizeNet.Email"],
                        Company = form["BillingNewAddressAuthorizeNet.Company"],
                        County = form["BillingNewAddressAuthorizeNet.County"],
                        City = form["BillingNewAddressAuthorizeNet.City"],
                        Address1 = form["BillingNewAddressAuthorizeNet.Address1"],
                        Address2 = form["BillingNewAddressAuthorizeNet.Address2"],
                        ZipPostalCode = form["BillingNewAddressAuthorizeNet.ZipPostalCode"],
                        PhoneNumber = form["BillingNewAddressAuthorizeNet.PhoneNumber"],
                        FaxNumber = form["BillingNewAddressAuthorizeNet.FaxNumber"],
                    };

                    if (int.TryParse(form["BillingNewAddressAuthorizeNet.CountryId"], out int countryId))
                        newAddress.CountryId = countryId;

                    if (int.TryParse(form["BillingNewAddressAuthorizeNet.StateProvinceId"], out int stateProvinceId))
                        newAddress.StateProvinceId = stateProvinceId;

                    var customer = await _workContext.GetCurrentCustomerAsync();

                    if (int.TryParse(form["AuthorizedCustomerId"], out int authorizedCustomerId)
                        && authorizedCustomerId > 0)
                    {
                        customer = await _customerService.GetCustomerByIdAsync(authorizedCustomerId);
                    }

                    var customerAddresses = await _customerService.GetAddressesByCustomerIdAsync(customer.Id);

                    var address = _addressService.FindAddress(customerAddresses.ToList(),
                        newAddress.FirstName, newAddress.LastName, newAddress.PhoneNumber,
                        newAddress.Email, newAddress.FaxNumber, newAddress.Company,
                        newAddress.Address1, newAddress.Address2, newAddress.City,
                        newAddress.County, newAddress.StateProvinceId, newAddress.ZipPostalCode,
                        newAddress.CountryId, null);

                    if (address == null)
                    {
                        address = newAddress;
                        address.CreatedOnUtc = DateTime.UtcNow;

                        if (address.CountryId == 0)
                            address.CountryId = null;
                        if (address.StateProvinceId == 0)
                            address.StateProvinceId = null;

                        await _addressService.InsertAddressAsync(address);
                        await _customerService.InsertCustomerAddressAsync(customer, address);
                    }

                    customer.BillingAddressId = address.Id;
                    await _customerService.UpdateCustomerAsync(customer);

                    paymentInfo.CustomValues.Add(new CustomValue("AvailableAddressId", address.Id.ToString()));
                }
            }

            return paymentInfo;
        }

        /// <summary>
        /// Gets a view component for displaying plugin in public store ("payment info" checkout step)
        /// </summary>
        /// <param name="viewComponentName">View component name</param>
        public Type GetPublicViewComponent()
        {
            return typeof(AuthorizeNetViewComponent);
        }

        /// <summary>
        /// Gets a payment method description that will be displayed on checkout pages in the public store
        /// </summary>
        /// <remarks>
        /// return description of this payment method to be display on "payment method" checkout step. good practice is to make it localizable
        /// for example, for a redirection payment method, description may be like this: "You will be redirected to PayPal site to complete the payment"
        /// </remarks>
        /// <returns>A task that represents the asynchronous operation</returns>
        public async Task<string> GetPaymentMethodDescriptionAsync()
        {
            return await _localizationService.GetResourceAsync("Plugins.Payments.AuthorizeNet.PaymentMethodDescription");
        }

        /// <summary>
        /// Gets widget zones where this widget should be rendered
        /// </summary>
        /// <returns>Widget zones</returns>
        public Task<IList<string>> GetWidgetZonesAsync()
        {
            return Task.FromResult<IList<string>>(new List<string>
            {
                PublicWidgetZones.AccountNavigationAfter,
                PublicWidgetZones.CaseDetailHeader,
                AdminWidgetZones.DashboardCommonstatisticsAfter,
                AdminWidgetZones.DashboardBottom
            });
        }

        /// <summary>
        /// Gets a type of a view component for displaying widget
        /// </summary>
        /// <param name="widgetZone">Name of the widget zone</param>
        /// <returns>View component type</returns>
        public Type GetWidgetViewComponent(string widgetZone)
        {
            ArgumentNullException.ThrowIfNull(widgetZone);

            return typeof(WidgetsAuthorizeNetViewComponent);
        }

        public override string GetConfigurationPageUrl()
        {
            return $"{_webHelper.GetStoreLocation()}Admin/PaymentAuthorizeNet/Configure";
        }

        /// <summary>
        /// Install plugin
        /// </summary>
        public override async Task InstallAsync()
        {
            //settings
            var settings = new AuthorizeNetPaymentSettings
            {
                ExpireDateOfMonth = 10,
                FirstWarningEmailHours = 8,
                SecondWarningEmailHours = 36,
                ThirdWarningEmailHours = 50,
            };
            await _settingService.SaveSettingAsync(settings);

            #region Tasks

            var task = new ScheduleTask
            {
                Name = "Transaction Status Task run each hour",
                Seconds = 3600,
                Type = AuthorizeNetConstants.ExpireScheduleTaskServiceType,
                Enabled = true,
                StopOnError = false
            };
            await _scheduleTaskService.InsertTaskAsync(task);

            task = new ScheduleTask
            {
                Name = "Card Status Task Run each 7 Hours",
                Seconds = 25200,
                Type = AuthorizeNetConstants.CardStatusTaskServiceType,
                Enabled = true,
                StopOnError = false
            };
            await _scheduleTaskService.InsertTaskAsync(task);

            task = new ScheduleTask
            {
                Name = "Transaction Pending Valid Days Task run each 8 hours",
                Seconds = 28800,
                Type = AuthorizeNetConstants.TransactionPendingValidDaysTaskServiceType,
                Enabled = true,
                StopOnError = false
            };
            await _scheduleTaskService.InsertTaskAsync(task);

            #endregion

            #region Locales

            //locales
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.Notes", "If you're using this gateway, ensure that your primary store currency is supported by Authorize.NET.");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.Fields.UseSandbox", "Use Sandbox");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.Fields.UseSandbox.Hint", "Check to enable Sandbox (testing environment).");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.Fields.UseShippingAddressAsBilling", "Use shipping address.");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.Fields.UseShippingAddressAsBilling.Hint", "Check if you want to use the shipping address as a billing address.");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.Fields.TransactModeValues", "Transaction mode");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.Fields.TransactModeValues.Hint", "Choose transaction mode.");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.Fields.TransactionKey", "Transaction key");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.Fields.TransactionKey.Hint", "Specify transaction key.");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.Fields.LoginId", "Login ID");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.Fields.LoginId.Hint", "Specify login identifier.");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.Fields.AdditionalFee", "Additional fee");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.Fields.AdditionalFee.Hint", "Enter additional fee to charge your customers.");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.Fields.AdditionalFeePercentage", "Additional fee. Use percentage");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.Fields.AdditionalFeePercentage.Hint", "Determines whether to apply a percentage additional fee to the order total. If not enabled, a fixed value is used.");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.Fields.Active", "Active");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.Fields.Active.Hint", "Activate the account");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.Fields.DisplayOrder", "Display Order");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.Fields.DisplayOrder.Hint", "Display Order");

            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.PaymentMethodDescription", "Pay by credit / debit card");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.CustomerCreditCardDetail.Saved", "Customer billing saved successfully!");
            await _localizationService.AddOrUpdateLocaleResourceAsync("plugins.payments.authorizenet.customercreditcarddetaillist", "Billing Information");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.CreditCardDetailList", "Applicant Credit Cards");
            await _localizationService.AddOrUpdateLocaleResourceAsync("plugins.payments.authorizenet.configuration", "Configure Merchant Accounts");
            await _localizationService.AddOrUpdateLocaleResourceAsync("plugins.payments.authorizenet.addrecord", "Add new");

            await _localizationService.AddOrUpdateLocaleResourceAsync("plugins.payments.authorizenet.creditcarddetails", "Applicant Credit Cards");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.CreditCardDetailsList", "Applicant Credit Cards");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.CustomerCreditCardDetails", "Applicant Credit Cards");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.AuthorizeNetMerchantAccounts", "Merchant Accounts");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.AuthorizeTransactions", "Authorize Transactions");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.AuthorizeTransactions.List", "Transactions");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.AuthorizeTransactions.Expired", "Expired Transactions");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.AuthorizeTransactions.NotActive", "Transaction is not active to proceed.");

            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.Fields.StoredCard.SelectCard", "Choose a card");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.Fields.StoredCard.NewCard", "Add a new Card");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.Fields.AvailableAddress", "Billing address");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.Fields.MerchantAccount", "Choose a merchant account");

            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.CardTransactionExpireDetail.Fields.CardName", "Bank Name");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.CardTransactionExpireDetail.Fields.CardName.hint", "Select Bank Name for detail");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.CardTransactionExpireDetail.Fields.Days", "Transaction Expire Days");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.CardTransactionExpireDetail.Fields.Days.hint", "Enter Transaction Expiration Days");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.CardTransactionExpireDetail.Fields.NumberSequence", "Card Number Sequence");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.CardTransactionExpireDetail.Fields.NumberSequence.hint", "Enter Number Sequence");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.CardTransactionExpireDetail.Fields.Active", "Active");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.CardTransactionExpireDetail.Fields.Active.hint", "Active");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.CardTransactionExpireDetail.Fields.CreatedOnUtc", "Created On");

            await _localizationService.AddOrUpdateLocaleResourceAsync("plugins.payments.authorizenet.cardtransactionexpiredetail.days.greaterthan", "Transaction Expire Days must be greater than zero");

            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.CardTransactionExpireDetailList", "Bin Look Up");

            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.CardExpireSoon", "You can use the credit catd it will expire soon. Please use another credit card.");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.CardInUse", "Selected card is already assigned with other case. Please use other card or add new.");

            await _localizationService.AddOrUpdateLocaleResourceAsync("payment.sequencenumber", "Sequence Number");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Payment.AuthorizationDaysLeft", "Authorization days left");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Payment.CustomerName", "Applicant Name");

            await _localizationService.AddOrUpdateLocaleResourceAsync("Payment.List.ApplicantFirstName", "Applicant First Name");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Payment.List.ApplicantFirstName.hint", "Applicant First Name");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Payment.List.ApplicantLastName", "Applicant Last Name");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Payment.List.ApplicantLastName.hint", "Applicant Last Name");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Payment.List.LeaveDaysLeft", "Show All Days Left");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Payment.List.LeaveDaysLeft.hint", "Show All Days Left");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Payment.List.DaysLeft", "Days Left");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Payment.List.DaysLeft.hint", "Days Left");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Payment.List.CardStatus", "Card Status");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Payment.List.CardStatus.hint", "Card Status");

            await _localizationService.AddOrUpdateLocaleResourceAsync("account.customercarddetail", "Billing");
            await _localizationService.AddOrUpdateLocaleResourceAsync("payment.expiremonth", "Expire Date");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Payment.CardStatus", "Card Status");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Admin.Common.ViewApplicant", "Applicant");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Payment.TransactionKey.Required", "Transaction key is required.");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Payment.LoginId.Required", "Login id is required.");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Payment.Address", "Billing address");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Payment.Address.Required", "Billing address is required!");

            await _localizationService.AddOrUpdateLocaleResourceAsync("plugins.payments.authorizenet.customerauthorizetransactions", "My Transactions");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.CustomerAuthorizeTransactions.Detail", "Transactions Details");

            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.AuthorizeTransaction.Fields.ReAuthorizeUrl", "Re Authorize");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.AuthorizeTransaction.Fields.CreatedOnUtc", "Date Created");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.AuthorizeTransaction.Fields.TransactionType", "Transaction Type");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.AuthorizeTransaction.Fields.MaskedCardNumber", "Card Number");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.AuthorizeTransaction.Fields.CustomerFullName", "Customer");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.AuthorizeTransaction.Fields.CaseNumber", "Case Number");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.AuthorizeTransaction.Fields.TransactionStatus", "Status");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.AuthorizeTransaction.Fields.AuthorizedAmount", "Amount");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.AuthorizeTransaction.Fields.UpdatedOnUtc", "Last Updated");

            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.CardTransactionDetail", "Transaction Detail");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.CardTransactionDetail.Fields.CaseNumber", "Case Number");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.CardTransactionDetail.Fields.CaseNumber.hint", "Case Number");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.CardTransactionDetail.Fields.AuthorizedAmount", "Amount");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.CardTransactionDetail.Fields.AuthorizedAmount.hint", "Amount");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.CardTransactionDetail.Fields.TransactionType", "Transaction Type");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.CardTransactionDetail.Fields.TransactionType.hint", "Transaction Type");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.CardTransactionDetail.Fields.StartDate", "Start Date");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.CardTransactionDetail.Fields.StartDate.hint", "Start Date");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.CardTransactionDetail.Fields.EndDate", "End Date");
            await _localizationService.AddOrUpdateLocaleResourceAsync("Plugins.Payments.AuthorizeNet.CardTransactionDetail.Fields.EndDate.hint", "End Date");

            #endregion

            await base.InstallAsync();
        }

        /// <summary>
        /// Uninstall plugin
        /// </summary>
        public override async Task UninstallAsync()
        {
            //settings
            await _settingService.DeleteSettingAsync<AuthorizeNetPaymentSettings>();

            #region Tasks

            var task = await _scheduleTaskService.GetTaskByTypeAsync(AuthorizeNetConstants.ExpireScheduleTaskServiceType);
            if (task != null)
                await _scheduleTaskService.DeleteTaskAsync(task);

            task = await _scheduleTaskService.GetTaskByTypeAsync(AuthorizeNetConstants.CardStatusTaskServiceType);
            if (task != null)
                await _scheduleTaskService.DeleteTaskAsync(task);

            task = await _scheduleTaskService.GetTaskByTypeAsync(AuthorizeNetConstants.TransactionPendingValidDaysTaskServiceType);
            if (task != null)
                await _scheduleTaskService.DeleteTaskAsync(task);

            #endregion

            #region Locales

            //locales
            await _localizationService.DeleteLocaleResourcesAsync("Plugins.Payments.AuthorizeNet");

            await _localizationService.DeleteLocaleResourceAsync("payment.sequencenumber");
            await _localizationService.DeleteLocaleResourceAsync("Payment.AuthorizationDaysLeft");
            await _localizationService.DeleteLocaleResourceAsync("Payment.CustomerName");

            await _localizationService.DeleteLocaleResourceAsync("Payment.List.ApplicantFirstName");
            await _localizationService.DeleteLocaleResourceAsync("Payment.List.ApplicantFirstName.hint");
            await _localizationService.DeleteLocaleResourceAsync("Payment.List.ApplicantLastName");
            await _localizationService.DeleteLocaleResourceAsync("Payment.List.ApplicantLastName.hint");
            await _localizationService.DeleteLocaleResourceAsync("Payment.List.LeaveDaysLeft");
            await _localizationService.DeleteLocaleResourceAsync("Payment.List.LeaveDaysLeft.hint");
            await _localizationService.DeleteLocaleResourceAsync("Payment.List.DaysLeft");
            await _localizationService.DeleteLocaleResourceAsync("Payment.List.DaysLeft.hint");
            await _localizationService.DeleteLocaleResourceAsync("Payment.List.CardStatus");
            await _localizationService.DeleteLocaleResourceAsync("Payment.List.CardStatus.hint");

            await _localizationService.DeleteLocaleResourceAsync("account.customercarddetail");
            await _localizationService.DeleteLocaleResourceAsync("payment.expiremonth");
            await _localizationService.DeleteLocaleResourceAsync("Payment.CardStatus");
            await _localizationService.DeleteLocaleResourceAsync("Payment.TransactionKey.Required");
            await _localizationService.DeleteLocaleResourceAsync("Payment.LoginId.Required");
            await _localizationService.DeleteLocaleResourceAsync("Payment.Address");
            await _localizationService.DeleteLocaleResourceAsync("Payment.Address.Required");

            await _localizationService.DeleteLocaleResourceAsync("Admin.Common.ViewApplicant");

            #endregion

            await base.UninstallAsync();
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets a value indicating whether capture is supported
        /// </summary>
        public bool SupportCapture
        {
            get
            {
                return true;
            }
        }

        /// <summary>
        /// Gets a value indicating whether partial refund is supported
        /// </summary>
        public bool SupportPartiallyRefund
        {
            get
            {
                return true;
            }
        }

        /// <summary>
        /// Gets a value indicating whether refund is supported
        /// </summary>
        public bool SupportRefund
        {
            get
            {
                return true;
            }
        }

        /// <summary>
        /// Gets a value indicating whether void is supported
        /// </summary>
        public bool SupportVoid
        {
            get
            {
                return true;
            }
        }

        /// <summary>
        /// Gets a recurring payment type of payment method
        /// </summary>
        public RecurringPaymentType RecurringPaymentType
        {
            get
            {
                return RecurringPaymentType.Automatic;
            }
        }

        /// <summary>
        /// Gets a payment method type
        /// </summary>
        public PaymentMethodType PaymentMethodType
        {
            get
            {
                return PaymentMethodType.Standard;
            }
        }

        /// <summary>
        /// Gets a value indicating whether we should display a payment information page for this plugin
        /// </summary>
        public bool SkipPaymentInfo
        {
            get
            {
                return false;
            }
        }

        /// <summary>
        /// Gets a value indicating whether to hide this plugin on the widget list page in the admin area
        /// </summary>
        public bool HideInWidgetList => false;

        #endregion
    }
}