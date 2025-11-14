using CoreBanking.APP.Common.Interfaces;
using CoreBanking.Core.ValueObjects;



namespace CoreBanking.APP.Accounts.Commands.TransferMoney;

public record TransferMoneyCommand : ICommand
{
    public AccountNumber? SourceAccountNumber { get; init; }
    public AccountNumber? DestinationAccountNumber { get; init; }
    public Money Amount { get; init; } = new Money(0);
    public string Reference { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;



}


