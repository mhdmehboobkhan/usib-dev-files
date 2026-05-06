using FluentValidation;
using Nop.Services.Localization;
using Nop.Web.Framework.Validators;
using Nop.Web.Models.Cases;

namespace Nop.Web.Validators.Cases
{
    public partial class CaseDetailPaymentProofValidator : BaseNopValidator<CaseDetailPaymentProofModel>
    {
        public CaseDetailPaymentProofValidator(ILocalizationService localizationService)
        {
            RuleFor(x => x.CasePaymentProofTypeId)
                .GreaterThan(0)
                .WithMessageAwait(localizationService.GetResourceAsync("CaseDetail.Fields.CasePaymentProofType.Required"));

            RuleFor(x => x.PaymentAmount)
                .GreaterThan(0)
                .WithMessageAwait(localizationService.GetResourceAsync("CaseDetail.Fields.PaymentAmount.GreaterThan"));
        }
    }
}