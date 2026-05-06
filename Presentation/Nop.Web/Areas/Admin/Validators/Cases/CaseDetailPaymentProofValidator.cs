using FluentValidation;
using Nop.Services.Localization;
using Nop.Web.Areas.Admin.Models.Cases;
using Nop.Web.Framework.Validators;

namespace Nop.Web.Areas.Admin.Validators.Cases
{
    public partial class CaseDetailPaymentProofValidator : BaseNopValidator<CaseDetailPaymentProofModel>
    {
        public CaseDetailPaymentProofValidator(ILocalizationService localizationService)
        {
            RuleFor(x => x.CasePaymentProofTypeId)
                .GreaterThan(0)
                .WithMessageAwait(localizationService.GetResourceAsync("Admin.CaseDetail.Fields.CasePaymentProofType.Required"));

            RuleFor(x => x.PaymentAmount)
                .GreaterThan(0)
                .WithMessageAwait(localizationService.GetResourceAsync("Admin.CaseDetail.Fields.PaymentAmount.GreaterThan"));
        }
    }
}
