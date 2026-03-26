using System.Runtime.Serialization;

namespace SecureBankService.Contracts
{
    [DataContract]
    public class BankAccount
    {
        [DataMember] public string AccountNumber { get; set; } = string.Empty;
        [DataMember] public decimal Balance { get; set; }
        [DataMember] public string Currency { get; set; } = string.Empty;
        [DataMember] public bool IsBlocked { get; set; }
    }

    [DataContract]
    public class Transaction
    {
        [DataMember] public int Id { get; set; }
        [DataMember] public string FromAccount { get; set; } = string.Empty;
        [DataMember] public string ToAccount { get; set; } = string.Empty;
        [DataMember] public decimal Amount { get; set; }
        [DataMember] public DateTime Timestamp { get; set; }
        [DataMember] public string Description { get; set; } = string.Empty;
    }

    [DataContract]
    public class AuthToken
    {
        [DataMember] public string Token { get; set; } = string.Empty;
        [DataMember] public DateTime Expires { get; set; }
        [DataMember] public string[] Roles { get; set; } = Array.Empty<string>();
    }
}
