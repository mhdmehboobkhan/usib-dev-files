using System;
using System.Collections.Generic;
using Nop.Core;
using Nop.Core.Domain.Cases;

namespace Nop.Services.Cases
{
    /// <summary>
    /// Case service interface
    /// </summary>
    public partial interface ICaseService
    {
        #region Case Detail

        /// <summary>
        /// Gets all CaseDetails 
        /// </summary>
        /// <param name="applicantId">ApplicantId identifier</param>
        /// <param name="applicantName">Applicant Name; null to load all records</param>
        /// <param name="defendantName">Defendant Name; null to load all records</param>
        /// <param name="createdFromUtc">Created date from (UTC); null to load all records</param>
        /// <param name="createdToUtc">Created date to (UTC); null to load all records</param>
        /// <param name="pageIndex">Page index</param>
        /// <param name="pageSize">Page size</param>
        /// <param name="caseNumber">Case Number</param>
        /// <param name="contactPersonCustomerId">Contact Person customer identifier</param>
        /// <returns>Case detail</returns>
        Task<IPagedList<CaseDetail>> GetAllCaseDetails(int applicantId = 0, string applicantName = null, string defendantName = null,
            DateTime? createdFromUtc = null, DateTime? createdToUtc = null,
            bool? archived = null, bool? active = null, int caseStatusId = 0,
            int pageIndex = 0, int pageSize = int.MaxValue, string caseNumber = null, int contactPersonCustomerId = 0);

        /// <summary>
        /// Gets a Case detail
        /// </summary>
        /// <param name="caseDetailId">Case detail identifier</param>
        /// <returns>Case detail</returns>
        Task<CaseDetail> GetCaseDetailById(int caseDetailId);

        /// <summary>
        /// Gets a Case detail
        /// </summary>
        /// <param name="caseGuid">Case guid</param>
        /// <returns>Case detail</returns>
        Task<CaseDetail> GetCaseDetailByGuid(Guid caseGuid);

        /// <summary>
        /// Gets a Case detail
        /// </summary>
        /// <param name="caseNumber">Case number</param>
        /// <param name="searchByDetail">true; search case by case detail number, false: by direct case number</param>
        /// <returns>Case detail</returns>
        Task<CaseDetail> GetCaseDetailByCaseNumber(string caseNumber, bool searchByDetail = true);

        /// <summary>
        /// Gets latest Case detail by customer
        /// </summary>
        /// <param name="customerId">Customer identifier</param>
        /// <returns>Case detail</returns>
        Task<CaseDetail> GetLatestCaseDetailByCustomerId(int customerId);

        /// <summary>
        /// Inserts a Case detail
        /// </summary>
        /// <param name="caseDetail">Case detail</param>
        Task InsertCaseDetail(CaseDetail caseDetail);

        /// <summary>
        /// Updates the Case detail
        /// </summary>
        /// <param name="caseDetail">Case detail</param>
        Task UpdateCaseDetail(CaseDetail caseDetail);

        /// <summary>
        /// Delete a Case detail
        /// </summary>
        /// <param name="caseDetail">Case detail</param>
        Task DeleteCaseDetail(CaseDetail caseDetail);

        /// <summary>
        /// Get a Case detail payment overview
        /// </summary>
        /// <param name="caseDetailId">Case detail identifier</param>
        /// <param name="authorizeTranscationId">Customer authorize transcation identifier</param>
        /// <returns>Case detail payment overview</returns>
        Task<CaseDetailPaymentOverview> GetCaseDetailPaymentOverview(int caseDetailId,
            int authorizeTranscationId = 0);

        #endregion

        #region Case detail collateral types

        /// <summary>
        /// Deletes a case detail collateral type mapping
        /// </summary>
        /// <param name="caseDetailCollateralType">Case template document type</param>
        Task DeleteCaseDetailCollateralType(CaseDetailCollateralType caseDetailCollateralType);

