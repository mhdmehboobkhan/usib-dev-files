using FluentValidation;
using Nop.Services.Localization;
using Nop.Web.Framework.Validators;
using Nop.Web.Areas.Admin.Models.Cases;

namespace Nop.Web.Areas.Admin.Validators.Cases
{
    public partial class CaseDetailValidator : BaseNopValidator<CaseDetailModel>
    {
        public CaseDetailValidator(ILocalizationService localizationService)
        {

            RuleFor(x => x.CaseNumberDetail).NotEmpty().WithMessageAwait(localizationService.GetResourceAsync("Admin.CaseDetail.Fields.CaseNumberDetail.Required")).When(x => x.IsEdit);
            RuleFor(x => x.CaseNumberDetail).Length(13, 13).WithMessageAwait(localizationService.GetResourceAsync("Admin.CaseDetail.Fields.CaseNumberDetail.LengthValidation")).When(x => x.IsEdit);

            RuleFor(x => x.CaseNumberDetail).Must((x, context) =>
            {
                if (string.IsNullOrWhiteSpace(x.CaseNumberDetail))
                    return true;

                var firstChar = x.CaseNumberDetail.Substring(0, 1);
                return firstChar.Equals("A", StringComparison.OrdinalIgnoreCase);
            }).WithMessageAwait(localizationService.GetResourceAsync("Admin.CaseDetail.Fields.CaseNumberDetail.MustBeANumber")).When(x => x.IsEdit);

            RuleFor(x => x.BailAmount).GreaterThan(0).WithMessageAwait(localizationService.GetResourceAsync("Admin.CaseDetail.Fields.BailAmount.GreaterThan"));
        }
    }
}