using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Core;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Directory;
using Nop.Plugin.Payments.AuthorizeNet.Domain;
using Nop.Plugin.Payments.AuthorizeNet.Models;
using Nop.Plugin.Payments.AuthorizeNet.Services;
using Nop.Services;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Directory;
using Nop.Services.Localization;
using Nop.Services.Security;
using Nop.Services.Stores;
using Nop.Web.Framework.Kendoui;
using System.Net;
using System.Text;

namespace Nop.Plugin.Payments.AuthorizeNet.Factories
{
    /// <summary>
    /// Represents the Payment Authorize Net model factory
    /// </summary>
    public partial class PaymentAuthorizeNetModelFactory : IPaymentAuthorizeNetModelFactory
    {
        #region Fields

        private readonly IGenericAttributeService _genericAttributeService;
        private readonly ILocalizationService _localizationService;
        private readonly AuthorizeNetPaymentSettings _authorizeNetPaymentSettings;
        private readonly AddressSettings _addressSettings;
        private readonly IAddressService _addressService;
        private readonly IWorkContext _workContext;
        private readonly IStoreMappingService _storeMappingService;
        private readonly ICountryService _countryService;
        private readonly IStateProvinceService _stateProvinceService;
        private readonly ICustomerService _customerService;
        private readonly IAuthorizeNetService _authorizeNetService;
        private readonly IStoreContext _storeContext;
        private readonly IEncryptionService _encryptionService;

        #endregion

        #region Ctor

        public PaymentAuthorizeNetModelFactory(
            IGenericAttributeService genericAttributeService,
            ILocalizationService localizationService,
            AuthorizeNetPaymentSettings authorizeNetPaymentSettings,
            AddressSettings addressSettings,
            IAddressService addressService,
            IWorkContext workContext,
            IStoreMappingService storeMappingService,
            ICountryService countryService,
            IStateProvinceService stateProvinceService,
            ICustomerService customerService,
            IAuthorizeNetService authorizeNetService,
            IStoreContext storeContext,
            IEncryptionService encryptionService)
        {
            _genericAttributeService = genericAttributeService;
            _localizationService = localizationService;
            _authorizeNetPaymentSettings = authorizeNetPaymentSettings;
            _addressSettings = addressSettings;
            _addressService = addressService;
            _workContext = workContext;
            _storeMappingService = storeMappingService;
            _countryService = countryService;
            _stateProvinceService = stateProvinceService;
            _customerService = customerService;
            _authorizeNetService = authorizeNetService;
            _storeContext = storeContext;
            _encryptionService = encryptionService;
        }

        #endregion

        #region Utilities

        /// <summary>
        /// Prepare HTML string address
        /// </summary>
        /// <param name="address">Address</param>
        protected virtual async Task<string> PrepareModelAddressHtml(Address address)
        {
            var addressHtmlSb = new StringBuilder("<div>");

            if (_addressSettings.CompanyEnabled && !string.IsNullOrEmpty(address.Company))
                addressHtmlSb.AppendFormat("{0}<br />", WebUtility.HtmlEncode(address.Company));

            if (_addressSettings.StreetAddressEnabled && !string.IsNullOrEmpty(address.Address1))
                addressHtmlSb.AppendFormat("{0}<br />", WebUtility.HtmlEncode(address.Address1));

            if (_addressSettings.StreetAddress2Enabled && !string.IsNullOrEmpty(address.Address2))
                addressHtmlSb.AppendFormat("{0}<br />", WebUtility.HtmlEncode(address.Address2));

            if (_addressSettings.CityEnabled && !string.IsNullOrEmpty(address.City))
                addressHtmlSb.AppendFormat("{0}, ", WebUtility.HtmlEncode(address.City));

            if (_addressSettings.CountyEnabled && !string.IsNullOrEmpty(address.County))
                addressHtmlSb.AppendFormat("{0}, ", WebUtility.HtmlEncode(address.County));

            if (_addressSettings.StateProvinceEnabled)
            {
                var stateProvinceName = await _stateProvinceService.GetStateProvinceByAddressAsync(address) is StateProvince stateProvince ? await _localizationService.GetLocalizedAsync(stateProvince, x => x.Name) : null;
                if (!string.IsNullOrEmpty(stateProvinceName))
                {
                    addressHtmlSb.AppendFormat("{0}", WebUtility.HtmlEncode(stateProvinceName));
                }
            }

            if (_addressSettings.ZipPostalCodeEnabled && !string.IsNullOrEmpty(address.ZipPostalCode))
                addressHtmlSb.AppendFormat("{0}<br />", WebUtility.HtmlEncode(address.ZipPostalCode));

            if (_addressSettings.CountryEnabled)
            {
                var countryName = await _countryService.GetCountryByAddressAsync(address) is Country country ? await _localizationService.GetLocalizedAsync(country, x => x.Name) : null;
                if (!string.IsNullOrEmpty(countryName))
                {
                    addressHtmlSb.AppendFormat("{0}", WebUtility.HtmlEncode(countryName));
                }
            }

            addressHtmlSb.Append("</div>");

            return addressHtmlSb.ToString();
        }

