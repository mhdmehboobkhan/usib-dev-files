using System;
using System.Collections.Generic;
using System.Text;

namespace Nop.Core.Domain.Cases
{
    /// <summary>
    /// Represents an case fee pay type enumeration
    /// </summary>
    public enum CaseFeePayType
    {
        /// <summary>
        /// PayOnline
        /// </summary>
        PayOnline = 1,

        /// <summary>
        /// Upload Proof
        /// </summary>
        UploadProof = 2,
    }
}
