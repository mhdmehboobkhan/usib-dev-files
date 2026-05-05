using Nop.Core.Domain.Blogs;
using Nop.Core.Domain.Cases;
using Nop.Core.Domain.Messages;
using Nop.Web.Areas.Admin.Models.Blogs;
using Nop.Web.Areas.Admin.Models.Cases;

namespace Nop.Web.Areas.Admin.Factories
{
    /// <summary>
    /// Represents the case model factory
    /// </summary>
    public partial interface ICaseModelFactory
    {
        /// <summary>
        /// Prepare case detail search model
        /// </summary>
        /// <param name="searchModel">Case detail search model</param>
        /// <returns>Case detail search model</returns>
        Task<CaseDetailSearchModel> PrepareCaseDetailSearchModel(CaseDetailSearchModel searchModel);

        /// <summary>
        /// Prepare paged case detail list model
        /// </summary>
        /// <param name="searchModel">Case detail search model</param>
        /// <returns>Case detail list model</returns>
        Task<CaseDetailListModel> PrepareCaseDetailListModel(CaseDetailSearchModel searchModel);

        /// <summary>
        /// Prepare Case detail model
        /// </summary>
        /// <param name="model">Case detail model</param>
        /// <param name="caseDetail">Case detail</param>
        /// <returns>Case detail model</returns>
        Task<CaseDetailModel> PrepareCaseDetailModel(CaseDetailModel model, CaseDetail caseDetail);

        /// <summary>
        /// Prepare Case detail bail bond model
        /// </summary>
        /// <param name="model">Case detail add model</param>
        /// <param name="caseDetail">Case detail entity</param>
        Task<CaseDetailCreditCardModel> PrepareCaseDetailCreditCardModel(CaseDetailCreditCardModel model, CaseDetail caseDetail);

        /// <summary>
        /// Prepare Case detail fee main model
        /// </summary>
        /// <param name="model">Case Detail fee model</param>
        /// <param name="fee">Case detail fee entity</param>
        /// <param name="caseDetail">Case detail entity</param>
        Task PrepareCaseDetailFeeMainModel(CaseDetailFeeMainModel model, CaseDetailFee fee, CaseDetail caseDetail);

        /// <summary>
        /// Prepare Case detail payment proof model
        /// </summary>
        /// <param name="model">Payment proof model</param>
        /// <param name="caseDetail">Case detail entity</param>
        /// <param name="casePaymentProof">Case payment proof entity</param>
        Task PrepareCaseDetailPaymentProofModel(CaseDetailPaymentProofModel model, CaseDetail caseDetail, CaseDetailPaymentProof casePaymentProof);

        /// <summary>
        /// Prepare the case payment proof list model
        /// </summary>
        /// <param name="searchModel">Case payment proof search model</param>
        /// <returns>Case payment proof list model</returns>
        Task<CaseDetailPaymentProofListModel> PrepareCaseDetailPaymentProofListModel(CaseDetailPaymentProofSearchModel searchModel);

        /// <summary>
        /// Prepare compose an email model
        /// </summary>
        /// <param name="model">Compose an email model</param>
        /// <param name="caseDetail">Case detail</param>
        /// <param name="messageTemplates">Message Templates</param>
        /// <returns>Compose an email model</returns>
        Task<ComposeAnEmailModel> PrepareComposeAnEmail(ComposeAnEmailModel model, CaseDetail caseDetail, MessageTemplate messageTemplates);

        /// <summary>
        /// Prepare paged note template list model
        /// </summary>
        /// <param name="searchModel">Locale resource search model</param>
        /// <returns>Note template list model</returns>
        Task<NoteTemplateListModel> PrepareNoteTemplateListModel(NoteTemplateSearchModel searchModel);

        /// <summary>
        /// Prepare paged case detail notes list model
        /// </summary>
        /// <param name="searchModel">Locale resource search model</param>
        /// <returns>Case detail notes list model</returns>
        Task<CaseDetailNoteListModel> PrepareCaseDetailNoteListModel(CaseDetailNoteSearchModel searchModel);

        /// <summary>
        /// Prepare paged case detail contacts list model
        /// </summary>
        /// <param name="searchModel">Locale resource search model</param>
        /// <returns>Case detail contacts list model</returns>
        Task<CaseDetailContactListModel> PrepareCaseDetailContactListModel(CaseDetailContactSearchModel searchModel);

        /// <summary>
        /// Prepare case template search model
        /// </summary>
        /// <param name="searchModel">Case template search model</param>
        /// <returns>Case template search model</returns>
        Task<CaseTemplateSearchModel> PrepareCaseTemplateSearchModel(CaseTemplateSearchModel searchModel);

        /// <summary>
        /// Prepare paged case template list model
        /// </summary>
        /// <param name="searchModel">Case template search model</param>
        /// <returns>Case template list model</returns>
        Task<CaseTemplateListModel> PrepareCaseTemplateListModel(CaseTemplateSearchModel searchModel);

        /// <summary>
        /// Prepare case template model
        /// </summary>
        /// <param name="model">Case template model</param>
        /// <param name="messageTemplate">Case template</param>
        /// <param name="excludeProperties">Whether to exclude populating of some properties of model</param>
        /// <returns>Case template model</returns>
        Task<CaseTemplateModel> PrepareCaseTemplateModel(CaseTemplateModel model,
            CaseTemplate messageTemplate, bool excludeProperties = false);

        /// <summary>
        /// Prepare case Detail Document model
        /// </summary>
        /// <param name="model">Case Detail Document model</param>
        /// <param name="caseDetailDocument">Case Detail Document</param>
        /// <returns>Case Detail Document model</returns>
        Task<CaseDetailDocumentModel> PrepareCaseDetailDocumentModel(CaseDetailDocumentModel model,
            CaseDetailDownload caseDetailDocument);

        /// <summary>
        /// Prepare paged case detail documents list model
        /// </summary>
        /// <param name="searchModel">Locale resource search model</param>
        /// <returns>Case detail documents list model</returns>
        Task<CaseDetailDocumentListModel> PrepareCaseDetailDocumentsListModel(CaseDetailDocumentSearchModel searchModel);
    }
}