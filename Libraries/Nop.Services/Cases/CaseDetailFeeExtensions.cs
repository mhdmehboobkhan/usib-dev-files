using Nop.Core.Domain.Cases;
using System.Collections.Generic;
using System.Linq;

namespace Nop.Services.Cases
{
    public static class CaseDetailFeeExtensions
    {
        public static bool HasActiveFilingFee(this IList<CaseDetailFee> fees)
        {
            return fees.Any(f => f.CaseFillingFee > 0
                              && f.CaseFeeStatusId != (int)CaseFeeStatus.Rejected);
        }

        public static int GetPaidCaseFilingFee(this IList<CaseDetailFee> fees)
        {
            return fees.Where(f => f.CaseFillingFee > 0
                              && f.CaseFeeStatusId != (int)CaseFeeStatus.Rejected).Sum(f => f.CaseFillingFee);
        }

        public static int GetPaidPercentage(this IList<CaseDetailFee> fees)
        {
            return fees
                .Where(f => f.CaseFeeStatusId != (int)CaseFeeStatus.Rejected)
                .Sum(f => f.PercentAgeOfFee);
        }

        /// <summary>
        /// Get all service fee amounts, excluding any rejected fees and filing fee.
        /// </summary>
        /// <param name="fees"></param>
        /// <returns></returns>
        public static decimal GetPaidServiceFeeAmount(this IList<CaseDetailFee> fees)
        {
            return fees
                .Where(f => f.CaseFeeStatusId != (int)CaseFeeStatus.Rejected)
                .Sum(f => f.TransactionFee - f.CaseFillingFee);
        }

        /// <summary>
        /// Get all service fee amounts that marked as paid with filling fee.
        /// </summary>
        /// <param name="fees"></param>
        /// <returns></returns>
        public static decimal GetTotalPaidServiceFeeAmount(this IList<CaseDetailFee> fees)
        {
            return fees
                .Where(f => f.CaseFeeStatusId == (int)CaseFeeStatus.Paid || f.CaseFeeStatusId == (int)CaseFeeStatus.Approved)
                .Sum(f => f.TransactionFee);
        }

        public static CaseFeeStatus GetOverallFeeStatus(this IList<CaseDetailFee> fees, decimal remainingAmount)
        {
            if (!fees.Any())
                return CaseFeeStatus.Pending;

            var nonRejected = fees
                .Where(f => f.CaseFeeStatusId != (int)CaseFeeStatus.Rejected)
                .ToList();

            if (!nonRejected.Any())
                return CaseFeeStatus.Rejected;

            if (remainingAmount > 0 || nonRejected.Any(f => f.CaseFeeStatusId == (int)CaseFeeStatus.Pending))
                return CaseFeeStatus.Pending;

            if (nonRejected.Any(f => f.CaseFeeStatusId == (int)CaseFeeStatus.UnderReview))
                return CaseFeeStatus.UnderReview;

            return CaseFeeStatus.Approved;
        }

        public static string GetFeeStatusColorClass(this CaseFeeStatus status)
        {
            return status switch
            {
                CaseFeeStatus.Pending => "yellow",
                CaseFeeStatus.UnderReview => "blue",
                CaseFeeStatus.Paid => "green",
                CaseFeeStatus.Approved => "green",
                CaseFeeStatus.Rejected => "red",
                _ => "yellow"
            };
        }
    }
}