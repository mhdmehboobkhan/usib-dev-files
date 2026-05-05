namespace Nop.Plugin.Payments.AuthorizeNet.Domain
{
    /// <summary>
    /// Represents an customer authorize transaction status
    /// </summary>
    public enum AuthorizeTransactionStatus
    {
        /// <summary>
        /// Processing
        /// </summary>
        Processing = 1,

        /// <summary>
        /// Completed
        /// </summary>
        Completed = 2,

        /// <summary>
        /// Expired
        /// </summary>
        Expired = 3,

        /// <summary>
        /// Reauthorized
        /// </summary>
        Reauthorized = 4
    }
}
