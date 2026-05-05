using Microsoft.AspNetCore.Mvc;
using Nop.Core.Domain.Cases;
using Nop.Core.Events;
using Nop.Services.Cases;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Messages;
using Nop.Services.Security;
using Nop.Services.Seo;
using Nop.Services.Stores;
using Nop.Web.Areas.Admin.Factories;
using Nop.Web.Areas.Admin.Infrastructure.Mapper.Extensions;
using Nop.Web.Areas.Admin.Models.Cases;
using Nop.Web.Framework.Mvc.Filters;
using System.Threading.Tasks;

namespace Nop.Web.Areas.Admin.Controllers
{
    public partial class CaseTemplateController : BaseAdminController
    {
        #region Fields

        private readonly ICustomerActivityService _customerActivityService;
        private readonly IEventPublisher _eventPublisher;
        private readonly ILocalizationService _localizationService;
        private readonly ICaseModelFactory _caseModelFactory;
        private readonly ICaseService _caseService;
        private readonly ICaseTemplateService _caseTemplateService;
        private readonly IPermissionService _permissionService;
        private readonly IStoreMappingService _storeMappingService;
        private readonly IStoreService _storeService;
        private readonly IUrlRecordService _urlRecordService;
        private readonly ILocalizedEntityService _localizedEntityService;
        private readonly IBaseAdminModelFactory _baseAdminModelFactory;
        private readonly INotificationService _notificationService;

        #endregion

        #region Ctor

        public CaseTemplateController(ICustomerActivityService customerActivityService,
            IEventPublisher eventPublisher,
            ILocalizationService localizationService,
            ICaseModelFactory caseModelFactory,
            ICaseService caseService,
            ICaseTemplateService caseTemplateService,
            IPermissionService permissionService,
            IStoreMappingService storeMappingService,
            IStoreService storeService,
            IUrlRecordService urlRecordService,
            ILocalizedEntityService localizedEntityService,
            IBaseAdminModelFactory baseAdminModelFactory,
            INotificationService notificationService)
        {
            _customerActivityService = customerActivityService;
            _eventPublisher = eventPublisher;
            _localizationService = localizationService;
            _caseModelFactory = caseModelFactory;
            _caseService = caseService;
            _caseTemplateService = caseTemplateService;
            _permissionService = permissionService;
            _storeMappingService = storeMappingService;
            _storeService = storeService;
            _urlRecordService = urlRecordService;
            _localizedEntityService = localizedEntityService;
            _baseAdminModelFactory = baseAdminModelFactory;
            _notificationService = notificationService;
        }

        #endregion

        #region Utilities

        protected virtual async Task UpdateLocales(CaseTemplate caseTemplate, CaseTemplateModel model)
        {
            foreach (var localized in model.Locales)
            {
                await _localizedEntityService.SaveLocalizedValueAsync(caseTemplate,
                    x => x.Body,
                    localized.Body,
                    localized.LanguageId);
            }
        }

        protected virtual async Task SaveDocumentTypeMappings(CaseTemplate caseTemplate, CaseTemplateModel model)
        {
            if (model.SelectedDocumentTypeIds.Any(x => x == 0))
            {
                model.SelectedDocumentTypeIds = new List<int>();
                await _baseAdminModelFactory.PrepareCaseTemplateDocumentType(model.AvailableDocumentTypes, withSpecialDefaultItem: false);
                foreach (var item in model.AvailableDocumentTypes)
                    model.SelectedDocumentTypeIds.Add(Convert.ToInt32(item.Value));
            }

            var existingCaseTemplateDocumentTypes = await _caseTemplateService.GetCaseTemplateDocumentTypesByCaseTemplateId(caseTemplate.Id);

            //delete document types
            foreach (var existingCaseTemplateDocumentType in existingCaseTemplateDocumentTypes)
                if (!model.SelectedDocumentTypeIds.Contains(existingCaseTemplateDocumentType.DocumentTypeId))
                    await _caseTemplateService.DeleteCaseTemplateDocumentType(existingCaseTemplateDocumentType);

            //add document types
            foreach (var documentTypeId in model.SelectedDocumentTypeIds)
            {
                if (_caseTemplateService.FindCaseTemplateDocumentType(existingCaseTemplateDocumentTypes, caseTemplate.Id, documentTypeId) == null)
                {
                    await _caseTemplateService.InsertCaseTemplateDocumentType(new CaseTemplateDocumentType
                    {
                        CaseTemplateId = caseTemplate.Id,
                        DocumentTypeId = documentTypeId,
                    });
                }
            }
        }

        #endregion

        #region Methods        

        #region Case template items

        public virtual IActionResult Index()
        {
            return RedirectToAction("List");
        }

        [CheckPermission(StandardPermission.Cases.CASETEMPLATES_VIEW)]
        public virtual async Task<IActionResult> List()
        {
            //prepare model
            var model = await _caseModelFactory.PrepareCaseTemplateSearchModel(new CaseTemplateSearchModel());

            return View(model);
        }