        #endregion

        #region Methods

        /// <summary>
        /// Expire years list
        /// </summary>
        /// <returns></returns>
        public virtual List<SelectListItem> ExpireYears()
        {
            var expireYears = new List<SelectListItem>();
            //years
            for (var i = 0; i < 15; i++)
            {
                var year = Convert.ToString(DateTime.Now.Year + i);
                expireYears.Add(new SelectListItem
                {
                    Text = year,
                    Value = year,
                });
            }
            return expireYears;
        }

        /// <summary>
        /// Expire month list
        /// </summary>
        /// <returns></returns>
        public virtual List<SelectListItem> ExpireMonths()
        {
            var expireMonths = new List<SelectListItem>();
            //months
            for (var i = 1; i <= 12; i++)
            {
                var text = i < 10 ? "0" + i : i.ToString();
                expireMonths.Add(new SelectListItem
                {
                    Text = text,
                    Value = text.ToString(),
                });
            }
            return expireMonths;
        }

        /// <summary>
        /// Existing Addresses list
        /// </summary>
        /// <param name="customerId">Customer instance</param>
        /// <returns></returns>
        public virtual async Task<List<SelectListItem>> ExistingAddresses(int customerId)
        {
            var addressesList = new List<SelectListItem>();
            var allAddresses = await _customerService.GetAddressesByCustomerIdAsync(customerId);

            var addresses = await allAddresses
                .WhereAwait(async a =>
                {
                    var country = await _countryService.GetCountryByAddressAsync(a);
                    return !a.CountryId.HasValue ||
                           (country is { Published: true, AllowsBilling: true } &&
                            await _storeMappingService.AuthorizeAsync(country));
                })
                .ToListAsync();

            foreach (var address in addresses)
            {
                var addressLine = $"{address.FirstName} {address.LastName}";

                if (_addressSettings.StreetAddressEnabled && !string.IsNullOrEmpty(address.Address1))
                    addressLine += ", " + address.Address1;

                if (_addressSettings.CityEnabled && !string.IsNullOrEmpty(address.City))
                    addressLine += ", " + address.City;

                if (_addressSettings.CountyEnabled && !string.IsNullOrEmpty(address.County))
                    addressLine += ", " + address.County;

                if (_addressSettings.StateProvinceEnabled)
                {
                    var stateProvince = await _stateProvinceService.GetStateProvinceByAddressAsync(address);
                    addressLine += ", " + (stateProvince != null
                        ? await _localizationService.GetLocalizedAsync(stateProvince, x => x.Name)
                        : "");
                }

                if (_addressSettings.ZipPostalCodeEnabled && !string.IsNullOrEmpty(address.ZipPostalCode))
                    addressLine += " " + address.ZipPostalCode;

                if (_addressSettings.CountryEnabled)
                {
                    var country = await _countryService.GetCountryByAddressAsync(address);
                    addressLine += ", " + (country != null
                        ? await _localizationService.GetLocalizedAsync(country, x => x.Name)
                        : "");
                }

                addressesList.Add(new SelectListItem
                {
                    Text = addressLine,
                    Value = address.Id.ToString(),
                });
            }

            return addressesList;
        }

        /// <summary>
        /// prepare available Card Detail Statuses
        /// </summary>
        /// <returns></returns>
        public virtual async Task<List<SelectListItem>> PrepareCardDetailStatus()
        {
            var items = new List<SelectListItem>();
            var availableStatusItems = await CustomerCardDetailStatus.Good.ToSelectListAsync(false);
            foreach (var statusItem in availableStatusItems)
            {
                items.Add(statusItem);
            }
            items.Insert(0, new SelectListItem { Text = await _localizationService.GetResourceAsync("Admin.Common.All"), Value = "0" });

            return items;
        }

