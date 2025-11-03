
using CoreBanking.Core.Entities;
using CoreBanking.Core.Interfaces;


namespace CoreBanking.Core.Events;


public class AccountCreatedEvent : IDomainEvent
{
    public Account Account { get; }
    public DateTime OccurredOn { get; }

    public AccountCreatedEvent(Account account)
    {
        Account = account;
        OccurredOn = DateTime.UtcNow;
    }
}



