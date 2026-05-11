namespace Nop.Core.Domain.Cases
{
    /// <summary>
    /// Represents an case step enumeration
    /// </summary>
    public enum CaseStep
    {
        CaseNumber = 1,
        DefendentInfo = 2,
        BailBondInfo = 3,
        MortgageInfo = 4,
        DocumentSigning = 5,
        Payment = 6,
        Summary = 7
    }
}