using System;
using CoreBanking.APP.Common.Models;

namespace CoreBanking.APP.BackgroundJobs;


public interface IAccountMaintenanceService
{
    Task<AccountMaintenanceResult> CleanupInactiveAccountsAsync(CancellationToken cancellationToken = default);
    Task<AccountMaintenanceResult> ArchiveOldTransactionsAsync(DateTime cutoffDate, CancellationToken cancellationToken = default);
    Task<AccountMaintenanceResult> ValidateAccountDataAsync(CancellationToken cancellationToken = default);
    Task<AccountMaintenanceResult> UpdateAccountStatusesAsync(CancellationToken cancellationToken = default);
}
