using SecureBankService.Contracts;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using HttpClientAlias = System.Net.Http.HttpClient;

namespace HttpClient
{
    public class BankServiceClient
    {
        private readonly string _baseUrl;
        private string? _currentToken;
        private string[] _currentRoles = Array.Empty<string>();
        private string _currentUserName = string.Empty;
        private readonly HttpClientAlias _httpClient;

        public BankServiceClient(string baseUrl)
        {
            _baseUrl = baseUrl;
            _httpClient = new HttpClientAlias
            {
                BaseAddress = new Uri(baseUrl)
            };
            _httpClient.DefaultRequestHeaders.Accept.Add(
                new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));

            ServicePointManager.ServerCertificateValidationCallback = (sender, cert, chain, sslPolicyErrors) => true;
        }

        public string CurrentToken => _currentToken ?? string.Empty;
        public string[] CurrentRoles => _currentRoles;
        public string CurrentUserName => _currentUserName;
        public bool IsAuthenticated => !string.IsNullOrEmpty(_currentToken);

        public async Task<string> LoginAsync(string username, string password)
        {
            var response = await _httpClient.PostAsJsonAsync(
                "/api/auth/login",
                new { Username = username, Password = password });

            response.EnsureSuccessStatusCode();

            var result = await response.Content.ReadFromJsonAsync<LoginResponse>();
            _currentToken = result!.Token;
            _currentUserName = username;

            var handler = new JwtSecurityTokenHandler();
            var jwtToken = handler.ReadJwtToken(_currentToken);
            _currentRoles = jwtToken.Claims
                .Where(c => c.Type == "role" || c.Type == "http://schemas.microsoft.com/ws/2008/06/identity/claims/role")
                .Select(c => c.Value)
                .ToArray();

            return _currentToken;
        }

        public void Logout()
        {
            _currentToken = null;
            _currentUserName = string.Empty;
            _currentRoles = Array.Empty<string>();
        }

        public string GetServiceInfo()
        {
            var response = _httpClient.GetStringAsync("/api/bank/service-info").Result;
            return response;
        }

