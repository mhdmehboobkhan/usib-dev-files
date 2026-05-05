using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;
using System.ComponentModel.DataAnnotations;

namespace Nop.Web.Models.Cases
{
    public partial record CaseDetailAddModel : BaseNopEntityModel
    {
        public CaseDetailAddModel()
        {
        }

        public int CustomerId { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.CaseNumber")]
        public string CaseNumber { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.CaseNumber")]
        [Display(Prompt = "A-000-000-000")]
        public string CaseNumberDetail { get; set; }

        public bool AlreadyExist { get; set; }

        public int ExistingCaseDetailId { get; set; }

        public bool Archived { get; set; }

        [NopResourceDisplayName("CaseDetail.Fields.Active")]
        public bool Active { get; set; }

        public int CaseStatus { get; set; }
        public int CaseStepId { get; set; }

        public DateTime? ClosedOnUtc { get; set; }

        public DateTime CreatedOnUtc { get; set; }

        public DateTime UpdatedOnUtc { get; set; }
    }
}
