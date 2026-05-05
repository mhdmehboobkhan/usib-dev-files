using Microsoft.AspNetCore.Http;
using Nop.Core;
using Nop.Core.Domain.Cases;
using Nop.Core.Domain.Localization;
using Nop.Core.Domain.Payments;
using Nop.Data;
using Nop.Data.Extensions;
using Nop.Plugin.Payments.AuthorizeNet.Domain;
using Nop.Services.Cases;
using Nop.Services.Catalog;
using Nop.Services.Customers;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Messages;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Services.ScheduleTasks;
using Nop.Services.Security;
using System.util;

namespace Nop.Plugin.Payments.AuthorizeNet.Services
{
    /// <summary>
    /// Represents a task for check transaction status and "notify or create new if expire"
    /// </summary>
    public partial class TransactionStatusTask : IScheduleTask
    {
        #region Fields

        private readonly IAuthorizeNetService _authorizeNetService;
        private readonly INopDataProvider _dataProvider;
        private readonly ICustomWorkflowMessageService _customWorkflowMessageService;
        private readonly ICustomerService _customerService;
        private readonly LocalizationSettings _localizationSettings;
        private readonly IPaymentPluginManager _paymentPluginManager;
        private readonly IPaymentService _paymentService;
        private readonly ICaseService _caseService;
        private readonly ILocalizationService _localizationService;
        private readonly IPriceFormatter _priceFormatter;
        private readonly ILogger _logger;
        private readonly IEncryptionService _encryptionService;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IWebHelper _webHelper;
        private readonly AuthorizeNetPaymentSettings _authorizeNetPaymentSettings;
        private readonly IWorkContext _workContext;
        private readonly IWorkflowMessageService _workflowMessageService;

        #endregion

        #region Ctor

        public TransactionStatusTask(IAuthorizeNetService authorizeNetService,
            INopDataProvider dataProvider,
            ICustomWorkflowMessageService customWorkflowMessageService,
            ICustomerService customerService,
            LocalizationSettings localizationSettings,
            IPaymentPluginManager paymentPluginManager,
            IPaymentService paymentService,
            ILocalizationService localizationService,
            ICaseService caseService,
            IPriceFormatter priceFormatter,
            ILogger logger,
            IEncryptionService encryptionService,
            IHttpContextAccessor httpContextAccessor,
            IWebHelper webHelper,
            AuthorizeNetPaymentSettings authorizeNetPaymentSettings,
            IWorkContext workContext,
            IWorkflowMessageService workflowMessageService)
        {
            _authorizeNetService = authorizeNetService;
            _dataProvider = dataProvider;
            _customWorkflowMessageService = customWorkflowMessageService;
            _customerService = customerService;
            _localizationSettings = localizationSettings;
            _paymentPluginManager = paymentPluginManager;
            _paymentService = paymentService;
            _localizationService = localizationService;
            _caseService = caseService;
            _priceFormatter = priceFormatter;
            _logger = logger;
            _encryptionService = encryptionService;
            _httpContextAccessor = httpContextAccessor;
            _webHelper = webHelper;
            _authorizeNetPaymentSettings = authorizeNetPaymentSettings;
            _workContext = workContext;
            _workflowMessageService = workflowMessageService;
        }

        #endregion

        #region Utilities

        private LinqToDB.Data.DataParameter[] BuildParameters(WarningNumber warning)
        {
            int pageSize = 5;
            return new[]
            {
                _dataProvider.CreateParameter("WarningNumber", (int)warning, LinqToDB.DataType.Int32),
                _dataProvider.CreateParameter("FirstWarningHours", _authorizeNetPaymentSettings.FirstWarningEmailHours, LinqToDB.DataType.Int32),
                _dataProvider.CreateParameter("SecondWarningHours", _authorizeNetPaymentSettings.SecondWarningEmailHours, LinqToDB.DataType.Int32),
                _dataProvider.CreateParameter("ThirdWarningHours", _authorizeNetPaymentSettings.ThirdWarningEmailHours, LinqToDB.DataType.Int32),
                _dataProvider.CreateParameter("PageIndex", 1, LinqToDB.DataType.Int32),
                _dataProvider.CreateParameter("PageSize", pageSize, LinqToDB.DataType.Int32)
            };
        }

        private async Task<CaseDetail> GetValidCaseDetailAsync(Guid transactionGuid)
        {
            var caseDetail = await _caseService.GetCaseDetailByCreditCardPaymentGuid(transactionGuid);

            if (caseDetail == null || caseDetail.Deleted)
                return null;

            return caseDetail;
        }