        /// <summary>
        /// Gets a case detail collateral type mapping collection
        /// </summary>
        /// <param name="caseDetailId">Case detail identifier</param>
        /// <returns> Case template document type mapping collection</returns>
        Task<IList<CaseDetailCollateralType>> GetCaseDetailCollateralTypesByCaseDetailId(int caseDetailId);

        /// <summary>
        /// Gets a case detail collateral type mapping 
        /// </summary>
        /// <param name="caseDetailCollateralTypeId">Case template document type mapping identifier</param>
        /// <returns>Case template document type mapping</returns>
        Task<CaseDetailCollateralType> GetCaseDetailCollateralTypeById(int caseDetailCollateralTypeId);

        /// <summary>
        /// Inserts a case detail collateral type mapping
        /// </summary>
        /// <param name="caseDetailCollateralType">>Case template document type mapping</param>
        Task InsertCaseDetailCollateralType(CaseDetailCollateralType caseDetailCollateralType);

        /// <summary>
        /// Updates the case detail collateral type mapping 
        /// </summary>
        /// <param name="caseDetailCollateralType">>Case template document type mapping</param>
        Task UpdateCaseDetailCollateralType(CaseDetailCollateralType caseDetailCollateralType);

        /// <summary>
        /// Returns a case detail collateral type that has the specified values
        /// </summary>
        /// <param name="source">Source</param>
        /// <param name="caseDetailId">Product identifier</param>
        /// <param name="collateralTypeId">Category identifier</param>
        /// <returns>A CaseDetailCollateralType that has the specified values; otherwise null</returns>
        CaseDetailCollateralType FindCaseDetailCollateralType(IList<CaseDetailCollateralType> source, int caseDetailId, int collateralTypeId);
        
        #endregion

        #region Case detail credit card payment

        /// <summary>
        /// Deletes a case detail credit card payment
        /// </summary>
        /// <param name="caseDetailCreditCardPayment">Case detail credit card payment</param>
        Task DeleteCaseDetailCreditCardPayment(CaseDetailCreditCardPayment caseDetailCreditCardPayment);

        /// <summary>
        /// Gets list case detail credit card payments
        /// </summary>
        /// <param name="caseDetailId">The case detail identifier</param>
        /// <param name="pageIndex">Page index</param>
        /// <param name="pageSize">Page size</param>
        /// <returns>Case detail credit card payments</returns>
        Task<IPagedList<CaseDetailCreditCardPayment>> GetAllCaseDetailCreditCardPayments(int caseDetailId = 0,
            int pageIndex = 0, int pageSize = int.MaxValue);

        /// <summary>
        /// Gets a case detail credit card payment
        /// </summary>
        /// <param name="caseDetailCreditCardPaymentId">Case detail credit card payment identifier</param>
        /// <returns>Case detail credit card payment</returns>
        Task<CaseDetailCreditCardPayment> GetCaseDetailCreditCardPaymentById(int caseDetailCreditCardPaymentId);

        /// <summary>
        /// Gets a Case detail credit card payment
        /// </summary>
        /// <param name="caseGuid">Case fee guid</param>
        /// <returns>Case detail credit card payment</returns>
        Task<CaseDetailCreditCardPayment> GetCaseDetailCreditCardPaymentByGuid(Guid caseGuid);

        /// <summary>
        /// Gets a Case detail by credit card payment guid
        /// </summary>
        /// <param name="creditCardPaymentGuid">Case fee guid</param>
        /// <returns>Case detail</returns>
        Task<CaseDetail> GetCaseDetailByCreditCardPaymentGuid(Guid creditCardPaymentGuid);

        /// <summary>
        /// Gets a case detail credit card payment using case deatil id
        /// </summary>
        /// <param name="caseDetailId">Case detail identifier</param>
        /// <returns>Case detail credit card payment</returns>
        Task<CaseDetailCreditCardPayment> GetCaseDetailCreditCardPaymentByCaseDetailId(int caseDetailId);

        /// <summary>
        /// Inserts a case detail credit card payment
        /// </summary>
        /// <param name="inspectionDownload">Case detail credit card payment</param>
        Task InsertCaseDetailCreditCardPayment(CaseDetailCreditCardPayment caseDetailCreditCardPayment);

