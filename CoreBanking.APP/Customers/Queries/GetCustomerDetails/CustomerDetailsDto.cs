
using CoreBanking.APP.Accounts.Queries.GetAccountDetails;
using CoreBanking.APP.Accounts.Queries.GetAccountSummary;

namespace CoreBanking.APP.Customers.Queries.GetCustomerDetails
{
    public record CustomerDetailsDto
    {
        public CustomerId CustomerId { get; init; } = CustomerId.Create();
        public string FirstName { get; init; } = string.Empty;
        public string LastName { get; init; } = string.Empty;
        public string Email { get; init; } = string.Empty;
        public string Phone { get; init; } = string.Empty;
        public string Address { get; init; } = string.Empty;
        public DateTime DateOfBirth { get; init; }
        public DateTime DateRegistered { get; init; }
        public bool IsActive { get; init; }
        public List<AccountDetailsDto> Accounts { get; init; } = new();

    }
}
