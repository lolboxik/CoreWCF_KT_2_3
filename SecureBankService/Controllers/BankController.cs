using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SecureBankService.Contracts;
using SecureBankService.Services;

namespace SecureBankService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class BankController : ControllerBase
    {
        private readonly BankService _bankService;
        private readonly ILogger<BankController> _logger;

        public BankController(BankService bankService, ILogger<BankController> logger)
        {
            _bankService = bankService;
            _logger = logger;
        }

        [HttpGet("service-info")]
        [AllowAnonymous]
        public IActionResult GetServiceInfo()
        {
            return Ok(_bankService.GetServiceInfo());
        }

        [HttpGet("my-account")]
        public IActionResult GetMyAccount()
        {
            try
            {
                var account = _bankService.GetMyAccount();
                return Ok(account);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting account");
                return StatusCode(500, ex.Message);
            }
        }

        [HttpGet("all-accounts")]
        [Authorize(Roles = "Operator,Administrator")]
        public IActionResult GetAllAccounts()
        {
            try
            {
                var accounts = _bankService.GetAllAccounts();
                return Ok(accounts);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all accounts");
                return StatusCode(500, ex.Message);
            }
        }

        [HttpPost("block-account")]
        [Authorize(Roles = "Administrator")]
        public IActionResult BlockAccount([FromBody] BlockAccountRequest request)
        {
            try
            {
                var result = _bankService.BlockAccount(request.AccountNumber, request.Block);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error blocking account");
                return StatusCode(500, ex.Message);
            }
        }

        [HttpGet("my-transactions")]
        public IActionResult GetMyTransactions([FromQuery] DateTime from, [FromQuery] DateTime to)
        {
            try
            {
                var transactions = _bankService.GetMyTransactions(from, to);
                return Ok(transactions);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting transactions");
                return StatusCode(500, ex.Message);
            }
        }

        [HttpPost("refresh-token")]
        public IActionResult RefreshToken()
        {
            try
            {
                var token = _bankService.RefreshToken();
                return Ok(token);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error refreshing token");
                return StatusCode(500, ex.Message);
            }
        }
    }

    public class BlockAccountRequest
    {
        public string AccountNumber { get; set; } = string.Empty;
        public bool Block { get; set; }
    }
}
