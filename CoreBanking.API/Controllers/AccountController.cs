using CoreBanking.Core.ValueObjects;
using CoreBankingTest.CORE.Interfaces;
using CoreBankingTest.CORE.Models;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using System.Security.Principal;

namespace CoreBankingTest.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AccountController : ControllerBase
    {
        private readonly IAccountRepository _accountRepository;

        public AccountController(IAccountRepository accountRepository)
        {
            _accountRepository = accountRepository;
        }

        [HttpGet]
        public IActionResult GetAllAccounts()
        {
            var accounts = _accountRepository.GetAll();
            return Ok(accounts);
        }

        [HttpPost("create")]
        public IActionResult CreateAnAccount([FromBody] AccountModel accounts)
        {
            _accountRepository.Add(accounts);
            return Ok($"Account have been created");
        }

        // [HttpGet("{id}")]
        // public IActionResult GetAccount(int id)
        // {
        //     var acoount = _accountRepository.GetById(id);
        //     if (acoount == null)
        //     {

        //         return NotFound($"Account with the Id {id} not found");
        //     }
        //     return Ok(acoount);
        // }
        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetAccount(Guid id)
        {
            var accountId = AccountId.Create(id);

            var account = await _accountRepository.GetByIdAsync(accountId);
            if (account == null)
                return NotFound($"Account with ID {id} not found.");

            return Ok(account);
        }
    }
}