        public BankAccount GetMyAccount()
        {
            EnsureAuthenticated();
            AddTokenHeader();

            var response = _httpClient.GetStringAsync("/api/bank/my-account").Result;
            return JsonSerializer.Deserialize<BankAccount>(response, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            })!;
        }

        public List<BankAccount> GetAllAccounts()
        {
            EnsureAuthenticated();
            AddTokenHeader();

            var response = _httpClient.GetStringAsync("/api/bank/all-accounts").Result;
            return JsonSerializer.Deserialize<List<BankAccount>>(response, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            })!;
        }

        public bool BlockAccount(string accountNumber, bool block)
        {
            EnsureAuthenticated();
            AddTokenHeader();

            var content = new StringContent(
                JsonSerializer.Serialize(new { AccountNumber = accountNumber, Block = block }),
                Encoding.UTF8,
                "application/json");

            var response = _httpClient.PostAsync("/api/bank/block-account", content).Result;
            response.EnsureSuccessStatusCode();

            return true;
        }

        public List<Transaction> GetMyTransactions(DateTime from, DateTime to)
        {
            EnsureAuthenticated();
            AddTokenHeader();

            var response = _httpClient.GetStringAsync(
                $"/api/bank/my-transactions?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}").Result;

            return JsonSerializer.Deserialize<List<Transaction>>(response, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            })!;
        }

        public AuthToken RefreshToken()
        {
            EnsureAuthenticated();
            AddTokenHeader();

            var content = new StringContent("", Encoding.UTF8, "application/json");
            var response = _httpClient.PostAsync("/api/bank/refresh-token", content).Result;
            response.EnsureSuccessStatusCode();

            return JsonSerializer.Deserialize<AuthToken>(response.Content.ReadAsStringAsync().Result, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            })!;
        }

        private void EnsureAuthenticated()
        {
            if (string.IsNullOrEmpty(_currentToken))
                throw new InvalidOperationException("Not authenticated. Please login first.");
        }

        private void AddTokenHeader()
        {
            _httpClient.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _currentToken);
        }
    }

    public class LoginResponse
    {
        public string Token { get; set; } = string.Empty;
    }

    class Program
    {
        static BankServiceClient _client = null!;
        static bool _running = true;

        static void Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            _client = new BankServiceClient("https://localhost:5001");

            Console.WriteLine("Bank Service Client");
            Console.WriteLine();

            while (_running)
            {
                if (!_client.IsAuthenticated)
                {
                    ShowLoginMenu();
                }
                else
                {
                    ShowMainMenu();
                }
            }
        }

        static void ShowLoginMenu()
        {
            Console.WriteLine("1. Login as Client");
            Console.WriteLine("2. Login as Operator");
            Console.WriteLine("3. Login as Administrator");
            Console.WriteLine("4. Custom login");
            Console.WriteLine("5. Get Service Info (no auth)");
            Console.WriteLine("0. Exit");
            Console.Write("Select: ");

            var choice = Console.ReadLine();

            switch (choice)
            {
                case "1":
                    TryLogin("client_user", "Password123!");
                    break;
                case "2":
                    TryLogin("operator_user", "Password123!");
                    break;
                case "3":
                    TryLogin("admin_user", "Password123!");
                    break;
                case "4":
                    Console.Write("Username: ");
                    var username = Console.ReadLine()!;
                    Console.Write("Password: ");
                    var password = ReadPassword();
                    TryLogin(username, password);
                    break;
                case "5":
                    try
                    {
                        var info = _client.GetServiceInfo();
                        Console.WriteLine($"Info: {info}");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error: {ex.InnerException?.Message ?? ex.Message}");
                    }
                    break;
                case "0":
                    _running = false;
                    break;
            }
            Console.WriteLine();
        }

        static void ShowMainMenu()
        {
            Console.WriteLine($"Logged in as: {_client.CurrentUserName}");
            Console.WriteLine($"Roles: {string.Join(", ", _client.CurrentRoles)}");
            Console.WriteLine();
            Console.WriteLine("1. View My Account");
            Console.WriteLine("2. View My Transactions");

            if (_client.CurrentRoles.Contains("Operator") || _client.CurrentRoles.Contains("Administrator"))
            {
                Console.WriteLine("3. View All Accounts");
            }

            if (_client.CurrentRoles.Contains("Administrator"))
            {
                Console.WriteLine("4. Block/Unblock Account");
            }

            Console.WriteLine("R. Refresh Token");
            Console.WriteLine("L. Logout");
            Console.Write("Select: ");

            var choice = Console.ReadLine()?.ToUpper();

            try
            {
                switch (choice)
                {
                    case "1":
                        ViewMyAccount();
                        break;
                    case "2":
                        ViewTransactions();
                        break;
                    case "3" when _client.CurrentRoles.Contains("Operator") || _client.CurrentRoles.Contains("Administrator"):
                        ViewAllAccounts();
                        break;
                    case "4" when _client.CurrentRoles.Contains("Administrator"):
                        BlockUnblockAccount();
                        break;
                    case "R":
                        RefreshToken();
                        break;
                    case "L":
                        _client.Logout();
                        Console.WriteLine("Logged out successfully");
                        break;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.InnerException?.Message ?? ex.Message}");
            }
            Console.WriteLine();
        }

        static void TryLogin(string username, string password)
        {
            try
            {
                _client.LoginAsync(username, password).Wait();
                Console.WriteLine($"Logged in as {username} (Roles: {string.Join(", ", _client.CurrentRoles)})");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Login failed: {ex.InnerException?.Message ?? ex.Message}");
            }
        }

        static void ViewMyAccount()
        {
            var account = _client.GetMyAccount();
            Console.WriteLine("ACCOUNT DETAILS:");
            Console.WriteLine($"  Account Number: {account.AccountNumber}");
            Console.WriteLine($"  Balance: {account.Balance} {account.Currency}");
            Console.WriteLine($"  Currency: {account.Currency}");
            Console.WriteLine($"  Status: {(account.IsBlocked ? "BLOCKED" : "ACTIVE")}");
        }

        static void ViewTransactions()
        {
            Console.Write("From date (YYYY-MM-DD): ");
            var fromStr = Console.ReadLine()!;
            Console.Write("To date (YYYY-MM-DD): ");
            var toStr = Console.ReadLine()!;

            if (!DateTime.TryParse(fromStr, out var from))
                from = DateTime.Now.AddDays(-30);
            if (!DateTime.TryParse(toStr, out var to))
                to = DateTime.Now;

            var transactions = _client.GetMyTransactions(from, to);

            Console.WriteLine("TRANSACTION HISTORY:");
            Console.WriteLine("ID     Date        Description      Amount    From -> To");
            Console.WriteLine("--------------------------------------------------------");

            foreach (var t in transactions)
            {
                Console.WriteLine($"{t.Id,-6} {t.Timestamp:yyyy-MM-dd,-11} {t.Description,-15} {t.Amount,8} {t.FromAccount} -> {t.ToAccount}");
            }

            Console.WriteLine($"-----------------------------------------------------");
            Console.WriteLine($"Total transactions: {transactions.Count}");
        }

        static void ViewAllAccounts()
        {
            var accounts = _client.GetAllAccounts();

            Console.WriteLine("ALL ACCOUNTS:");
            Console.WriteLine("Account #      Balance        Currency   Status");
            Console.WriteLine("--------------------------------------------------------");

            foreach (var acc in accounts)
            {
                var status = acc.IsBlocked ? "BLOCKED" : "ACTIVE";
                Console.WriteLine($"{acc.AccountNumber,-14} {acc.Balance,13} {acc.Currency,-9} {status}");
            }

            Console.WriteLine("------------------------------------------------------");
            Console.WriteLine($"Total accounts: {accounts.Count}");
        }

        static void BlockUnblockAccount()
        {
            Console.Write("Enter account number: ");
            var accountNumber = Console.ReadLine()!;

            Console.Write("Block (yes/no): ");
            var blockStr = Console.ReadLine()?.ToLower();
            var block = blockStr == "yes" || blockStr == "y";

            _client.BlockAccount(accountNumber, block);
            Console.WriteLine($"Account {accountNumber} {(block ? "BLOCKED" : "UNBLOCKED")} successfully");
        }

        static void RefreshToken()
        {
            var newToken = _client.RefreshToken();
            Console.WriteLine($"Token refreshed. New expiry: {newToken.Expires:yyyy-MM-dd HH:mm:ss}");
        }

        static string ReadPassword()
        {
            var password = new StringBuilder();
            while (true)
            {
                var key = Console.ReadKey(true);
                if (key.Key == ConsoleKey.Enter)
                {
                    Console.WriteLine();
                    break;
                }
                if (key.Key == ConsoleKey.Backspace && password.Length > 0)
                {
                    password.Remove(password.Length - 1, 1);
                    Console.Write("\b \b");
                }
                else if (!char.IsControl(key.KeyChar))
                {
                    password.Append(key.KeyChar);
                    Console.Write("*");
                }
            }
            return password.ToString();
        }
    }
}
