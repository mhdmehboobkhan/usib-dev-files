namespace Nop.Core.Domain.Cases
{
    /// <summary>
    /// Represents a case detail collateral types
    /// </summary>
    public partial class CaseDetailCollateralType : BaseEntity
    {
        /// <summary>
        /// Gets or sets the case detail identifier
        /// </summary>
        public int CaseDetailId { get; set; }

        /// <summary>
        /// Gets or sets the collateral type identifier
        /// </summary>
        public int CollateralTypeId { get; set; }

        /// <summary>
        /// Gets or sets the creation date time
        /// </summary>
        public DateTime CreatedOnUtc { get; set; }

        /// <summary>
        /// Gets or sets the case collateral type
        /// </summary>
        public CollateralType CollateralType
        {
            get => (CollateralType)CollateralTypeId;
            set => CollateralTypeId = (int)value;
        }
    }
}