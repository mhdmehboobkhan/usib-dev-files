using Nop.Web.Framework.Models;

namespace Nop.Plugin.Payments.AuthorizeNet.Models
{
    public partial record ErrorModel : BaseNopModel
    {
        public string Error { get; set; }
        public string Code { get; set; }
    }
}