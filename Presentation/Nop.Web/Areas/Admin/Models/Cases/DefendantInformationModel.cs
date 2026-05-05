using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Mvc.ModelBinding;
using Nop.Web.Framework.Models;

namespace Nop.Web.Areas.Admin.Models.Cases
{
    /// <summary>
    /// Represents a defendant information post model
    /// </summary>
    public partial record DefendantInformationModel : BaseNopEntityModel
    {
        public DefendantInformationModel()
        {
            AvailableCountries = new List<SelectListItem>();
            AvailableCountriesOfBirth = new List<SelectListItem>();
        }

        public int CustomerId { get; set; }

        [NopResourceDisplayName("Admin.DefendantInformation.Fields.FullName")]
        public string FullName { get; set; }

        [NopResourceDisplayName("Admin.DefendantInformation.Fields.FirstName")]
        public string FirstName { get; set; }

        [NopResourceDisplayName("Admin.DefendantInformation.Fields.LastName")]
        public string LastName { get; set; }

        [NopResourceDisplayName("Admin.DefendantInformation.Fields.DateOfBirth")]
        public int? DateOfBirthDay { get; set; }
        [NopResourceDisplayName("Admin.DefendantInformation.Fields.DateOfBirth")]
        public int? DateOfBirthMonth { get; set; }
        [NopResourceDisplayName("Admin.DefendantInformation.Fields.DateOfBirth")]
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

        [NopResourceDisplayName("Admin.DefendantInformation.Fields.Country")]
        public int CountryId { get; set; }

        public string CountryName { get; set; }

        [NopResourceDisplayName("Admin.DefendantInformation.Fields.BirthCountry")]
        public int BirthCountryId { get; set; }
        public string BirthCountryName { get; set; }

        [NopResourceDisplayName("Admin.DefendantInformation.Fields.StateProvince")]
        public int StateProvinceId { get; set; }

        public string StateProvinceName { get; set; }

        [NopResourceDisplayName("Admin.DefendantInformation.Fields.DetnetionCenter")]
        public string DetnetionCenter { get; set; }

        [NopResourceDisplayName("Admin.DefendantInformation.Fields.Email")]
        public string Email { get; set; }

        [NopResourceDisplayName("Admin.DefendantInformation.Fields.StreetAddress")]
        public string StreetAddress { get; set; }

        [NopResourceDisplayName("Admin.DefendantInformation.Fields.City")]
        public string City { get; set; }

        [NopResourceDisplayName("Admin.DefendantInformation.Fields.ZipPostalCode")]
        public string ZipPostalCode { get; set; }

        [NopResourceDisplayName("Admin.DefendantInformation.Fields.Phone")]
        public string Phone { get; set; }

        public IList<SelectListItem> AvailableCountries { get; set; }
        public IList<SelectListItem> AvailableCountriesOfBirth { get; set; }
    }
}