using CoreBankingTest.CORE.Interfaces;
using CoreBankingTest.CORE.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoreBankingTest.DAL.Repositories
{
    public class AccountRepository : IAccountRepository
    {
        private readonly List<AccountModel> _accounts = new()
        {
            new AccountModel { Id =1 , Name ="Azeez okhamena", Balance =5000, Currency = "Naira"},
            new AccountModel { Id =2 , Name ="Pascal Azubike", Balance =3000, Currency ="Dollar"}
        };

        public IEnumerable<AccountModel> GetAll() => _accounts;
        public AccountModel GetById(int id) => _accounts.FirstOrDefault(a => a.Id == id);
        public void Add(AccountModel account) => _accounts.Add(account);

    }
}
