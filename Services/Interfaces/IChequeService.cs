namespace BankingManagementSystem.Services.Interfaces;

public interface IChequeService
{
    Task IssueChequeBookAsync(int accountId, string bookNumber, string firstNo, int leaves);
    Task StopChequeAsync(int accountId, string chequeNumber, string reason, string actor);
    Task ProcessChequePaymentAsync(int accountId, string chequeNumber, string payeeName, decimal amount, string actor);
}
