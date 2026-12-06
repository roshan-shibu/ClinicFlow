using ClinicFlow.Data;
using ClinicFlow.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ClinicFlow.Pages.Services;

public class CreateModel : PageModel
{
    private readonly ClinicFlowDbContext _dbContext;

    public CreateModel(ClinicFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [BindProperty]
    public ServiceCatalogItem Input { get; set; } = new();

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        Input.Code = Input.Code.Trim().ToUpperInvariant();
        Input.Name = Input.Name.Trim();
        Input.Description = Input.Description.Trim();

        bool codeAlreadyExists = await _dbContext.ServiceCatalogItems
            .AnyAsync(item => item.Code == Input.Code);

        if (codeAlreadyExists)
        {
            ModelState.AddModelError("Input.Code", "That service code is already in use.");
            return Page();
        }

        _dbContext.ServiceCatalogItems.Add(Input);
        await _dbContext.SaveChangesAsync();

        return RedirectToPage("./Index");
    }
}