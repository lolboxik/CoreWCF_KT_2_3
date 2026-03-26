using CoreWCF;
using SecureBankService.Contracts;

namespace SecureBankService.Contracts
{
    [ServiceContract]
    public interface IBankService
    {
        [OperationContract]
        string GetServiceInfo();

        [OperationContract]
        BankAccount GetMyAccount();

        [OperationContract]
        List<BankAccount> GetAllAccounts();

        [OperationContract]
        bool BlockAccount(string accountNumber, bool block);

        [OperationContract]
        List<Transaction> GetMyTransactions(DateTime from, DateTime to);

        [OperationContract]
        AuthToken Authenticate(string username, string password);

        [OperationContract]
        AuthToken RefreshToken();
    }
}
