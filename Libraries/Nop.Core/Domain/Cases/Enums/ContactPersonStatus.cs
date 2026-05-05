using System;
using System.Collections.Generic;
using System.Text;

namespace Nop.Core.Domain.Cases
{
    /// <summary>
    /// Represents an Contact Person status enumeration
    /// </summary>
    public enum ContactPersonStatus
    {
        /// <summary>
        /// Pending
        /// </summary>
        Pending = 1,

        /// <summary>
        /// Accept
        /// </summary>
        Accept = 2,

        /// <summary>
        /// Reject
        /// </summary>
        Reject = 3,
    }
}