        /// <summary>
        /// Updates a case detail credit card payment
        /// </summary>
        /// <param name="caseDetailCreditCardPayment">Case detail credit card payment</param>
        Task UpdateCaseDetailCreditCardPayment(CaseDetailCreditCardPayment caseDetailCreditCardPayment);

        /// <summary>
        /// Gets a value indicating whether capture from admin panel is allowed
        /// </summary>
        /// <param name="order">Case Detail credit card payment</param>
        /// <returns>A value indicating whether capture from admin panel is allowed</returns>
        Task<bool> CanCaptureCaseDetailCreditCardPayment(CaseDetailCreditCardPayment caseDetailCreditCardPayment);

        /// <summary>
        /// Capture an Case credit card payment (from admin panel)
        /// </summary>
        /// <param name="caseDetail">Case Detail credit card payment</param>
        /// <returns>A list of errors; empty list if no errors</returns>
        Task<IList<string>> CaptureCaseDetailCreditCardPayment(CaseDetailCreditCardPayment caseDetailCreditCardPayment);

        #endregion

        #region Case Detail fee

        /// <summary>
        /// Calculate case service fee
        /// </summary>
        /// <param name="caseDetail">Case detail</param>
        /// <returns>Case service fee</returns>
        Task<decimal> CalculateCaseServiceFee(CaseDetail caseDetail);

        /// <summary>
        /// Case service fee percentage
        /// </summary>
        /// <param name="caseDetail">Case detail</param>
        /// <returns>Case service fee percentage</returns>
        Task<int> CaseServiceFeePercentage(CaseDetail caseDetail);

        /// <summary>
        /// Deletes a case detail fee
        /// </summary>
        /// <param name="caseDetailFee">Case detail fee</param>
        Task DeleteCaseDetailFee(CaseDetailFee caseDetailFee);

        /// <summary>
        /// Gets list case detail fees
        /// </summary>
        /// <param name="caseDetailId">The case detail identifier</param>
        /// <param name="caseDetailDownloadId">The case detail download identifier</param>
        /// <param name="pageIndex">Page index</param>
        /// <param name="pageSize">Page size</param>
        /// <returns>Case detail fees</returns>
        Task<IPagedList<CaseDetailFee>> GetAllCaseDetailFees(int caseDetailId = 0,
            int caseDetailDownloadId = 0, int pageIndex = 0, int pageSize = int.MaxValue);

        /// <summary>
        /// Gets a case detail fee
        /// </summary>
        /// <param name="caseDetailFeeId">Case detail fee identifier</param>
        /// <returns>Case detail fee</returns>
        Task<CaseDetailFee> GetCaseDetailFeeById(int caseDetailFeeId);

        /// <summary>
        /// Gets a Case detail fee
        /// </summary>
        /// <param name="caseGuid">Case fee guid</param>
        /// <returns>Case detail fee</returns>
        Task<CaseDetailFee> GetCaseDetailFeeByGuid(Guid caseGuid);
        
        /// <summary>
        /// Gets a Case detail by fee guid
        /// </summary>
        /// <param name="caseGuid">Case fee guid</param>
        /// <returns>Case detail</returns>
        Task<CaseDetail> GetCaseDetailByFeeGuid(Guid caseGuid);

        /// <summary>
        /// Gets a case detail fee
        /// </summary>
        /// <param name="caseDetailId">Case detail identifier</param>
        /// <returns>Case detail fee</returns>
        Task<CaseDetailFee> GetCaseDetailFeeByCaseDetailId(int caseDetailId);

        /// <summary>
        /// Inserts a case detail fee
        /// </summary>
        /// <param name="inspectionDownload">Case detail fee</param>
        Task InsertCaseDetailFee(CaseDetailFee caseDetailFee);

        /// <summary>
        /// Updates a case detail fee
        /// </summary>
        /// <param name="caseDetailFee">Case detail fee</param>
        Task UpdateCaseDetailFee(CaseDetailFee caseDetailFee);

        #endregion

        #region Defendant Information / Cases