        private async Task LogMissingPaymentAsync(CustomerAuthorizeTranscation transaction)
        {
            await _logger.InsertLogAsync(
                Nop.Core.Domain.Logging.LogLevel.Error,
                $"Transaction {transaction.Id}: No credit card payment record found.");
        }

        private async Task AddCaseNoteAsync(int caseId, string note, bool displayToCustomer = false)
        {
            await _caseService.InsertCaseDetailNote(new CaseDetailNote
            {
                CaseDetailId = caseId,
                Note = note,
                DisplayToCustomer = displayToCustomer,
                SystemGenerated = true
            });
        }

        #endregion

        #region Methods

        /// <summary>
        /// Executes a task
        /// </summary>
        public async Task ExecuteAsync()
        {
            int pageSize = 5;

            var processor = await AuthorizeNetDefaults.GetAuthorizeNetPaymentProcessor(_paymentPluginManager);
            if (processor != null)
            {
                // first warning
                var parameters = BuildParameters(WarningNumber.First);
                var warningOneTransactions = await _dataProvider.QueryProcAsync<CustomerAuthorizeTranscation>("GetCustomerAuthorizeTransactionForTask", parameters);
                foreach (var transaction in warningOneTransactions)
                {
                    if (transaction.PendingValidDays == 0)
                    {
                        var authorizedCustomer = await _customerService.GetCustomerByIdAsync(transaction.CustomerId);
                        var caseDetail = await GetValidCaseDetailAsync(transaction.TransactionGuid);
                        if (caseDetail == null)
                            continue;

                        var pendingValidDaysUpdateOn = transaction.PendingValidDaysUpdateOn;
                        var response = await processor.GetTransactionDetailByAuthorizeNet(transaction.AuthorizationTransactionId, transaction.MerchantAccountId);
                        if (response != null && response.transaction != null)
                        {
                            await AddCaseNoteAsync(caseDetail.Id, $"Transaction:#{transaction.Id} Status:" + response.transaction.transactionStatus + " Transaction Code:" + response.transaction.authCode
                                + " Response Code:" + response.transaction.responseCode, false);
                        }

                        var applicantCus = await _customerService.GetCustomerByIdAsync(caseDetail.CustomerId);
                        var creditCardPayment = await _caseService.GetCaseDetailCreditCardPaymentByGuid(transaction.TransactionGuid);
                        if (creditCardPayment != null)
                        {
                            // set the transaction to expire
                            transaction.TransactionStatusId = (int)AuthorizeTransactionStatus.Expired;
                            transaction.WarningNumber = (int)WarningNumber.First;
                            await _authorizeNetService.UpdateCustomerAuthorizeTranscation(transaction);

                            // voided the related payment to check the pending amounts
                            creditCardPayment.PaymentStatusId = (int)PaymentStatus.VoidFailed;
                            await _caseService.UpdateCaseDetailCreditCardPayment(creditCardPayment);

                            var cardDetailObj = await _authorizeNetService.GetCustomerCardDetailById(transaction.CustomerCardDetailId);
                            var authorizedAmount = await _priceFormatter.FormatPriceAsync(transaction.AuthorizedAmount);
                            await AddCaseNoteAsync(caseDetail.Id, $"Transaction:#{transaction.Id} authorization for card '" + _encryptionService.DecryptText(cardDetailObj.MaskedCreditCardNumber) +
                                "' for amount " + authorizedAmount + " set as expired.", true);

                            var emailIds = await _customWorkflowMessageService.SendAuthorizeNetTransactionFailureAuthorizedMessage(authorizedCustomer, transaction, caseDetail,
                                _localizationSettings.DefaultAdminLanguageId, AuthorizeNetConstants.SendAuthorizeNetTransactionFailureAuthorizedNotificationFirst);

                            await AddCaseNoteAsync(caseDetail.Id, $"Transaction:#{transaction.Id} email sent to customer for first warning: " + string.Join(',', emailIds), false);
                            await AddCaseNoteAsync(caseDetail.Id, await _localizationService.GetResourceAsync("TransactionStatus.FirstWarningNote"), true);
                        }
                        else
                        {
                            await LogMissingPaymentAsync(transaction);
                        }
                    }
                }

                // second warning
                parameters = BuildParameters(WarningNumber.Second);
                var warningTwoTransactions = await _dataProvider.QueryProcAsync<CustomerAuthorizeTranscation>("GetCustomerAuthorizeTransactionForTask", parameters);
                foreach (var transaction in warningTwoTransactions)
                {
                    if (transaction.PendingValidDays == 0)
                    {
                        var authorizedCustomer = await _customerService.GetCustomerByIdAsync(transaction.CustomerId);
                        var caseDetail = await GetValidCaseDetailAsync(transaction.TransactionGuid);
                        if (caseDetail == null)
                            continue;

                        var applicantCus = await _customerService.GetCustomerByIdAsync(caseDetail.CustomerId);
                        var creditCardPayment = await _caseService.GetCaseDetailCreditCardPaymentByGuid(transaction.TransactionGuid);
                        if (creditCardPayment != null)
                        {
                            transaction.WarningNumber = (int)WarningNumber.Second;
                            await _authorizeNetService.UpdateCustomerAuthorizeTranscation(transaction);

                            // voided the related payment at authorize net
                            if (creditCardPayment.PaymentStatusId != (int)PaymentStatus.Voided)
                            {
                                creditCardPayment.PaymentStatusId = (int)PaymentStatus.VoidFailed;
                                await _caseService.UpdateCaseDetailCreditCardPayment(creditCardPayment);
                            }

                            var emailIds = await _customWorkflowMessageService.SendAuthorizeNetTransactionFailureAuthorizedMessage(authorizedCustomer, transaction, caseDetail,
                                _localizationSettings.DefaultAdminLanguageId, AuthorizeNetConstants.SendAuthorizeNetTransactionFailureAuthorizedNotificationSecond);

                            await AddCaseNoteAsync(caseDetail.Id, $"Transaction:#{transaction.Id} email sent to customer for 2nd warning: " + string.Join(',', emailIds), false);
                            await AddCaseNoteAsync(caseDetail.Id, await _localizationService.GetResourceAsync("TransactionStatus.SecondWarningNote"), true);
                        }
                        else
                        {
                            await LogMissingPaymentAsync(transaction);
                        }
                    }
                }

                // third warning
                parameters = BuildParameters(WarningNumber.Third);
                var warningThreeTransactions = await _dataProvider.QueryProcAsync<CustomerAuthorizeTranscation>("GetCustomerAuthorizeTransactionForTask", parameters);
                foreach (var transaction in warningThreeTransactions)
                {
                    if (transaction.PendingValidDays == 0)
                    {
                        var authorizedCustomer = await _customerService.GetCustomerByIdAsync(transaction.CustomerId);
                        var caseDetail = await GetValidCaseDetailAsync(transaction.TransactionGuid);
                        if (caseDetail == null)
                            continue;

                        var applicantCus = await _customerService.GetCustomerByIdAsync(caseDetail.CustomerId);
                        var cardDetailObj = await _authorizeNetService.GetCustomerCardDetailById(transaction.CustomerCardDetailId);
                        var creditCardPayment = await _caseService.GetCaseDetailCreditCardPaymentByGuid(transaction.TransactionGuid);
                        var allContactsOfCase = await _caseService.GetAllContactPersons(caseDetailId: caseDetail.Id);

                        bool sendFailureEmail = true;
                        ProcessPaymentResult processPaymentResult = null;
                        if (cardDetailObj != null && !cardDetailObj.Deleted && !cardDetailObj.IsOnHold)
                        {
                            var customerAuthorizeTranscation = await _authorizeNetService.GetCardInUseTransaction(
                                maskedCreditCardNumber: cardDetailObj.MaskedCreditCardNumber,
                                cardType: cardDetailObj.CardType,
                                cardName: cardDetailObj.CardName,
                                cardExpirationMonth: cardDetailObj.CardExpirationMonth,
                                cardExpirationYear: cardDetailObj.CardExpirationYear);
                            // if no active transaction found with same card info, then re-authorize the transaction
                            if (customerAuthorizeTranscation == null) 
                            {
                                var caseDetailCreditCardPayment = new CaseDetailCreditCardPayment();
                                var paymentRequest = new ProcessPaymentRequest()
                                {
                                    IsRequestByTask = true,
                                    CustomerId = transaction.CustomerId,
                                    CaseDetail = caseDetail,
                                    OrderGuid = caseDetailCreditCardPayment.CreditCardPaymentGuid,
                                    OrderTotal = transaction.AuthorizedAmount,
                                };
                                paymentRequest.CustomValues.Add(new CustomValue("WarningNumber", ((int)WarningNumber.Third).ToString()));
                                paymentRequest.CustomValues.Add(new CustomValue("PaymentTransactionTypeId", ((int)PaymentTransactionType.CreditCardCollateral).ToString()));
                                paymentRequest.CustomValues.Add(new CustomValue("AuthorizeTransactionId", transaction.Id.ToString()));
                                paymentRequest.CustomValues.Add(new CustomValue("StoredCardId", transaction.CustomerCardDetailId.ToString()));
                                paymentRequest.CustomValues.Add(new CustomValue("AvailableAddressId", (cardDetailObj.AddressId > 0 ? cardDetailObj.AddressId : transaction.BillingAddressId).ToString()));

                                //paymentRequest.CustomValues.Add("Plugins.Payments.Square.Fields.Wallet.Key", "true");
                                processPaymentResult = await processor.ProcessPaymentAsync(paymentRequest);
                                if (processPaymentResult != null && processPaymentResult.Success && (processPaymentResult.NewPaymentStatus == PaymentStatus.Paid || processPaymentResult.NewPaymentStatus == PaymentStatus.Authorized))
                                {
                                    caseDetailCreditCardPayment.CustomerId = paymentRequest.CustomerId;
                                    caseDetailCreditCardPayment.CaseDetailId = caseDetail.Id;
                                    caseDetailCreditCardPayment.AuthorizedAmount = creditCardPayment.AuthorizedAmount;
                                    caseDetailCreditCardPayment.AuthorizedAmountWithoutTax = creditCardPayment.AuthorizedAmountWithoutTax;
                                    caseDetailCreditCardPayment.TransactionFeeTax = creditCardPayment.TransactionFeeTax;
                                    caseDetailCreditCardPayment.AuthorizationTransactionId = processPaymentResult.AuthorizationTransactionId;
                                    caseDetailCreditCardPayment.AuthorizationTransactionCode = processPaymentResult.AuthorizationTransactionCode;
                                    caseDetailCreditCardPayment.AuthorizationTransactionResult = processPaymentResult.AuthorizationTransactionResult;
                                    caseDetailCreditCardPayment.CaptureTransactionId = processPaymentResult.CaptureTransactionId;
                                    caseDetailCreditCardPayment.CaptureTransactionResult = processPaymentResult.CaptureTransactionResult;
                                    caseDetailCreditCardPayment.PaymentMethodSystemName = processor.PluginDescriptor.SystemName;
                                    caseDetailCreditCardPayment.PaymentStatusId = (int)processPaymentResult.NewPaymentStatus;

                                    if (!string.IsNullOrEmpty(caseDetailCreditCardPayment.CaptureTransactionId))
                                        caseDetailCreditCardPayment.CaptureDateUtc = DateTime.UtcNow;

                                    if (!string.IsNullOrEmpty(caseDetailCreditCardPayment.AuthorizationTransactionId))
                                        caseDetailCreditCardPayment.AuthorizationDateUtc = DateTime.UtcNow;

                                    await _caseService.InsertCaseDetailCreditCardPayment(caseDetailCreditCardPayment);

                                    if (processPaymentResult.NewPaymentStatus == PaymentStatus.Paid)
                                    {
                                        var caseDetailCardPayments = await _caseService.GetAllCaseDetailCreditCardPayments(caseDetailId: caseDetail.Id);
                                        if (caseDetailCardPayments.Where(x => x.PaymentStatus == PaymentStatus.Paid).Sum(x => x.AuthorizedAmountWithoutTax) >= caseDetail.BailAmount)
                                        {
                                            caseDetail.PaidDateUtc = DateTime.UtcNow;

                                            await AddCaseNoteAsync(caseDetail.Id, $"Case all payments paid successfully", true);
                                        }
                                    }

                                    var latestTransaction = await _authorizeNetService.GetCustomerAuthorizeTranscationByGuid(caseDetailCreditCardPayment.CreditCardPaymentGuid);
                                    await AddCaseNoteAsync(caseDetail.Id, $"Transaction #{transaction.Id} did automatically re-authorize successfully for " + await _priceFormatter.FormatPriceAsync(transaction.AuthorizedAmount) +
                                        $". New authorized transaction is #{latestTransaction.Id}", true);

                                    await _workflowMessageService.SendCaseDetailCreditCardPaymentReAuthorizeMessage(authorizedCustomer,
                                        caseDetailCreditCardPayment, caseDetail, (await _workContext.GetWorkingCurrencyAsync()).Id);

                                    var contactPersonsCustomerIds = allContactsOfCase.Where(x => x.CustomerId != authorizedCustomer.Id).Select(x => x.CustomerId).ToList();
                                    if (contactPersonsCustomerIds.Any())
                                    {
                                        var emails = string.Empty;
                                        var contactPersons = await _customerService.GetCustomersByIdsAsync(contactPersonsCustomerIds.ToArray());
                                        if (contactPersons.Any())
                                        {
                                            emails = string.Join(',', contactPersons.Select(x => x.Email).Distinct());
                                        }
                                        if (!string.IsNullOrEmpty(emails) || applicantCus.Id != authorizedCustomer.Id) // check if contact person then send to applicant too
                                        {
                                            await _workflowMessageService.SendCaseDetailCreditCardPaymentReAuthorizeMessage(applicantCus,
                                                caseDetailCreditCardPayment, caseDetail, (await _workContext.GetWorkingCurrencyAsync()).Id, emails);
                                        }
                                    }

                                    await _workflowMessageService.SendCaseDetailCreditCardPaymentReAuthorizeAdminMessage(authorizedCustomer,
                                        caseDetailCreditCardPayment, caseDetail, (await _workContext.GetWorkingCurrencyAsync()).Id);

                                    await _caseService.UpdateCaseDetail(caseDetail);

                                    continue; // if re-authorize successfully, no need to process as expired and send email for failed transaction
                                }
                            }
                            else
                            {
                                sendFailureEmail = false;
                            }
                        }
                        else
                        {
                            var note = $"Transaction #{transaction.Id} re-authorize of ${transaction.AuthorizedAmount} was not processed.";
                            if (cardDetailObj == null || cardDetailObj.Deleted)
                            {
                                note += $" Reason: Stored payment method was deleted.";
                            }
                            else
                            {
                                note += $" Reason: Payment method {_encryptionService.DecryptText(cardDetailObj.MaskedCreditCardNumber)} is marked as On Hold.";
                            }
                            await AddCaseNoteAsync(caseDetail.Id, note, false);
                        }

                        if (creditCardPayment != null)
                        {
                            // update the transaction as expired and warning number to third to avoid pick up by task again, as we already tried to process payment once after second warning
                            transaction.Active = false;
                            transaction.TransactionStatusId = (int)AuthorizeTransactionStatus.Expired;
                            transaction.WarningNumber = (int)WarningNumber.Third;
                            await _authorizeNetService.UpdateCustomerAuthorizeTranscation(transaction);

                            // voided the related payment at authorize net
                            if (creditCardPayment.PaymentStatusId != (int)PaymentStatus.Voided)
                            {
                                creditCardPayment.PaymentStatusId = (int)PaymentStatus.VoidFailed;
                                await _caseService.UpdateCaseDetailCreditCardPayment(creditCardPayment);
                            }

                            if (sendFailureEmail)
                            {
                                // send email to applicant and admin to notify about errors
                                var emailIds = await _customWorkflowMessageService.SendAuthorizeNetTransactionWarningAdminMessage(authorizedCustomer, transaction, caseDetail,
                                    _localizationSettings.DefaultAdminLanguageId, 3);

                                emailIds.AddRange(await _customWorkflowMessageService.SendAuthorizeNetTransactionFailureAuthorizedMessage(authorizedCustomer, transaction, caseDetail,
                                     _localizationSettings.DefaultAdminLanguageId, AuthorizeNetConstants.SendAuthorizeNetTransactionFailureAuthorizedNotificationThird));

                                await AddCaseNoteAsync(caseDetail.Id, $"Transaction:#{transaction.Id} email sent to customer for 3rd warning: " + string.Join(',', emailIds), false);
                                
                                await AddCaseNoteAsync(caseDetail.Id, await _localizationService.GetResourceAsync("TransactionStatus.ThirdWarningNote"), true);
                            }
                            else
                            {
                                await AddCaseNoteAsync(caseDetail.Id, $"Transaction #{transaction.Id} was not re-authorized as there is an active transaction with same card information. No email sent to customer for 3rd warning.", false);
                            }

                            if (processPaymentResult != null && processPaymentResult.Errors.Any())
                            {
                                await AddCaseNoteAsync(caseDetail.Id, string.Join(", ", processPaymentResult.Errors), false);
                            }
                        }
                        else
                        {
                            await LogMissingPaymentAsync(transaction);
                        }
                    }
                }
            }
        }

        #endregion
    }
}