using FluentValidation;
using Nop.Services.Localization;
using Nop.Web.Framework.Validators;
using Nop.Web.Models.Cases;

namespace Nop.Web.Validators.Cases
{
    public partial class CaseDetailBailBondValidator : BaseNopValidator<CaseDetailBailBondModel>
    {
        public CaseDetailBailBondValidator(ILocalizationService localizationService)
        {

            RuleFor(x => x.BailAmount).GreaterThan(0).WithMessageAwait(localizationService.GetResourceAsync("CaseDetail.Fields.BailAmount.GreaterThan"));

            RuleFor(x => x.SelectedCollateralTypeIds)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .WithMessageAwait(localizationService.GetResourceAsync("CaseDetail.Fields.CollateralType.Required"))
            .Must(x => x.Any())
            .WithMessageAwait(localizationService.GetResourceAsync("CaseDetail.Fields.CollateralType.Required"))
            .When(x => x.ValidateCollateralTypes);
        }
    }
}