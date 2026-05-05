using Nop.Core.Caching;
using System;
using System.Collections.Generic;
using System.Text;

namespace Nop.Plugin.Payments.AuthorizeNet.Services
{
    /// <summary>
    /// Represents constant system names
    /// </summary>
    public static partial class AuthorizeNetConstants
    {
        #region Cache

        /// <summary>
        /// Cache key for customer card details
        /// </summary>
        /// <remarks>
        /// {0} : page index
        /// {1} : page size
        /// {2} : current store ID
        /// {3} : customer ID
        /// </remarks>
        public static CacheKey CustomerCardDetailAllKey => new("Nop.customercarddetail.all-{0}-{1}-{2}-{3}-{4}-{5}");
        public static CacheKey CustomerCardDetailByCustomerIdKey => new("Nop.authorizenetmerchantaccount.bycustomerid-{0}");

        public static string CustomerCardDetailPatternKey = "Nop.customercarddetail.";

        public static CacheKey CustomerCardDetailAuthorizeInfoByCustomerIdKey => new("Nop.customercarddetailauthorizeinfo.bycustomerid-{0}");

        public static string CustomerCardDetailAuthorizeInfoPatternKey = "Nop.customercarddetailauthorizeinfo.";

        /// <summary>
        /// Cache key for customer card details
        /// </summary>
        /// <remarks>
        /// {0} : page index
        /// {1} : page size
        /// {2} : current store ID
        /// {3} : login id
        /// {4} : active
        /// </remarks>
        public static CacheKey AuthorizeNetMerchantAccountAllKey => new("Nop.authorizenetmerchantaccount.all-{0}-{1}-{2}-{3}-{4}");

        public static CacheKey AuthorizeNetMerchantAccountByLoginIdKey => new("Nop.authorizenetmerchantaccount.byloginid-{0}");

        public static string AuthorizeNetMerchantAccountPatternKey = "Nop.authorizenetmerchantaccount.";

        /// <summary>
        /// Cache key for card transaction expire details
        /// </summary>
        /// <remarks>
        /// {0} : page index
        /// {1} : page size
        /// {2} : card name
        /// {3} : active
        /// </remarks>
        public static CacheKey CardTransactionExpireDetailAllKey => new("Nop.cardtransactionexpiredetail.all-{0}-{1}-{2}-{3}-{4}");

        public static CacheKey CardTransactionExpireDetailIsDefaultKey => new("Nop.cardtransactionexpiredetail.isdefault");

        public static CacheKey CardTransactionExpireDetailBySequenceKey => new("Nop.cardtransactionexpiredetail.bysequence-{0}-{1}");
        public static CacheKey CardTransactionExpireDetailByNameKey => new("Nop.cardtransactionexpiredetail.byname-{0}");

        public static string CardTransactionExpireDetailPatternKey = "Nop.cardtransactionexpiredetail.";

        public static CacheKey CardSequenceAllKey => new("Nop.cardsequence.all-{0}-{1}-{2}");
        public static CacheKey CardSequenceByNumberKey => new("Nop.cardsequence.bynumber-{0}");

        public static string CardSequencePatternKey = "Nop.cardsequence.";

        #endregion

        #region Schedule Tasks

        public const string ExpireScheduleTaskServiceType = "Nop.Plugin.Payments.AuthorizeNet.Services.TransactionStatusTask";
        public const string CardStatusTaskServiceType = "Nop.Plugin.Payments.AuthorizeNet.Services.CardStatusTask";
        public const string TransactionPendingValidDaysTaskServiceType = "Nop.Plugin.Payments.AuthorizeNet.Services.TransactionPendingValidDaysTask";

        #endregion

        #region Messages

        /// <summary>
        /// Represents system name of notification about expire transaction info
        /// </summary>
        public const string SendAuthorizeNetTransactionExpireAdminNotification = "ExpireAuthorizeNetTransaction.Notification";

        /// <summary>
        /// Represents system name of notification about success transaction info
        /// </summary>
        public const string SendAuthorizeNetTransactionSuccessAdminNotification = "AuthorizeNetTransactionSuccessAdmin.Notification";

        /// <summary>
        /// Represents system name of notification about failure transaction info
        /// </summary>
        public const string SendAuthorizeNetTransactionFailureAdminNotification = "AuthorizeNetTransactionFailureAdmin.Notification";

        /// <summary>
        /// Represents system name of notification about failure transaction info
        /// </summary>
        public const string SendAuthorizeNetTransactionFailureAuthorizedNotificationFirst = "AuthorizeNetTransactionFailureAuthorized.Notification";

        /// <summary>
        /// Represents system name of notification about failure transaction info
        /// </summary>
        public const string SendAuthorizeNetTransactionFailureAuthorizedNotificationSecond = "AuthorizeNetTransactionFailureAuthorized.NotificationSecond";

        /// <summary>
        /// Represents system name of notification about failure transaction info
        /// </summary>
        public const string SendAuthorizeNetTransactionFailureAuthorizedNotificationThird = "AuthorizeNetTransactionFailureAuthorized.NotificationThird";

        /// <summary>
        /// Represents system name of notification about customer card detail add
        /// </summary>
        public const string SendCustomerCardDetailAddNotification = "CustomerCardDetailAdd.Notification";

        #endregion
    }
}