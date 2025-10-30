using CoreBanking.Core.Entities;
using CoreBanking.Core.ValueObjects;
using CoreBanking.Infrastructure.Data;
using CoreBankingTest.CORE.Interfaces;
using CoreBankingTest.CORE.Models;
using Microsoft.EntityFrameworkCore;
// using CoreBankingTest.CORE.Models;
// using System;
// using System.Collections.Generic;
// using System.Linq;
// using System.Text;
// using System.Threading.Tasks;

// namespace CoreBankingTest.DAL.Repositories
// {
//     public class AccountRepository : IAccountRepository
//     {
//         private readonly List<AccountModel> _accounts = new()
//         {
//             new AccountModel { Id =1 , Name ="Azeez okhamena", Balance =5000, Currency = "Naira"},
//             new AccountModel { Id =2 , Name ="Pascal Azubike", Balance =3000, Currency ="Dollar"}
//         };

//         public IEnumerable<AccountModel> GetAll() => _accounts;
//         public AccountModel GetById(int id) => _accounts.FirstOrDefault(a => a.Id == id);
//         public void Add(AccountModel account) => _accounts.Add(account);

//     }
// }
namespace CoreBanking.Infrastructure.Repositories
{
    public class AccountRepository : IAccountRepository
    {
        private readonly BankingDbContext _context;

        public AccountRepository(BankingDbContext context)
        {
            _context = context;
        }

        public async Task<Account?> GetByIdAsync(AccountId accountId)
        {
            return await _context.Accounts.Include(a => a.Transactions).FirstOrDefaultAsync(a => a.AccountId == accountId);

        }

        public async Task<Account?> GetByAccountNumberAsync(AccountNumber accountNumber)
        {
            return await _context.Accounts
                .Include(a => a.Transactions)
                .FirstOrDefaultAsync(a => a.AccountNumber == accountNumber);
        }

        public async Task<IEnumerable<Account>> GetByCustomerIdAsync(CustomerId customerId)
        {
            return await _context.Accounts
                .Where(a => a.CustomerId == customerId)
                .Include(a => a.Transactions)
                .ToListAsync();
        }

        public async Task AddAsync(Account account)
        {
            await _context.Accounts.AddAsync(account);
        }

        public async Task UpdateAsync(Account account)
        {
            _context.Accounts.Update(account);
            await Task.CompletedTask;
        }

        public async Task<bool> AccountNumberExistsAsync(AccountNumber accountNumber)
        {
            return await _context.Accounts
                .AnyAsync(a => a.AccountNumber == accountNumber);
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
        public AccountModel GetById(int id)
        {
            return null;
        }

        public async Task<List<Account>> GetAllAsync()
        {
            return await _context.Accounts
                .Include(a => a.Transactions)
                .ToListAsync();
        }
        public void Add(AccountModel account) { }

        public IEnumerable<AccountModel> GetAll()
        {
            return null;
        }

    }
}