        /// <summary>
        /// Gets a Defendant information
        /// </summary>
        /// <param name="defendantInformationId">Defendant information identifier</param>
        /// <returns>Defendant information</returns>
        Task<DefendantInformation> GetDefendantInformationById(int defendantInformationId);

        /// <summary>
        /// Gets a Defendant information by using case detail identifier
        /// </summary>
        /// <param name="caseDetailId">Case detail identifier</param>
        /// <returns>Defendant information</returns>
        Task<DefendantInformation> GetDefendantInformationByCaseDetailId(int caseDetailId);

        /// <summary>
        /// Inserts a Defendant information
        /// </summary>
        /// <param name="defendantInformation">Defendant information</param>
        Task InsertDefendantInformation(DefendantInformation defendantInformation);

        /// <summary>
        /// Updates the Defendant information
        /// </summary>
        /// <param name="defendantInformation">Defendant information</param>
        Task UpdateDefendantInformation(DefendantInformation defendantInformation);

        /// <summary>
        /// Gets a Defendant case
        /// </summary>
        /// <param name="defendantCaseId">Defendant case identifier</param>
        /// <returns>Defendant case</returns>
        Task<DefendantCase> GetDefendantCaseById(int defendantCaseId);

        /// <summary>
        /// Inserts a Defendant case
        /// </summary>
        /// <param name="defendantCase">Defendant case</param>
        Task InsertDefendantCase(DefendantCase defendantCase);

        /// <summary>
        /// Updates the Defendant case
        /// </summary>
        /// <param name="defendantCase">Defendant case</param>
        Task UpdateDefendantCase(DefendantCase defendantCase);

        #endregion

        #region Mortgage detail / Cases

        /// <summary>
        /// Gets a Mortgage detail
        /// </summary>
        /// <param name="mortgageDetailId">Mortgage detail identifier</param>
        /// <returns>Mortgage detail</returns>
        Task<MortgageDetail> GetMortgageDetailById(int mortgageDetailId);

        /// <summary>
        /// Gets a Mortgage detail by using case detail identifier
        /// </summary>
        /// <param name="caseDetailId">Case detail identifier</param>
        /// <returns>Mortgage detail</returns>
        Task<MortgageDetail> GetMortgageDetailByCaseDetailId(int caseDetailId);

        /// <summary>
        /// Inserts a Mortgage detail
        /// </summary>
        /// <param name="mortgageDetail">Mortgage detail</param>
        Task InsertMortgageDetail(MortgageDetail mortgageDetail);

        /// <summary>
        /// Updates the Mortgage detail
        /// </summary>
        /// <param name="mortgageDetail">Mortgage detail</param>
        Task UpdateMortgageDetail(MortgageDetail mortgageDetail);

        #endregion

        #region Payment proofs / Cases

        /// <summary>
        /// Gets a payment proof detail
        /// </summary>
        /// <param name="paymentProofId">Payment proof detail identifier</param>
        /// <returns>Payment proof detail</returns>
        Task<CaseDetailPaymentProof> GetCaseDetailPaymentProofById(int paymentProofId);

        /// <summary>
        /// Gets all payment proofs
        /// </summary>
        /// <param name="caseDetailId">Case detail identifier</param>
        /// <param name="statusId">Payment proof status</param>
        /// <param name="typeId">Case payment proof type</param>
        /// <param name="pageIndex">Page index</param>
        /// <param name="pageSize">Page size</param>
        /// <param name="getOnlyTotalCount">A value in indicating whether you want to load only total number of records. Set to "true" if you don't want to load data from database</param>
        /// <returns>Payment proofs detail</returns>
        Task<IPagedList<CaseDetailPaymentProof>> GetAllCaseDetailPaymentProofs(int caseDetailId, int statusId = 0, int typeId = 0,
            int pageIndex = 0, int pageSize = int.MaxValue, bool getOnlyTotalCount = false);

        /// <summary>
        /// Gets a case detail payment proof linked with document download
        /// </summary>
        /// <param name="caseDetailDownloadId">Case detail download identifier</param>
        /// <returns>Case detail payment proof</returns>
        Task<CaseDetailPaymentProof> GetCaseDetailPaymentProofByDownloadId(int caseDetailDownloadId);

