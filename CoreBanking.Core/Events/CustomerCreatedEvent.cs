using CoreBanking.Core.Interfaces;


namespace CoreBanking.Core.Events;

public record CustomerCreatedEvent(
    Guid CustomerId,
    string FirstName,
    string LastName,
    string Email,
    string PhoneNumber
) : IDomainEvent
{
    public DateTime OccurredOn { get; init; } = DateTime.UtcNow;
}


