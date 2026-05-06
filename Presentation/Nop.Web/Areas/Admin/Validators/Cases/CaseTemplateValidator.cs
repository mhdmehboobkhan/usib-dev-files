using FluentValidation;
using Nop.Services.Localization;
using Nop.Web.Framework.Validators;
using Nop.Web.Areas.Admin.Models.Cases;

namespace Nop.Web.Areas.Admin.Validators.Cases
{
    public partial class CaseTemplateValidator : BaseNopValidator<CaseTemplateModel>
    {
        public CaseTemplateValidator(ILocalizationService localizationService)
        {
            RuleFor(x => x.Name).NotEmpty().WithMessageAwait(localizationService.GetResourceAsync("Admin.ContentManagement.CaseTemplates.Fields.Name.Required"));
            RuleFor(x => x.Body).NotEmpty().WithMessageAwait(localizationService.GetResourceAsync("Admin.ContentManagement.CaseTemplates.Fields.Body.Required"));
        }
    }
}