using FluentValidation;
using Nop.Services.Localization;
using Nop.Web.Framework.Validators;
using Nop.Web.Areas.Admin.Models.Cases;

namespace Nop.Web.Areas.Admin.Validators.Cases
{
    public partial class NoteTemplateValidator : BaseNopValidator<NoteTemplateModel>
    {
        public NoteTemplateValidator(ILocalizationService localizationService)
        {
            RuleFor(x => x.Name).NotEmpty().WithMessageAwait(localizationService.GetResourceAsync("Admin.NoteTemplate.Fields.Name.Required"));
            RuleFor(x => x.Note).NotEmpty().WithMessageAwait(localizationService.GetResourceAsync("Admin.NoteTemplate.Fields.Note.Required"));
        }
    }
}