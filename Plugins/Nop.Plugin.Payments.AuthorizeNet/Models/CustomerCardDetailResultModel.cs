using Nop.Plugin.Payments.AuthorizeNet.Domain;
using Nop.Web.Framework.Models;

namespace Nop.Plugin.Payments.AuthorizeNet.Models
{
    public partial record CustomerCardDetailResultModel : BaseNopModel
    {
        public CustomerCardDetailResultModel()
        {
            Errors = new List<string>();
        }

        public List<string> Errors { get; set; }
        public CustomerCardDetail CustomerCardDetail { get; set; }
    }
}