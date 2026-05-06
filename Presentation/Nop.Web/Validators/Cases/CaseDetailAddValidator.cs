using FluentValidation;
using Nop.Services.Localization;
using Nop.Web.Framework.Validators;
using Nop.Web.Models.Cases;

namespace Nop.Web.Validators.Cases
{
    public partial class CaseDetailAddValidator : BaseNopValidator<CaseDetailAddModel>
    {
        public CaseDetailAddValidator(ILocalizationService localizationService)
        {
            RuleFor(x => x.CaseNumberDetail).NotEmpty().WithMessageAwait(localizationService.GetResourceAsync("CaseDetail.Fields.CaseNumberDetail.Required"));
            RuleFor(x => x.CaseNumberDetail).Length(13, 13).WithMessageAwait(localizationService.GetResourceAsync("CaseDetail.Fields.CaseNumberDetail.LengthValidation"));
            
            RuleFor(x => x.CaseNumberDetail).MustAwait(async (x, context) =>
            {
                if (string.IsNullOrWhiteSpace(x.CaseNumberDetail))
                    return true;

                var firstChar = x.CaseNumberDetail.Substring(0, 1);
                return firstChar.Equals("A", StringComparison.OrdinalIgnoreCase);
            }).WithMessageAwait(localizationService.GetResourceAsync("CaseDetail.Fields.CaseNumberDetail.MustBeANumber"));
        }
    }
}