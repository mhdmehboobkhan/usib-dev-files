using System;
using System.Collections.Generic;
using System.Text;

namespace Nop.Core.Domain.Cases
{
    /// <summary>
    /// Represents an case fee status enumeration
    /// </summary>
    public enum CaseFeeStatus
    {
        /// <summary>
        /// Pending
        /// </summary>
        Pending = 1,

        /// <summary>
        /// UnderReview
        /// </summary>
        UnderReview = 2,

        /// <summary>
        /// Paid
        /// </summary>
        Paid = 3,

        /// <summary>
        /// Approved
        /// </summary>
        Approved = 4,

        /// <summary>
        /// Rejected
        /// </summary>
        Rejected = 5,
    }
}
