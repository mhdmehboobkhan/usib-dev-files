using Nop.Web.Framework.Mvc.ModelBinding;
using Nop.Web.Framework.Models;

namespace Nop.Plugin.Payments.AuthorizeNet.Models
{
    public partial record ConfigurationModel : BaseNopModel
    {
        public int ActiveStoreScopeConfiguration { get; set; }

        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.Fields.ExpireDateOfMonth")]
        public int ExpireDateOfMonth { get; set; }
        public bool ExpireDateOfMonth_OverrideForStore { get; set; }

        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.Fields.FirstWarningEmailHours")]
        public int FirstWarningEmailHours { get; set; }
        public bool FirstWarningEmailHours_OverrideForStore { get; set; }

        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.Fields.SecondWarningEmailHours")]
        public int SecondWarningEmailHours { get; set; }
        public bool SecondWarningEmailHours_OverrideForStore { get; set; }

        [NopResourceDisplayName("Plugins.Payments.AuthorizeNet.Fields.ThirdWarningEmailHours")]
        public int ThirdWarningEmailHours { get; set; }
        public bool ThirdWarningEmailHours_OverrideForStore { get; set; }
    }
}