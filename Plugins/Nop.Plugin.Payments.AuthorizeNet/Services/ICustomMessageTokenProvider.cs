using Nop.Core.Domain.Cases;
using Nop.Plugin.Payments.AuthorizeNet.Domain;
using Nop.Services.Messages;

namespace Nop.Plugin.Payments.AuthorizeNet.Services
{
    public interface ICustomMessageTokenProvider : IMessageTokenProvider
    {
        Task<string> RouteUrlDirectAsync(int storeId = 0, string urlLink = null);

        /// <summary>
        /// Add Authorize transaction tokens
        /// </summary>
        /// <param name="tokens">List of already added tokens</param>
        /// <param name="authorizeTranscation">Customer authorize transcation</param>
        /// <param name="caseDetail">Case details</param>
        Task AddAuthorizeTransactionTokens(IList<Token> tokens, CustomerAuthorizeTranscation authorizeTranscation, CaseDetail caseDetail);

        /// <summary>
        /// Add customer card detail tokens
        /// </summary>
        /// <param name="tokens">List of already added tokens</param>
        /// <param name="customerCardDetail">Customer card detail</param>
        Task AddCustomerCardDetailTokens(IList<Token> tokens, CustomerCardDetail customerCardDetail);
    }
}