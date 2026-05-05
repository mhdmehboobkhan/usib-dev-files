namespace Nop.Core.Domain.Cases
{
    /// <summary>
    /// Represents an case step enumeration
    /// </summary>
    public enum CaseStep
    {
        /// <summary>
        /// CaseNumber
        /// </summary>
        CaseNumber = 1,

        /// <summary>
        /// DefendentInfo
        /// </summary>
        DefendentInfo = 2,

        /// <summary>
        /// BailBondInfo
        /// </summary>
        BailBondInfo = 3,

        /// <summary>
        /// CollateralInfo
        /// </summary>
        CollateralInfo = 4,

        /// <summary>
        /// Summary
        /// </summary>
        Summary = 5
    }
}