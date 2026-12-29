using BankingManagementSystem.Models;

namespace BankingManagementSystem.Services.Interfaces;

public interface IStandingInstructionService
{
    Task<StandingInstruction> CreateStandingInstructionAsync(int fromId, int toId, decimal amount, string frequency, DateTime firstRun, string actor);
    Task SetStandingInstructionStatusAsync(int id, bool active, string actor);
    Task RunStandingInstructionAsync(int id, string actor, bool requireDue = false);
    Task<int> ProcessDueStandingInstructionsAsync(CancellationToken cancellationToken);
}