        /// <summary>
        /// Gets a case detail payment proof linked with fee
        /// </summary>
        /// <param name="caseDetailFeeId">Case detail fee identifier</param>
        /// <returns>Case detail payment proof</returns>
        Task<CaseDetailPaymentProof> GetCaseDetailPaymentProofByFeeIdAsync(int caseDetailFeeId);

        /// <summary>
        /// Inserts a payment proof detail
        /// </summary>
        /// <param name="mortgageDetail">Payment proof detail</param>
        Task InsertCaseDetailPaymentProof(CaseDetailPaymentProof paymentProof);

        /// <summary>
        /// Updates the payment proof detail
        /// </summary>
        /// <param name="mortgageDetail">Payment proof detail</param>
        Task UpdateCaseDetailPaymentProof(CaseDetailPaymentProof paymentProof);

        #endregion

        #region Contact person informations

        /// <summary>
        /// Delete a Contact person informations and set related customer deleted
        /// </summary>
        /// <param name="contactPerson">Contact person informations</param>
        Task DeleteContactPerson(ContactPerson contactPerson);

        /// <summary>
        /// Gets a Contact person informations
        /// </summary>
        /// <param name="contactPersonId">Contact person informations identifier</param>
        /// <returns>Contact person informations</returns>
        Task<ContactPerson> GetContactPersonById(int contactPersonId);

        /// <summary>
        /// Gets all Contact person informations 
        /// </summary>
        /// <param name="applicantId">Applicant identifier; 0 if you want to get all records</param>
        /// <param name="caseDetailId">Case detail identifier; 0 if you want to get all records</param>
        /// <param name="customerId">Customer identifier; 0 if you want to get all records</param>
        /// <param name="pageIndex">Page index</param>
        /// <param name="pageSize">Page size</param>
        /// <param name="getOnlyTotalCount">A value in indicating whether you want to load only total number of records. Set to "true" if you don't want to load data from database</param>
        /// <returns>Contact person informations</returns>
        Task<IPagedList<ContactPerson>> GetAllContactPersons(int applicantId = 0,
            int caseDetailId = 0, int customerId = 0, int pageIndex = 0, int pageSize = int.MaxValue,
            bool getOnlyTotalCount = false);

        /// <summary>
        /// Inserts a Contact person information
        /// </summary>
        /// <param name="contactPerson">Contact person information</param>
        Task InsertContactPerson(ContactPerson contactPerson);

        /// <summary>
        /// Updates the Contact person information
        /// </summary>
        /// <param name="contactPerson">Contact person information</param>
        Task UpdateContactPerson(ContactPerson contactPerson);

        /// <summary>
        /// Delete a Contact person case
        /// </summary>
        /// <param name="contactPersonCase">Contact person case</param>
        Task DeleteContactPersonCase(ContactPersonCase contactPersonCase);

        /// <summary>
        /// Gets a Contact person case
        /// </summary>
        /// <param name="contactPersonCaseId">Contact person case identifier</param>
        /// <returns>Contact person case</returns>
        Task<ContactPersonCase> GetContactPersonCaseById(int contactPersonCaseId);

        /// <summary>
        /// Gets all Contact person case 
        /// </summary>
        /// <param name="contactPersonId">ContactPerson identifier; 0 if you want to get all records</param>
        /// <param name="pageIndex">Page index</param>
        /// <param name="pageSize">Page size</param>
        /// <returns>Contact person informations</returns>
        Task<IPagedList<ContactPersonCase>> GetAllContactPersonCases(int contactPersonId = 0, int pageIndex = 0, int pageSize = int.MaxValue);

        /// <summary>
        /// Inserts a Contact person case
        /// </summary>
        /// <param name="contactPersonCase">Contact person case</param>
        Task InsertContactPersonCase(ContactPersonCase contactPersonCase);

