using Nop.Core.Domain.Cases;
using Nop.Core.Domain.Customers;
using Nop.Plugin.Payments.AuthorizeNet.Domain;
using Nop.Services.Messages;

namespace Nop.Plugin.Payments.AuthorizeNet.Services
{
    public partial interface ICustomWorkflowMessageService : IWorkflowMessageService
    {
        /// <summary>
        /// Sends a message to customer whenver his payment near to expire
        /// </summary>
        /// <param name="customer">Customer instance</param>
        /// <param name="authorizeTranscation">Authorize transcation instance</param>
        /// <param name="caseDetail">Case detail instance</param>
        /// <param name="languageId">Message language identifier</param>
        /// <returns>Queued email identifier</returns>
        Task<IList<int>> SendExpireAuthorizeNetTransactionMessage(Customer customer, CustomerAuthorizeTranscation authorizeTranscation,
            CaseDetail caseDetail, int languageId);

        /// <summary>
        /// Sends a message to customer whenver his payment near to expire
        /// </summary>
        /// <param name="customer">Customer instance</param>
        /// <param name="authorizeTranscation">Authorize transcation instance</param>
        /// <param name="caseDetail">Case detail instance</param>
        /// <param name="languageId">Message language identifier</param>
        /// <returns>Queued email identifier</returns>
        Task<IList<int>> SendAuthorizeNetTransactionSuccessAdminMessage(Customer customer, CustomerAuthorizeTranscation authorizeTranscation,
            CaseDetail caseDetail, int languageId);

        /// <summary>
        /// Sends a message to customer whenver his payment near to expire
        /// </summary>
        /// <param name="customer">Customer instance</param>
        /// <param name="authorizeTranscation">Authorize transcation instance</param>
        /// <param name="caseDetail">Case detail instance</param>
        /// <param name="languageId">Message language identifier</param>
        /// <returns>Queued email identifier</returns>
        Task<IList<int>> SendAuthorizeNetTransactionWarningAdminMessage(Customer customer, CustomerAuthorizeTranscation authorizeTranscation,
            CaseDetail caseDetail, int languageId, int warningCount = 0);

        /// <summary>
        /// Sends a message to authorized customer whenver his payment near to expire
        /// </summary>
        /// <param name="customer">Authorize customer instance</param>
        /// <param name="authorizeTranscation">Authorize transcation instance</param>
        /// <param name="caseDetail">Case detail instance</param>
        /// <param name="languageId">Message language identifier</param>
        /// <param name="ccEmails">CC emails</param>
        /// <returns>Queued email identifier</returns>
        Task<IList<int>> SendAuthorizeNetTransactionFailureAuthorizedMessage(Customer customer, CustomerAuthorizeTranscation authorizeTranscation,
            CaseDetail caseDetail, int languageId, string messageTemplateName, string ccEmails = "");

        /// <summary>
        /// Sends a message to applicant customer whenver payment near to expire
        /// </summary>
        /// <param name="customer">Applicant customer instance</param>
        /// <param name="authorizeTranscation">Authorize transcation instance</param>
        /// <param name="caseDetail">Case detail instance</param>
        /// <param name="languageId">Message language identifier</param>
        /// <returns>Queued email identifier</returns>
        Task<IList<int>> SendAuthorizeNetTransactionFailureApplicantMessage(Customer customer, CustomerAuthorizeTranscation authorizeTranscation,
            CaseDetail caseDetail, int languageId, string messageTemplateName, string ccEmails = "", int warningCount = 0);

        /// <summary>
        /// Sends a message to customer whenver his payment near to expire
        /// </summary>
        /// <param name="customer">Customer instance</param>
        /// <param name="customerCardDetail">Customer card detail object</param>
        /// <param name="languageId">Message language identifier</param>
        /// <returns>Queued email identifier</returns>
        Task<IList<int>> SendCustomerCardDetailAddMessage(Customer customer, CustomerCardDetail customerCardDetail, int languageId);
    }
}