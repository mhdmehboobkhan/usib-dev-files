using Nop.Data;
using Nop.Services.Cases;
using Nop.Services.Customers;
using Nop.Services.Logging;
using Nop.Services.Payments;
using Nop.Services.ScheduleTasks;

namespace Nop.Plugin.Payments.AuthorizeNet.Services
{
    /// <summary>
    /// Represents a task for check card status and update the transaction valid days if it's bigger than card expire days
    /// Means transaction valid for 15 days but card will expire in 10 so we will update pending valid days with 10
    /// </summary>
    public partial class CardStatusTask : IScheduleTask
    {
        #region Fields

        private readonly IAuthorizeNetService _authorizeNetService;
        private readonly INopDataProvider _dataProvider;
        private readonly ICustomerService _customerService;
        private readonly ILogger _logger;
        private readonly AuthorizeNetPaymentSettings _authorizeNetPaymentSettings;
        private readonly IPaymentPluginManager _paymentPluginManager;
        private readonly IPaymentService _paymentService;
        private readonly ICaseService _caseService;

        #endregion

        #region Ctor

        public CardStatusTask(IAuthorizeNetService authorizeNetService,
            INopDataProvider dataProvider,
            ICustomerService customerService,
            IPaymentPluginManager paymentPluginManager,
            IPaymentService paymentService,
            ILogger logger,
            AuthorizeNetPaymentSettings authorizeNetPaymentSettings,
            ICaseService caseService)
        {
            _authorizeNetService = authorizeNetService;
            _dataProvider = dataProvider;
            _customerService = customerService;
            _paymentPluginManager = paymentPluginManager;
            _paymentService = paymentService;
            _logger = logger;
            _authorizeNetPaymentSettings = authorizeNetPaymentSettings;
            _caseService = caseService;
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
                LinqToDB.Data.DataParameter[] parameters = {
                    new LinqToDB.Data.DataParameter("ExpireDateOfMonth", _authorizeNetPaymentSettings.ExpireDateOfMonth, LinqToDB.DataType.Int32),
                };
                await _dataProvider.QueryProcAsync<int>("CheckCardStatusUpdate", parameters);
            }
        }

        #endregion
    }
}