        /// <summary>
        /// Updates the Contact person case
        /// </summary>
        /// <param name="contactPersonCase">Contact person case</param>
        Task UpdateContactPersonCase(ContactPersonCase contactPersonCase);

        #endregion

        #region Case detail note

        /// <summary>
        /// Delete a case detail note
        /// </summary>
        /// <param name="caseDetailNote">Case detail note</param>
        Task DeleteCaseDetailNote(CaseDetailNote caseDetailNote);

        /// <summary>
        /// Gets a case detail note
        /// </summary>
        /// <param name="caseDetailNoteId">Case detail note identifier</param>
        /// <returns>Case detail note</returns>
        Task<CaseDetailNote> GetCaseDetailNoteById(int caseDetailNoteId);

        /// <summary>
        /// Gets a case detail note
        /// </summary>
        /// <param name="note">Case detail note</param>
        /// <param name="caseDetailId">Case detail identifier, if 0 load any otherwise load from specified case</param>
        /// <returns>Case detail note</returns>
        Task<CaseDetailNote> GetCaseDetailNoteByNote(string note, int caseDetailId = 0);

        /// <summary>
        /// Gets all case detail note 
        /// </summary>
        /// <param name="note">Note name if not have value load all</param>
        /// <param name="caseDetailId">Case Detail Id if not have value load all, or load for specific case</param>
        /// <param name="displayToCustomer">DisplayToCustomer if not have value load all</param>
        /// <param name="pageIndex">Page index</param>
        /// <param name="pageSize">Page size</param>
        /// <param name="showSystemGenerated">ShowSystemGenerated if true show system generated too otherwise only default</param>
        /// <returns>Contact person informations</returns>
        Task<IPagedList<CaseDetailNote>> GetAllCaseDetailNotes(string note = null, int caseDetailId = 0,
            bool? displayToCustomer = null, int pageIndex = 0, int pageSize = int.MaxValue, bool showSystemGenerated = false);

        /// <summary>
        /// Inserts a case detail note
        /// </summary>
        /// <param name="caseDetailNote">Case detail note</param>
        Task InsertCaseDetailNote(CaseDetailNote caseDetailNote);

        /// <summary>
        /// Updates the case detail note
        /// </summary>
        /// <param name="caseDetailNote">Case detail note</param>
        Task UpdateCaseDetailNote(CaseDetailNote caseDetailNote);

        #endregion

        #region Case Detail Download

        /// <summary>
        /// Deletes a case detail download
        /// </summary>
        /// <param name="caseDetailDownload">Case detail download</param>
        Task DeleteCaseDetailDownload(CaseDetailDownload caseDetailDownload);

        /// <summary>
        /// Gets list case detail downloads by case detail identifier
        /// </summary>
        /// <param name="caseDetailId">The case detail identifier</param>
        /// <param name="customerId">The customer identifier</param>
        /// <param name="accept">null to load all and 1 to load for accepted</param>
        /// <param name="pageIndex">Page index</param>
        /// <param name="pageSize">Page size</param>
        /// <param name="documentTypes">null to load all</param>
        /// <returns>Case detail downloads</returns>
        Task<IPagedList<CaseDetailDownload>> GetAllCaseDetailDownloads(int caseDetailId = 0, int customerId = 0, bool? accept = null,
            int pageIndex = 0, int pageSize = int.MaxValue, int[] documentTypes = null);

        /// <summary>
        /// Gets a case detail download
        /// </summary>
        /// <param name="caseDetailDownloadId">Case detail download identifier</param>
        /// <returns>Case detail download</returns>
        Task<CaseDetailDownload> GetCaseDetailDownloadById(int caseDetailDownloadId);

        /// <summary>
        /// Inserts a case detail download
        /// </summary>
        /// <param name="inspectionDownload">Case detail download</param>
        Task InsertCaseDetailDownload(CaseDetailDownload caseDetailDownload);

        /// <summary>
        /// Updates a case detail download
        /// </summary>
        /// <param name="caseDetailDownload">Case detail download</param>
        Task UpdateCaseDetailDownload(CaseDetailDownload caseDetailDownload);

        #endregion
    }
}