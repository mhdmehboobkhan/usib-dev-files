using FluentValidation;
using Nop.Services.Localization;
using Nop.Web.Framework.Validators;
using Nop.Web.Areas.Admin.Models.Cases;

namespace Nop.Web.Areas.Admin.Validators.Cases
{
    public partial class ComposeAnEmailValidator : BaseNopValidator<ComposeAnEmailModel>
    {
        public ComposeAnEmailValidator(ILocalizationService localizationService)
        {
            RuleFor(x => x.Body).NotEmpty().WithMessageAwait(localizationService.GetResourceAsync("Admin.ComposeAnEmail.Fields.Body.Required"));
        }
    }
}