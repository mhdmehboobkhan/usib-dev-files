using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;
using System.ComponentModel.DataAnnotations;

namespace Nop.Web.Models.Cases
{
    public partial record CaseDocumentSigningModel : BaseNopEntityModel
    {
        public CaseDocumentSigningModel()
        {
            SystemDocuments = new List<CaseDetailDocumentModel>();
            CustomerDocuments = new List<CaseDetailDocumentModel>();
        }

        public int CaseDetailId { get; set; }
        public int CaseStepId { get; set; }

        // System-generated docs that need signing
        public IList<CaseDetailDocumentModel> SystemDocuments { get; set; }

        // Customer-uploaded docs (ID proof etc.)
        public IList<CaseDetailDocumentModel> CustomerDocuments { get; set; }

        // Used to drive the "Next" button state in the view
        public bool HasCustomerUploadedDocument => CustomerDocuments.Any();
        public bool AllDocumentsSigned { get; set; }
    }
}
