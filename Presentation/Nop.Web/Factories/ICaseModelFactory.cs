using Nop.Core.Domain.Cases;
using Nop.Web.Models.Cases;

namespace Nop.Web.Factories
{
    /// <summary>
    /// Represents the interface of the case model factory
    /// </summary>
    public partial interface ICaseModelFactory
    {
        /// <summary>
        /// Prepare the Case detail list model
        /// </summary>
        /// <param name="searchModel">Case detail search model</param>
        /// <returns>Case detail list model</returns>
        Task<CaseDetailListModel> PrepareCaseDetailListModel(CaseDetailSearchModel searchModel);

        /// <summary>
        /// Prepare Case detail model
        /// </summary>
        /// <param name="model">Case detail model</param>
        /// <param name="caseDetail">Case detail entity</param>
        Task PrepareCaseDetailModel(CaseDetailModel model, CaseDetail caseDetail);

        /// <summary>
        /// Prepare Case detail add model
        /// </summary>
        /// <param name="model">Case detail add model</param>
        /// <param name="caseDetail">Case detail entity</param>
        Task PrepareCaseDetailAddModel(CaseDetailAddModel model, CaseDetail caseDetail);

        /// <summary>
        /// Prepare defendent information model
        /// </summary>
        /// <param name="model">Defendent information model</param>
        /// <param name="caseDetail">Case detail entity</param>
        Task PrepareDefendantInformationModel(DefendantInformationModel model, CaseDetail caseDetail);

        /// <summary>
        /// Prepare Case detail bail bond model
        /// </summary>
        /// <param name="model">Case detail bail bond model</param>
        /// <param name="caseDetail">Case detail entity</param>
        Task PrepareCaseDetailBailBondModel(CaseDetailBailBondModel model, CaseDetail caseDetail);

        /// <summary>
        /// Prepare Case detail bail bond model
        /// </summary>
        /// <param name="model">Case detail add model</param>
        /// <param name="caseDetail">Case detail entity</param>
        Task PrepareCaseDetailCreditCardModel(CaseDetailBailBondModel model, CaseDetail caseDetail);

        /// <summary>
        /// Prepare Case detail mortgage detail model
        /// </summary>
        /// <param name="model">Mortgage Detail model</param>
        /// <param name="caseDetail">Case detail entity</param>
        Task PrepareCaseDetailMortgageDetailModel(CaseDetailMortgageDetailModel model, CaseDetail caseDetail);

        /// <summary>
        /// Prepare Case detail Payment plan model
        /// </summary>
        /// <param name="model">Payment plan model</param>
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
        /// Prepare Case detail fee detail model
        /// </summary>
        /// <param name="model">Case Detail fee model</param>
        /// <param name="caseDetail">Case detail entity</param>
        /// <param name="excludeProperties">Whether to exclude populating of some properties of model</param>
        Task PrepareCaseDetailFeeModel(CaseDetailFeeModel model, CaseDetail caseDetail, bool excludeProperties = false);

        /// <summary>
        /// Prepare the Contact person informations list model
        /// </summary>
        /// <param name="searchModel">Contact person informations search model</param>
        /// <returns>Contact person informations list model</returns>
        Task<ContactInformationListModel> PrepareContactInformationListModel(ContactInformationSearchModel searchModel);

        /// <summary>
        /// Prepare Contact person information model
        /// </summary>
        /// <param name="model">Contact person information model</param>
        /// <param name="contactInformation">Contact person information entity</param>
        Task PrepareContactInformationModel(ContactInformationModel model, ContactPerson contactInformation);

        /// <summary>
        /// Prepare paged case detail documents list model
        /// </summary>
        /// <param name="searchModel">Locale resource search model</param>
        /// <returns>Case detail documents list model</returns>
        Task<CaseDetailDocumentListModel> PrepareCaseDetailDocumentsListModel(CaseDetailDocumentSearchModel searchModel);

        Task PrepareCaseDocumentSigningModel(CaseDocumentSigningModel model, CaseDetail caseDetail);

        Task<bool> AllRequiredDocumentsSignedAsync(int caseDetailId);

        /// <summary>
        /// Prepare paged case detail notes list model
        /// </summary>
        /// <param name="searchModel">Locale resource search model</param>
        /// <returns>Case detail notes list model</returns>
        Task<CaseDetailNoteListModel> PrepareCaseDetailNoteListModel(CaseDetailNoteSearchModel searchModel);
    }
}
