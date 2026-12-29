using BankingManagementSystem.Data;
using BankingManagementSystem.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace BankingManagementSystem.Pages;

public class ShareCertificateModel(BankingDbContext db) : PageModel
{
    public ShareCertificate? Certificate { get; private set; }
    public Member? Member { get; private set; }
    public ShareClass? ShareClass { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        Certificate = await db.ShareCertificates.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (Certificate is null) return NotFound();
        Member = await db.Members.AsNoTracking().FirstOrDefaultAsync(x => x.Id == Certificate.MemberId);
        ShareClass = await db.ShareClasses.AsNoTracking().FirstOrDefaultAsync(x => x.Id == Certificate.ShareClassId);
        if (Member is null || ShareClass is null) return NotFound();
        return Page();
    }
}
