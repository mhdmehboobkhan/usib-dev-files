using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Web.Areas.Admin.Models.Cases
{
    /// <summary>
    /// Represents a case template model
    /// </summary>
    public partial record CaseTemplateModel : BaseNopEntityModel, ILocalizedModel<CaseTemplateLocalizedModel>, IStoreMappingSupportedModel
    {
        #region Ctor

        public CaseTemplateModel()
        {
            Locales = new List<CaseTemplateLocalizedModel>();

            SelectedStoreIds = new List<int>();
            SelectedDocumentTypeIds = new List<int>();
            AvailableStores = new List<SelectListItem>();
            AvailableCountries = new List<SelectListItem>();
            AvailableStates = new List<SelectListItem>();
            AvailableDocumentTypes = new List<SelectListItem>();
        }

        #endregion

        #region Properties
        public string AllowedTokens { get; set; }

        [NopResourceDisplayName("Admin.ContentManagement.CaseTemplates.Fields.Name")]
        public string Name { get; set; }

        [NopResourceDisplayName("Admin.ContentManagement.CaseTemplates.Fields.Body")]
        public string Body { get; set; }

        [NopResourceDisplayName("Admin.ContentManagement.CaseTemplates.Fields.CountryId")]
        public int CountryId { get; set; }

        [NopResourceDisplayName("Admin.ContentManagement.CaseTemplates.Fields.CountryId")]
        public string CountryName { get; set; }

        [NopResourceDisplayName("Admin.ContentManagement.CaseTemplates.Fields.StateProvinceId")]
        public int StateId { get; set; }

        [NopResourceDisplayName("Admin.ContentManagement.CaseTemplates.Fields.StateProvinceId")]
        public string StateProvinceName { get; set; }

        [NopResourceDisplayName("Admin.ContentManagement.CaseTemplates.Fields.IsRequiresSignature")]
        public bool IsRequiresSignature { get; set; }

        [NopResourceDisplayName("Admin.ContentManagement.CaseTemplates.Fields.IsActive")]
        public bool IsActive { get; set; }

        //store mapping
        [NopResourceDisplayName("Admin.ContentManagement.CaseTemplates.Fields.LimitedToStores")]
        public IList<int> SelectedStoreIds { get; set; }

        //document types
        [NopResourceDisplayName("Admin.ContentManagement.CaseTemplates.Fields.DocumentType")]
        public IList<int> SelectedDocumentTypeIds { get; set; }

        [NopResourceDisplayName("Admin.ContentManagement.CaseTemplates.Fields.DocumentType")]
        public string DocumentTypeNames { get; set; }

        public IList<SelectListItem> AvailableStores { get; set; }
        public IList<SelectListItem> AvailableCountries { get; set; }
        public IList<SelectListItem> AvailableStates { get; set; }
        public IList<SelectListItem> AvailableDocumentTypes { get; set; }

        //comma-separated list of stores used on the list page
        [NopResourceDisplayName("Admin.ContentManagement.CaseTemplates.Fields.LimitedToStores")]
        public string ListOfStores { get; set; }

        public IList<CaseTemplateLocalizedModel> Locales { get; set; }

        #endregion
    }

    public partial class CaseTemplateLocalizedModel : ILocalizedLocaleModel
    {
        public CaseTemplateLocalizedModel()
        {
        }

        public int LanguageId { get; set; }

        [NopResourceDisplayName("Admin.ContentManagement.CaseTemplates.Fields.Body")]
        public string Body { get; set; }
    }

    /// <summary>
    /// Represents a case template search model
    /// </summary>
    public partial record CaseTemplateSearchModel : BaseSearchModel
    {
        public CaseTemplateSearchModel()
        {
            AvailableStores = new List<SelectListItem>();
            AvailableStates = new List<SelectListItem>();
            AvailableDocumentTypes = new List<SelectListItem>();
            AvailableActiveOptions = new List<SelectListItem>();
        }

        #region Properties

        [NopResourceDisplayName("Admin.ContentManagement.CaseTemplates.List.SearchTemplateName")]
        public string TemplateName { get; set; }

        [NopResourceDisplayName("Admin.ContentManagement.CaseTemplates.List.SearchStore")]
        public int SearchStoreId { get; set; }

        [NopResourceDisplayName("Admin.ContentManagement.CaseTemplates.List.SearchState")]
        public int SearchStateId { get; set; }

        [NopResourceDisplayName("Admin.ContentManagement.CaseTemplates.List.SearchDocumentType")]
        public int SearchDocumentTypeId { get; set; }

        [NopResourceDisplayName("Admin.ContentManagement.CaseTemplates.List.Active")]
        public int ActiveId { get; set; }

        public IList<SelectListItem> AvailableActiveOptions { get; set; }
        public IList<SelectListItem> AvailableStores { get; set; }
        public IList<SelectListItem> AvailableStates { get; set; }
        public IList<SelectListItem> AvailableDocumentTypes { get; set; }

        #endregion
    }

    /// <summary>
    /// Represents a locale resource list model
    /// </summary>
    public partial record CaseTemplateListModel : BasePagedListModel<CaseTemplateModel>
    {
    }
}