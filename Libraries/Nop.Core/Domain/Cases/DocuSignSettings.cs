using Nop.Core.Configuration;

namespace Nop.Core.Domain.Cases
{
    /// <summary>
    /// DocuSign settings
    /// </summary>
    public class DocuSignSettings : ISettings
    {
        /// <summary>
        /// Gets or sets the DocuSign Integration Key (Client ID)
        /// </summary>
        public string IntegrationKey { get; set; }

        /// <summary>
        /// Gets or sets the DocuSign User ID (API Username)
        /// </summary>
        public string UserId { get; set; }

        /// <summary>
        /// Gets or sets the RSA Private Key for JWT authentication
        /// </summary>
        public string RSAPrivateKey { get; set; }

        /// <summary>
        /// Gets or sets the DocuSign Account ID
        /// </summary>
        public string AccountId { get; set; }

        /// <summary>
        /// Gets or sets the DocuSign API base path
        /// Default: https://demo.docusign.net/restapi (for sandbox)
        /// Production: https://na3.docusign.net/restapi (or your specific region)
        /// </summary>
        public string BasePath { get; set; } = "https://demo.docusign.net/restapi";

        /// <summary>
        /// Gets or sets whether to use sandbox environment
        /// </summary>
        public bool UseSandbox { get; set; } = true;

        /// <summary>
        /// Gets or sets the webhook callback URL
        /// This should be publicly accessible: https://yourdomain.com/docusignwebhook/webhook
        /// </summary>
        public string WebhookCallbackUrl { get; set; }

        /// <summary>
        /// Gets or sets whether DocuSign integration is enabled
        /// </summary>
        public bool Enabled { get; set; }

        /// <summary>
        /// Gets or sets the return URL after signing
        /// User will be redirected here after completing signature
        /// </summary>
        public string ReturnUrl { get; set; }

        /// <summary>
        /// Gets or sets whether to automatically send documents to DocuSign after generation
        /// </summary>
        public bool AutoSendAfterGeneration { get; set; }

        /// <summary>
        /// Gets or sets the default sign here tab X position
        /// </summary>
        public string DefaultSignHereTabXPosition { get; set; } = "100";

        /// <summary>
        /// Gets or sets the default sign here tab Y position
        /// </summary>
        public string DefaultSignHereTabYPosition { get; set; } = "650";
    }
}