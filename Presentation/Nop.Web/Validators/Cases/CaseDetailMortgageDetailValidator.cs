using FluentValidation;
using Nop.Core.Domain.Blogs;
using Nop.Core.Domain.Cases;
using Nop.Core.Domain.Customers;
using Nop.Services.Localization;
using Nop.Web.Framework.Validators;
using Nop.Web.Models.Cases;

namespace Nop.Web.Validators.Cases
{
    public partial class CaseDetailMortgageDetailValidator : BaseNopValidator<CaseDetailMortgageDetailModel>
    {
        public CaseDetailMortgageDetailValidator(ILocalizationService localizationService)
        {
            RuleFor(x => x.StreetAddress)
                .NotEmpty()
                .WithMessageAwait(localizationService.GetResourceAsync("CaseDetail.Fields.MortgageDetail.StreetAddress.Required"));

            RuleFor(x => x.City)
                .NotEmpty()
                .WithMessageAwait(localizationService.GetResourceAsync("CaseDetail.Fields.MortgageDetail.City.Required"));

            RuleFor(x => x.ZipPostalCode)
                .NotEmpty()
                .WithMessageAwait(localizationService.GetResourceAsync("CaseDetail.Fields.MortgageDetail.ZipPostalCode.Required"));

            //RuleFor(x => x.NameOnMortgage)
            //    .NotEmpty()
            //    .WithMessageAwait(localizationService.GetResourceAsync("CaseDetail.Fields.MortgageDetail.NameOnMortgage.Required"));

            RuleFor(x => x.IndemnitorOne)
                .NotEmpty()
                .WithMessageAwait(localizationService.GetResourceAsync("CaseDetail.Fields.MortgageDetail.IndemnitorOne.Required"));

            SetDatabaseValidationRules<MortgageDetail>();
        }
    }
}