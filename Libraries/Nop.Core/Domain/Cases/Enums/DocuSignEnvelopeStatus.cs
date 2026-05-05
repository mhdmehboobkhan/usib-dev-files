namespace Nop.Core.Domain.Cases
{
    /// <summary>
    /// Represents DocuSign envelope status
    /// </summary>
    public enum DocuSignEnvelopeStatus
    {
        /// <summary>
        /// Envelope has been created and sent to recipients
        /// </summary>
        Sent = 10,

        /// <summary>
        /// Envelope has been delivered to recipient's email
        /// </summary>
        Delivered = 20,

        /// <summary>
        /// Recipient has opened/viewed the document
        /// </summary>
        Viewed = 25,

        /// <summary>
        /// Recipient has signed the document (but envelope may not be complete)
        /// </summary>
        Signed = 30,

        /// <summary>
        /// All recipients have signed and envelope is complete
        /// </summary>
        Completed = 40,

        /// <summary>
        /// Recipient declined to sign
        /// </summary>
        Declined = 50,

        /// <summary>
        /// Envelope was voided by sender
        /// </summary>
        Voided = 60,

        /// <summary>
        /// Envelope creation or sending failed
        /// </summary>
        Failed = 70
    }
}
