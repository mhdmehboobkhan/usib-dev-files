using Nop.Core;
using Nop.Core.Domain.Cases;

namespace Nop.Services.Cases;

/// <summary>
/// Case template service interface
/// </summary>
public partial interface ICaseTemplateService
{
    #region Case template

    /// <summary>
    /// Delete a case template
    /// </summary>
    /// <param name="caseTemplate">Case template</param>
    Task DeleteCaseTemplate(CaseTemplate caseTemplate);

    /// <summary>
    /// Gets a case template
    /// </summary>
    /// <param name="caseTemplateId">Case template identifier</param>
    /// <returns>Case template</returns>
    Task<CaseTemplate> GetCaseTemplateById(int caseTemplateId);

    /// <summary>
    /// Gets a case template
    /// </summary>
    /// <param name="name">Name</param>
    /// <returns>Case template</returns>
    Task<CaseTemplate> GetCaseTemplateByNoteName(string name);

    /// <summary>
    /// Gets all case template 
    /// </summary>
    /// <param name="note">Note name if not have value load all</param>
    /// <param name="storeId">Store identifier; pass 0 to load all records</param>
    /// <param name="documentTypeId">Document type identifier; pass 0 to load all records</param>
    /// <param name="isActive">A value indicating whether to show hidden records; pass null to load all records</param>
    /// <param name="countryId">Country identifier; pass 0 to load all records</param>
    /// <param name="stateId">State province identifier; pass 0 to load all records</param>
    /// <param name="pageIndex">Page index</param>
    /// <param name="pageSize">Page size</param>
    /// <returns>CaseTemplate</returns>
    Task<IPagedList<CaseTemplate>> GetAllCaseTemplates(string name = null, int storeId = 0,
        int documentTypeId = 0, bool? isActive = null, int countryId = 0, int stateId = 0,
        int pageIndex = 0, int pageSize = int.MaxValue);

    /// <summary>
    /// Gets all case template need to generate
    /// </summary>
    /// <param name="note">Note name if not have value load all</param>
    /// <param name="storeId">Store identifier; pass 0 to load all records</param>
    /// <param name="documentTypeIds">Document types; pass null to load all records</param>
    /// <param name="isActive">A value indicating whether to show hidden records; pass null to load all records</param>
    /// <param name="countryId">Country identifier; pass 0 to load all records</param>
    /// <param name="stateId">State province identifier; pass 0 to load all records</param>
    /// <returns>CaseTemplate</returns>
    Task<IList<CaseTemplate>> GetAllCaseTemplatesForGenerate(string name = null, int storeId = 0,
        List<int> documentTypeIds = null, bool? isActive = null, int countryId = 0, int stateId = 0);

    /// <summary>
    /// Inserts a case template
    /// </summary>
    /// <param name="caseTemplate">Case template</param>
    Task InsertCaseTemplate(CaseTemplate caseTemplate);

    /// <summary>
    /// Updates the case template
    /// </summary>
    /// <param name="caseTemplate">Case template</param>
    Task UpdateCaseTemplate(CaseTemplate caseTemplate);

    /// <summary>
    /// Return case template detail with mapped data
    /// </summary>
    /// <param name="caseTemplate">Case template</param>
    Task<string> MapDataWithVariablesOfCaseTemplate(CaseTemplate caseTemplate, CaseDetail caseDetail);

    #endregion

    #region Case template document types

    /// <summary>
    /// Deletes a case template document type mapping
    /// </summary>
    /// <param name="caseTemplateDocumentType">Case template document type</param>
    Task DeleteCaseTemplateDocumentType(CaseTemplateDocumentType caseTemplateDocumentType);

    /// <summary>
    /// Gets a case template document type mapping collection
    /// </summary>
    /// <param name="caseTemplateId">Case template identifier</param>
    /// <returns> Case template document type mapping collection</returns>
    Task<IList<CaseTemplateDocumentType>> GetCaseTemplateDocumentTypesByCaseTemplateId(int caseTemplateId);

    /// <summary>
    /// Gets a case template document type mapping 
    /// </summary>
    /// <param name="caseTemplateDocumentTypeId">Case template document type mapping identifier</param>
    /// <returns>Case template document type mapping</returns>
    Task<CaseTemplateDocumentType> GetCaseTemplateDocumentTypeById(int caseTemplateDocumentTypeId);

    /// <summary>
    /// Inserts a case template document type mapping
    /// </summary>
    /// <param name="caseTemplateDocumentType">>Case template document type mapping</param>
    Task InsertCaseTemplateDocumentType(CaseTemplateDocumentType caseTemplateDocumentType);

    /// <summary>
    /// Updates the case template document type mapping 
    /// </summary>
    /// <param name="caseTemplateDocumentType">>Case template document type mapping</param>
    Task UpdateCaseTemplateDocumentType(CaseTemplateDocumentType caseTemplateDocumentType);

    /// <summary>
    /// Returns a CaseTemplateDocumentType that has the specified values
    /// </summary>
    /// <param name="source">Source</param>
    /// <param name="caseTemplateId">Product identifier</param>
    /// <param name="documentTypeId">Category identifier</param>
    /// <returns>A CaseTemplateDocumentType that has the specified values; otherwise null</returns>
    CaseTemplateDocumentType FindCaseTemplateDocumentType(IList<CaseTemplateDocumentType> source, int caseTemplateId, int documentTypeId);

    #endregion
}