using CoreWCF;
using CoreWCF.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using SecureBankService.Contracts;
using SecureBankService.Models;
using System.Security.Claims;

namespace SecureBankService.Services
{
    [ServiceBehavior(IncludeExceptionDetailInFaults = true)]
    public class BankService : IBankService
    {
        private readonly ILogger<BankService> _logger;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IHttpContextAccessor _httpContextAccessor;

        private static readonly Dictionary<string, BankAccount> _accounts = new()
        {
            ["ACC001"] = new BankAccount { AccountNumber = "ACC001", Balance = 10000, Currency = "USD", IsBlocked = false },
            ["ACC002"] = new BankAccount { AccountNumber = "ACC002", Balance = 5000, Currency = "EUR", IsBlocked = false },
            ["ACC003"] = new BankAccount { AccountNumber = "ACC003", Balance = 15000, Currency = "GBP", IsBlocked = true }
        };

        private static readonly List<Transaction> _transactions = new()
        {
            new Transaction { Id = 1, FromAccount = "ACC001", ToAccount = "ACC002", Amount = 100, Timestamp = DateTime.Now.AddDays(-1), Description = "Grocery store" },
            new Transaction { Id = 2, FromAccount = "ACC002", ToAccount = "ACC001", Amount = 500, Timestamp = DateTime.Now.AddDays(-2), Description = "Salary" },
            new Transaction { Id = 3, FromAccount = "ACC001", ToAccount = "ACC003", Amount = 250, Timestamp = DateTime.Now.AddDays(-3), Description = "Utilities" }
        };

        public BankService(
            ILogger<BankService> logger,
            UserManager<ApplicationUser> userManager,
            IHttpContextAccessor httpContextAccessor)
        {
            _logger = logger;
            _userManager = userManager;
            _httpContextAccessor = httpContextAccessor;
        }

        public string GetServiceInfo()
        {
            _logger.LogInformation("Service info requested");
            return "Secure Bank Service v1.0 - Requires authentication for most operations";
        }

        [Authorize]
        public BankAccount GetMyAccount()
        {
            var user = GetCurrentUser();
            _logger.LogInformation($"User {user.Identity?.Name} accessed their account");

            return _accounts["ACC001"];
        }

        [Authorize(Roles = "Operator,Administrator")]
        public List<BankAccount> GetAllAccounts()
        {
            var user = GetCurrentUser();
            _logger.LogInformation($"User {user.Identity?.Name} accessed all accounts");

            return _accounts.Values.ToList();
        }

        [Authorize(Roles = "Administrator")]
        public bool BlockAccount(string accountNumber, bool block)
        {
            var user = GetCurrentUser();

            if (!_accounts.ContainsKey(accountNumber))
                throw new FaultException($"Account {accountNumber} not found");

            _accounts[accountNumber].IsBlocked = block;

            _logger.LogWarning($"User {user.Identity?.Name} {(block ? "blocked" : "unblocked")} account {accountNumber}");

            return true;
        }

        [Authorize]
        public List<Transaction> GetMyTransactions(DateTime from, DateTime to)
        {
            var user = GetCurrentUser();
            _logger.LogInformation($"User {user.Identity?.Name} requested transactions from {from:yyyy-MM-dd} to {to:yyyy-MM-dd}");

            return _transactions
                .Where(t => t.Timestamp >= from && t.Timestamp <= to)
                .ToList();
        }

        public AuthToken Authenticate(string username, string password)
        {
            throw new FaultException("Use HTTP POST /api/auth/login for JWT authentication");
        }

        [Authorize]
        public AuthToken RefreshToken()
        {
            var user = GetCurrentUser();
            _logger.LogInformation($"User {user.Identity?.Name} refreshed token");

            return new AuthToken
            {
                Token = "new-jwt-token-here",
                Expires = DateTime.UtcNow.AddHours(1),
                Roles = GetCurrentUserRoles().ToArray()
            };
        }

        private ClaimsPrincipal GetCurrentUser()
        {
            return _httpContextAccessor.HttpContext?.User ??
                   throw new FaultException("User not authenticated");
        }

        private IEnumerable<string> GetCurrentUserRoles()
        {
            return GetCurrentUser().FindAll(c => c.Type == ClaimTypes.Role).Select(c => c.Value);
        }
    }
}
