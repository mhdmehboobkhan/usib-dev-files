using Nop.Data;
using Nop.Services.Logging;
using Nop.Services.Payments;
using Nop.Services.ScheduleTasks;

namespace Nop.Plugin.Payments.AuthorizeNet.Services
{
    /// <summary>
    /// Represents a task to update pending valid days at daily basis
    /// </summary>
    public partial class TransactionPendingValidDaysTask : IScheduleTask
    {
        #region Fields

        private readonly IAuthorizeNetService _authorizeNetService;
        private readonly INopDataProvider _dataProvider;
        private readonly IPaymentPluginManager _paymentPluginManager;
        private readonly IPaymentService _paymentService;
        private readonly ILogger _logger;
        private readonly AuthorizeNetPaymentSettings _authorizeNetPaymentSettings;

        #endregion

        #region Ctor

        public TransactionPendingValidDaysTask(IAuthorizeNetService authorizeNetService,
            INopDataProvider dataProvider,
            IPaymentPluginManager paymentPluginManager,
            IPaymentService paymentService,
            ILogger logger,
            AuthorizeNetPaymentSettings authorizeNetPaymentSettings)
        {
            _authorizeNetService = authorizeNetService;
            _dataProvider = dataProvider;
            _paymentPluginManager = paymentPluginManager;
            _paymentService = paymentService;
            _logger = logger;
            _authorizeNetPaymentSettings = authorizeNetPaymentSettings;
        }

        #endregion

        #region Methods

        /// <summary>
        /// Executes a task
        /// </summary>
        public async Task ExecuteAsync()
        {
            var processor = await AuthorizeNetDefaults.GetAuthorizeNetPaymentProcessor(_paymentPluginManager);
            if (processor != null)
            {
                //invoke stored procedure
                await _dataProvider.QueryProcAsync<int>("CheckTransactionPendingValidDays");
            }
        }

        #endregion
    }
}