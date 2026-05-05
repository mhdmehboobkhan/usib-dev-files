using System;
using System.Collections.Generic;
using System.Text;

namespace Nop.Core.Domain.Cases
{
    /// <summary>
    /// Represents an transaction type enumeration
    /// </summary>
    public enum PaymentTransactionType
    {
        /// <summary>
        /// CreditCardCollateral
        /// </summary>
        CreditCardCollateral = 1,

        /// <summary>
        /// ServiceFee
        /// </summary>
        ServiceFee = 2,
    }
}
