using Nop.Core.Configuration;

namespace Nop.Core.Domain.Cases
{
    /// <summary>
    /// Represents case detail settings
    /// </summary>
    public partial class CaseSettings : ISettings
    {
        /// <summary>
        /// Gets or sets a value Transaction PercentAgeOfFee
        /// </summary>
        public int TransactionPercentAgeOfFee { get; set; }

        /// <summary>
        /// Gets or sets a value CaseFillingFee
        /// </summary>
        public int CaseFillingFee { get; set; }

        /// <summary>
        /// Gets or sets a value Card PercentAgeOfFee
        /// </summary>
        public int CardPercentAgeOfFee { get; set; }

        /// <summary>
        /// Gets or sets a value Card MinimumAmountPercentage
        /// </summary>
        public int CardMinimumAmountPercentage { get; set; }

        /// <summary>
        /// Gets or sets a value Mortgage PercentAgeOfFee
        /// </summary>
        public int MortgagePercentAgeOfFee { get; set; }

        /// <summary>
        /// Gets or sets a value Payment Plan PercentAgeOfFee
        /// </summary>
        public int PaymentPlanPercentAgeOfFee { get; set; }

        /// <summary>
        /// Gets or sets a value Payment Plan MinimumAmountPercentage
        /// </summary>
        public int PaymentPlanMinimumAmountPercentage { get; set; }

        /// <summary>
        /// Gets or sets a value Cash Bond PercentAgeOfFee
        /// </summary>
        public int CashBondPercentAgeOfFee { get; set; }

        /// <summary>
        /// Gets or sets a value default transaction expire days
        /// </summary>
        public int DefaultTransactionExpireDays { get; set; }
    }
}