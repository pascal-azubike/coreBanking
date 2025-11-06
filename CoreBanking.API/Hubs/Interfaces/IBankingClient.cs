using System;
using System.Data;
using CoreBanking.API.Hubs.Models;


namespace CoreBanking.API.Hubs.Interfaces;

public interface IBankingClient
{
    // Transaction notifications
    Task ReceiveTransactionNotification(TransactionNotification notification);
    Task ReceiveBalanceUpdate(BalanceUpdate update);

    // System alerts
    Task ReceiveSystemAlert(SystemAlert alert);

    // Fraud detection
    Task ReceiveFraudAlert(FraudAlert alert);

    // Connection management
    Task ConnectionStateChanged(Models.ConnectionState state);
}
