using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Web.Models.Cases
{
    /// <summary>
    /// Represents a contact search model
    /// </summary>
    public partial record ContactInformationSearchModel : BaseSearchModel
    {
        public int CaseDetailId { get; set; }

        [NopResourceDisplayName("ContactInformation.List.CaseNumber")]
        public string CaseNumber { get; set; }
    }

    public partial record ContactInformationListModel : BasePagedListModel<ContactInformationModel>
    {
    }
}