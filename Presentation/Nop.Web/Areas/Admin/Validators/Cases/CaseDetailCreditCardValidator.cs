using FluentValidation;
using Nop.Services.Localization;
using Nop.Web.Framework.Validators;
using Nop.Web.Areas.Admin.Models.Cases;

namespace Nop.Web.Areas.Admin.Validators.Cases
{
    public partial class CaseDetailCreditCardValidator : BaseNopValidator<CaseDetailCreditCardModel>
    {
        public CaseDetailCreditCardValidator(ILocalizationService localizationService)
        {
            RuleFor(x => x.BailAmount).GreaterThan(0).WithMessageAwait(localizationService.GetResourceAsync("Admin.CaseDetail.Fields.BailAmount.GreaterThan"));
        }
    }
}