        /// <summary>
        /// Prepare address model
        /// </summary>
        /// <param name="model">Address model</param>
        public virtual async Task PrepareAddressModel(AddressModel model)
        {
            if (model == null)
                throw new ArgumentNullException(nameof(model));

            var customer = await _workContext.GetCurrentCustomerAsync();

            model.Email = customer.Email;
            model.FirstName = customer.FirstName;
            model.LastName = customer.LastName;
            model.Company = customer.Company;
            model.Address1 = customer.StreetAddress;
            model.Address2 = customer.StreetAddress2;
            model.ZipPostalCode = customer.ZipPostalCode;
            model.City = customer.City;
            model.County = customer.County;
            model.PhoneNumber = customer.Phone;
            model.FaxNumber = customer.Fax;

            if (_addressSettings.PrePopulateCountryByCustomer)
            {
                model.CountryId = _addressSettings.CountryEnabled && customer.CountryId != 0 ? customer.CountryId : null;
                model.StateProvinceId = _addressSettings.StateProvinceEnabled && customer.StateProvinceId != 0 ? customer.StateProvinceId : null;
            }

            var countries = await _countryService.GetAllCountriesForBillingAsync((await _workContext.GetWorkingLanguageAsync()).Id);
            //countries and states
            if (_addressSettings.CountryEnabled)
            {
                if (_addressSettings.PreselectCountryIfOnlyOne && countries.Count == 1)
                {
                    model.CountryId = countries[0].Id;
                }
                else
                {
                    model.AvailableCountries.Add(new SelectListItem { Text = await _localizationService.GetResourceAsync("Address.SelectCountry"), Value = "0" });
                }

                foreach (var c in countries)
                {
                    model.AvailableCountries.Add(new SelectListItem
                    {
                        Text = await _localizationService.GetLocalizedAsync(c, x => x.Name),
                        Value = c.Id.ToString(),
                        Selected = c.Id == model.CountryId
                    });
                }

                if (_addressSettings.StateProvinceEnabled)
                {
                    var states = (await _stateProvinceService
                            .GetStateProvincesByCountryIdAsync(model.CountryId ?? 0, (await _workContext.GetWorkingLanguageAsync()).Id))
                        .ToList();
                    if (states.Any())
                    {
                        model.AvailableStates.Add(new SelectListItem { Text = await _localizationService.GetResourceAsync("Address.SelectState"), Value = "0" });

                        foreach (var s in states)
                        {
                            model.AvailableStates.Add(new SelectListItem
                            {
                                Text = await _localizationService.GetLocalizedAsync(s, x => x.Name),
                                Value = s.Id.ToString(),
                                Selected = (s.Id == model.StateProvinceId)
                            });
                        }
                    }
                    else
                    {
                        var anyCountrySelected = model.AvailableCountries.Any(x => x.Selected);
                        model.AvailableStates.Add(new SelectListItem
                        {
                            Text = await _localizationService.GetResourceAsync(anyCountrySelected ? "Address.OtherNonUS" : "Address.SelectState"),
                            Value = "0"
                        });
                    }
                }
            }

            //form fields
            model.CompanyEnabled = _addressSettings.CompanyEnabled;
            model.CompanyRequired = _addressSettings.CompanyRequired;
            model.StreetAddressEnabled = _addressSettings.StreetAddressEnabled;
            model.StreetAddressRequired = _addressSettings.StreetAddressRequired;
            model.StreetAddress2Enabled = _addressSettings.StreetAddress2Enabled;
            model.StreetAddress2Required = _addressSettings.StreetAddress2Required;
            model.ZipPostalCodeEnabled = _addressSettings.ZipPostalCodeEnabled;
            model.ZipPostalCodeRequired = _addressSettings.ZipPostalCodeRequired;
            model.CityEnabled = _addressSettings.CityEnabled;
            model.CityRequired = _addressSettings.CityRequired;
            model.CountyEnabled = _addressSettings.CountyEnabled;
            model.CountyRequired = _addressSettings.CountyRequired;
            model.CountryEnabled = _addressSettings.CountryEnabled;
            model.StateProvinceEnabled = _addressSettings.StateProvinceEnabled;
            model.PhoneEnabled = _addressSettings.PhoneEnabled;
            model.PhoneRequired = _addressSettings.PhoneRequired;
            model.FaxEnabled = _addressSettings.FaxEnabled;
            model.FaxRequired = _addressSettings.FaxRequired;
        }

