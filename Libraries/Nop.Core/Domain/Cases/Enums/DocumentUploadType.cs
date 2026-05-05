using System;
using System.Collections.Generic;
using System.Text;

namespace Nop.Core.Domain.Cases
{
    /// <summary>
    /// Represents an document upload type enumeration for case documents
    /// </summary>
    public enum DocumentUploadType
    {
        /// <summary>
        /// Uploaded directly by customer
        /// </summary>
        CustomerUploaded = 1,

        /// <summary>
        /// Uploaded directly by admin
        /// </summary>
        AdminUploaded = 2,

        /// <summary>
        /// Generated using uploaded document templates
        /// </summary>
        SystemGenerated = 3,

        /// <summary>
        /// Uploaded directly by customer
        /// </summary>
        ProofOfFee = 4,

        /// <summary>
        /// Uploaded directly by customer
        /// </summary>
        ProofOfPayment = 5,
    }
}
