using FluentValidation;
using Nop.Core.Domain.Cases;
using Nop.Core.Domain.Customers;
using Nop.Services.Localization;
using Nop.Web.Framework.Validators;
using Nop.Web.Models.Cases;

namespace Nop.Web.Validators.Cases
{
    public partial class CaseDetailValidator : BaseNopValidator<CaseDetailModel>
    {
        public CaseDetailValidator(ILocalizationService localizationService)
        {
            RuleFor(x => x.CaseNumberDetail).NotEmpty().WithMessageAwait(localizationService.GetResourceAsync("CaseDetail.Fields.CaseNumberDetail.Required"));
            RuleFor(x => x.CaseNumberDetail).Length(13, 13).WithMessageAwait(localizationService.GetResourceAsync("CaseDetail.Fields.CaseNumberDetail.LengthValidation"));

            RuleFor(x => x.CaseNumberDetail).Must((x, context) =>
            {
                if (string.IsNullOrWhiteSpace(x.CaseNumberDetail))
                    return true;

                var firstChar = x.CaseNumberDetail.Substring(0, 1);
                return firstChar.Equals("A", StringComparison.OrdinalIgnoreCase);
            }).WithMessageAwait(localizationService.GetResourceAsync("CaseDetail.Fields.CaseNumberDetail.MustBeANumber"));

            RuleFor(x => x.BailBondInfo)
                    .SetValidator(new CaseDetailBailBondValidator(localizationService));

            // Trigger child validator only when collateral type is Mortgage
            When(x => x.BailBondInfo.SelectedCollateralTypeIds.Contains((int)CollateralType.Mortgage), () =>
            {
                RuleFor(x => x.MortgageDetail)
                    .SetValidator(new CaseDetailMortgageDetailValidator(localizationService));
            });
        }
    }
}