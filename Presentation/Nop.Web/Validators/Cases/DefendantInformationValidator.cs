using FluentValidation;
using Nop.Core.Domain.Customers;
using Nop.Services.Localization;
using Nop.Web.Framework.Validators;
using Nop.Web.Models.Cases;

namespace Nop.Web.Validators.Cases
{
    public partial class DefendantInformationValidator : BaseNopValidator<DefendantInformationModel>
    {
        public DefendantInformationValidator(ILocalizationService localizationService, CustomerSettings customerSettings)
        {
            RuleFor(x => x.FirstName).NotEmpty().WithMessageAwait(localizationService.GetResourceAsync("DefendantInformation.Fields.FirstName.Required"));
            RuleFor(x => x.LastName).NotEmpty().WithMessageAwait(localizationService.GetResourceAsync("DefendantInformation.Fields.LastName.Required"));
            //RuleFor(x => x.Email).NotEmpty().WithMessageAwait(localizationService.GetResourceAsync("DefendantInformation.Fields.Email.Required"));
            RuleFor(x => x.Email).EmailAddress().WithMessageAwait(localizationService.GetResourceAsync("Common.WrongEmail"));
            RuleFor(x => x.Phone).NotEmpty().WithMessageAwait(localizationService.GetResourceAsync("DefendantInformation.Fields.Phone.Required"));
        }
    }
}