        public async Task PrepairCustomerCardDetailModel(CustomerCardDetailModel model, CustomerCardDetail customerCardDetail = null)
        {
            if (customerCardDetail != null)
            {
                model.Id = customerCardDetail.Id;
                model.CardholderName = customerCardDetail.CardName;
                model.CardNumber = _encryptionService.DecryptText(customerCardDetail.MaskedCreditCardNumber);
                model.ExpireMonth = customerCardDetail.CardExpirationMonth;
                model.ExpireYear = customerCardDetail.CardExpirationYear;
                model.CardCode = customerCardDetail.CardCvv2;
                model.AvailableAddressId = customerCardDetail.AddressId.ToString();
            }

            model.ExpireYears = ExpireYears();
            model.ExpireMonths = ExpireMonths();
            model.AvailableAddress = await ExistingAddresses((await _workContext.GetCurrentCustomerAsync()).Id);
            var newAddress = await _localizationService.GetResourceAsync("Checkout.NewAddress");
            model.AvailableAddress.Add(new SelectListItem { Text = newAddress, Value = Guid.Empty.ToString() });

            await PrepareAddressModel(model.BillingNewAddress);
        }

        public async Task PrepairCustomerCardDetailSearchModel(CustomerCardDetailSearchModel searchModel)
        {
            searchModel.LeaveDaysLeft = true;
            searchModel.AvailableCardStatuses = await PrepareCardDetailStatus();
            searchModel.AvailableCardStatuses.FirstOrDefault().Selected = true;

            searchModel.SetGridPageSize();
        }

        public async Task<DataSourceResult> CreditCardDetailSearchList(CustomerCardDetailSearchModel searchModel)
        {
            var cardStatusIds = (searchModel.CardStatusIds != null && !searchModel.CardStatusIds.Contains(0))
                ? searchModel.CardStatusIds.ToArray()
                : null;

            var customerCardDetails = await _authorizeNetService.GetCustomerCardDetailsWithTransactionDetail(
                storeId: (await _storeContext.GetCurrentStoreAsync()).Id,
                customerId: searchModel.CustomerId,
                applicantFirstName: searchModel.ApplicantFirstName,
                applicantLastName: searchModel.ApplicantLastName,
                applicantEmail: searchModel.ApplicantEmail,
                leaveDaysLeft: searchModel.LeaveDaysLeft,
                daysLeft: searchModel.DaysLeft,
                cardStatusIds: cardStatusIds,
                pageIndex: searchModel.Page - 1,
                pageSize: searchModel.PageSize);

            var listObj = await customerCardDetails.SelectAwait(async cardDetail =>
            {
                var model = new CustomerCardDetailModel()
                {
                    Id = cardDetail.Id,
                    CustomerId = cardDetail.CustomerId,
                    ExpireMonth = cardDetail.ExpireMonth,
                    CardholderName = cardDetail.CardName,
                    IsOnHold = cardDetail.IsOnHold,
                    CardStatusId = cardDetail.CardStatusId,
                    CardStatus = ((CustomerCardDetailStatus)cardDetail.CardStatusId).ToString(),
                    CustomerName = cardDetail.CustomerName,
                    CustomerEmail = cardDetail.CustomerEmail,
                    CaseDetailId = cardDetail.CaseDetailId,
                    AuthorizationDaysLeft = cardDetail.DaysLeft,
                };
                model.CardNumber = _encryptionService.DecryptText(cardDetail.MaskedCreditCardNumber);

                var address = await _addressService.GetAddressByIdAsync(cardDetail.AddressId);
                if (address != null)
                {
                    model.AddressHtml = await PrepareModelAddressHtml(address);
                }

                return model;
            }).ToListAsync();

            var gridModel = new DataSourceResult
            {
                Data = listObj,
                Total = customerCardDetails.TotalCount
            };

            return gridModel;
        }

        #endregion
    }
}