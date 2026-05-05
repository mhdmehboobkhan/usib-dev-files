namespace Nop.Plugin.Payments.AuthorizeNet.Domain
{
    /// <summary>
    /// Represents an CustomerCardDetail status enumeration
    /// </summary>
    public enum CustomerCardDetailStatus
    {
        /// <summary>
        /// Good
        /// </summary>
        Good = 10,

        /// <summary>
        /// OnHold
        /// </summary>
        OnHold = 15,

        /// <summary>
        /// ExpireSoon
        /// </summary>
        ExpireSoon = 20,

        /// <summary>
        /// Expired
        /// </summary>
        Expired = 30,
    }
}
