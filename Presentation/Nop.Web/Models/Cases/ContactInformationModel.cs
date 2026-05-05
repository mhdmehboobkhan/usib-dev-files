using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Web.Models.Cases
{
    public partial record ContactInformationModel : BaseNopEntityModel
    {
        public ContactInformationModel()
        {
            AvailableCases = new List<SelectListItem>();
            SelectedCaseIds = new List<int>();
        }

        public int ApplicantId { get; set; }
        public int CustomerId { get; set; }
        public int CaseDetailId { get; set; }

        [NopResourceDisplayName("ContactInformation.Fields.FirstName")]
        public string FirstName { get; set; }

        [NopResourceDisplayName("ContactInformation.Fields.LastName")]
        public string LastName { get; set; }

        [NopResourceDisplayName("ContactInformation.Fields.Email")]
        public string Email { get; set; }

        [NopResourceDisplayName("ContactInformation.Fields.Phone")]
        public string Phone { get; set; }

        [NopResourceDisplayName("ContactInformation.Fields.ActivationEmailDate")]
        public DateTime? ActivationEmailDate { get; set; }

        [NopResourceDisplayName("ContactInformation.Fields.Active")]
        public bool Active { get; set; }

        [NopResourceDisplayName("ContactInformation.Fields.Cases")]
        public IList<int> SelectedCaseIds { get; set; }

        public IList<SelectListItem> AvailableCases { get; set; }

    }
}
