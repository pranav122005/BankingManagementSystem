using BankingManagementSystem.Models;

namespace BankingManagementSystem.Services.Interfaces;

public interface IMemberService
{
    Task<Member> CreateMemberAsync(string fullName, string? phone, string? email, string? address, string? identityNumber, string actor);
    Task UpdateMemberAsync(int id, string fullName, string? phone, string? email, string? address, string? status, string actor);
}
