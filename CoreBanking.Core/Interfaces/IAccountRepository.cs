using CoreBanking.Core.Entities;
using CoreBanking.Core.ValueObjects;
using CoreBankingTest.CORE.Models;

namespace CoreBankingTest.CORE.Interfaces
{
    public interface IAccountRepository
    {
        AccountModel GetById(int id);
        IEnumerable<AccountModel> GetAll();
        void Add(AccountModel account);
        Task<Account> GetByIdAsync(AccountId id);
        Task<Account> GetByAccountNumberAsync(AccountNumber accountNUmber);
        Task AddAsync(Account account);
        Task UpdateAsync(Account account);
        // Task<bool> AccountNumberExistAsync(AccountNUmber accountNumber);
    }
}

