using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;
using Nop.Web.Models.Customer;
using System.ComponentModel.DataAnnotations;

namespace Nop.Web.Models.Cases
{
    public partial record DefendantInformationModel : BaseNopEntityModel
    {
        public DefendantInformationModel()
        {
            AvailableCountriesOfBirth = new List<SelectListItem>();
            AvailableCountries = new List<SelectListItem>();
            AvailableStates = new List<SelectListItem>();
            OtherPhoneNumbers = new List<CustomerOtherPhoneNumberModel>();
        }

        public int CustomerId { get; set; }
        public int CaseDetailId { get; set; }

        [NopResourceDisplayName("DefendantInformation.Fields.FirstName")]
        public string FirstName { get; set; }

        [NopResourceDisplayName("DefendantInformation.Fields.LastName")]
        public string LastName { get; set; }

        [UIHint("DateNullable")]
        [NopResourceDisplayName("DefendantInformation.Fields.DateOfBirth")]
        public DateTime? DateOfBirth { get; set; }

        [NopResourceDisplayName("Account.Fields.DateOfBirth")]
        public int? DateOfBirthDay { get; set; }
        [NopResourceDisplayName("Account.Fields.DateOfBirth")]
        public int? DateOfBirthMonth { get; set; }
        [NopResourceDisplayName("Account.Fields.DateOfBirth")]
        public int? DateOfBirthYear { get; set; }
        public DateTime? ParseDateOfBirth()
        {
            if (!DateOfBirthYear.HasValue || !DateOfBirthMonth.HasValue || !DateOfBirthDay.HasValue)
                return null;

            DateTime? dateOfBirth = null;
            try
            {
                dateOfBirth = new DateTime(DateOfBirthYear.Value, DateOfBirthMonth.Value, DateOfBirthDay.Value);
            }
            catch { }
            return dateOfBirth;
        }

        [NopResourceDisplayName("DefendantInformation.Fields.Country")]
        public int CountryId { get; set; }

        [NopResourceDisplayName("DefendantInformation.Fields.BirthCountry")]
        public int BirthCountryId { get; set; }

        [NopResourceDisplayName("DefendantInformation.Fields.BirthCountry")]
        public string BirthCountry { get; set; }

        [NopResourceDisplayName("DefendantInformation.Fields.StateProvince")]
        public int StateProvinceId { get; set; }

        [NopResourceDisplayName("DefendantInformation.Fields.City")]
        public string City { get; set; }

        [NopResourceDisplayName("DefendantInformation.Fields.DetnetionCenter")]
        public string DetnetionCenter { get; set; }

        [NopResourceDisplayName("DefendantInformation.Fields.Email")]
        public string Email { get; set; }

        [NopResourceDisplayName("DefendantInformation.Fields.StreetAddress")]
        public string StreetAddress { get; set; }

        [NopResourceDisplayName("DefendantInformation.Fields.ZipPostalCode")]
        public string ZipPostalCode { get; set; }

        [NopResourceDisplayName("DefendantInformation.Fields.Phone")]
        public string Phone { get; set; }

        public int CaseStepId { get; set; }

        public IList<SelectListItem> AvailableCountriesOfBirth { get; set; }
        public IList<SelectListItem> AvailableCountries { get; set; }

        public IList<SelectListItem> AvailableStates { get; set; }

        public IList<CustomerOtherPhoneNumberModel> OtherPhoneNumbers { get; set; }

    }
}
