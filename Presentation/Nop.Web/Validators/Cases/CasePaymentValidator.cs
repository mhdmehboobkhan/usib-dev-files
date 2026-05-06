using FluentValidation;
using Nop.Core.Domain.Customers;
using Nop.Services.Localization;
using Nop.Web.Framework.Validators;
using Nop.Web.Models.Cases;

namespace Nop.Web.Validators.Cases
{
    public partial class CasePaymentValidator : BaseNopValidator<CasePaymentModel>
    {
        public CasePaymentValidator(ILocalizationService localizationService, CustomerSettings customerSettings)
        {
            RuleFor(x => x.CaseDetailId).NotEqual(0).WithMessageAwait(localizationService.GetResourceAsync("CasePayment.Fields.CaseDetail.Required"));
            RuleFor(x => x.Amount).NotEqual(0).WithMessageAwait(localizationService.GetResourceAsync("CasePayment.Fields.Amount.Required"));
        }
    }
}