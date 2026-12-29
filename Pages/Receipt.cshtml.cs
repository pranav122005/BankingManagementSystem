using BankingManagementSystem.Data;
using BankingManagementSystem.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace BankingManagementSystem.Pages;

public class ReceiptModel(BankingDbContext db) : PageModel
{
    public BankingTransaction? Transaction { get; private set; }
    public async Task<IActionResult> OnGetAsync(long id)
    {
        Transaction = await db.BankingTransactions.AsNoTracking()
            .Include(x => x.Member).Include(x => x.FromAccount).Include(x => x.ToAccount)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (Transaction is null) return NotFound();
        return Page();
    }
}