        [HttpPost]
        [CheckPermission(StandardPermission.Cases.CASETEMPLATES_VIEW)]
        public virtual async Task<IActionResult> List(CaseTemplateSearchModel searchModel)
        {
            //prepare model
            var model = await _caseModelFactory.PrepareCaseTemplateListModel(searchModel);

            return Json(model);
        }

        [CheckPermission(StandardPermission.Cases.CASETEMPLATES_CREATE_EDIT_DELETE)]
        public virtual async Task<IActionResult> Create()
        {
            //prepare model
            var model = await _caseModelFactory.PrepareCaseTemplateModel(new CaseTemplateModel(), null);

            return View(model);
        }

        [HttpPost, ParameterBasedOnFormName("save-continue", "continueEditing")]
        [CheckPermission(StandardPermission.Cases.CASETEMPLATES_CREATE_EDIT_DELETE)]
        public virtual async Task<IActionResult> Create(CaseTemplateModel model, bool continueEditing)
        {
            if (ModelState.IsValid)
            {
                var caseTemplate = model.ToEntity<CaseTemplate>();
                caseTemplate.CreatedOnUtc = DateTime.UtcNow;
                await _caseTemplateService.InsertCaseTemplate(caseTemplate);

                //activity log
                await _customerActivityService.InsertActivityAsync("AddNewCaseTemplate",
                    string.Format(await _localizationService.GetResourceAsync("ActivityLog.AddNewCaseTemplate"), caseTemplate.Id), caseTemplate);
                //Stores
                await _storeMappingService.SaveStoreMappingsAsync(caseTemplate, model.SelectedStoreIds);

                //document types
                await SaveDocumentTypeMappings(caseTemplate, model);

                //locales
                await UpdateLocales(caseTemplate, model);

                _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.ContentManagement.CaseTemplate.CaseTemplates.Added"));

                if (!continueEditing)
                    return RedirectToAction("List");

                return RedirectToAction("Edit", new { id = caseTemplate.Id });
            }

            //prepare model
            model = await _caseModelFactory.PrepareCaseTemplateModel(model, null, true);

            //if we got this far, something failed, redisplay form
            return View(model);
        }

        [CheckPermission(StandardPermission.Cases.CASETEMPLATES_CREATE_EDIT_DELETE)]
        public virtual async Task<IActionResult> Edit(int id)
        {
            //try to get a news item with the specified id
            var caseTemplate = await _caseTemplateService.GetCaseTemplateById(id);
            if (caseTemplate == null || caseTemplate.Deleted)
                return RedirectToAction("List");

            //prepare model
            var model = await _caseModelFactory.PrepareCaseTemplateModel(null, caseTemplate);

            return View(model);
        }

        [HttpPost, ParameterBasedOnFormName("save-continue", "continueEditing")]
        [CheckPermission(StandardPermission.Cases.CASETEMPLATES_CREATE_EDIT_DELETE)]
        public virtual async Task<IActionResult> Edit(CaseTemplateModel model, bool continueEditing)
        {
            //try to get a news item with the specified id
            var caseTemplate = await _caseTemplateService.GetCaseTemplateById(model.Id);
            if (caseTemplate == null || caseTemplate.Deleted)
                return RedirectToAction("List");

            if (ModelState.IsValid)
            {
                caseTemplate = model.ToEntity(caseTemplate);
                await _caseTemplateService.UpdateCaseTemplate(caseTemplate);

                //activity log
                await _customerActivityService.InsertActivityAsync("EditCaseTemplate",
                    string.Format(await _localizationService.GetResourceAsync("ActivityLog.EditCaseTemplate"), caseTemplate.Id), caseTemplate);

                //stores
                await _storeMappingService.SaveStoreMappingsAsync(caseTemplate, model.SelectedStoreIds);

                //document types
                await SaveDocumentTypeMappings(caseTemplate, model);

                //locales
                await UpdateLocales(caseTemplate, model);

                _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.ContentManagement.CaseTemplate.CaseTemplates.Updated"));

                if (!continueEditing)
                    return RedirectToAction("List");

                return RedirectToAction("Edit", new { id = caseTemplate.Id });
            }

            //prepare model
            model = await _caseModelFactory.PrepareCaseTemplateModel(model, caseTemplate, true);

            //if we got this far, something failed, redisplay form
            return View(model);
        }

        [HttpPost]
        [CheckPermission(StandardPermission.Cases.CASETEMPLATES_CREATE_EDIT_DELETE)]
        public virtual async Task<IActionResult> Delete(int id)
        {
            //try to get a news item with the specified id
            var caseTemplate = await _caseTemplateService.GetCaseTemplateById(id);
            if (caseTemplate == null)
                return RedirectToAction("List");

            await _caseTemplateService.DeleteCaseTemplate(caseTemplate);

            //activity log
            await _customerActivityService.InsertActivityAsync("DeleteCaseTemplate",
                string.Format(await _localizationService.GetResourceAsync("ActivityLog.DeleteCaseTemplate"), caseTemplate.Id), caseTemplate);

            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.ContentManagement.CaseTemplate.CaseTemplates.Deleted"));

            return RedirectToAction("List");
        }

        #endregion

        #endregion
    }
}