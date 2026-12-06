using ClinicFlow.Data;
using ClinicFlow.Models;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ClinicFlow.Pages.Services;

public class IndexModel : PageModel
{
    private readonly ClinicFlowDbContext _dbContext;

    public List<ServiceCatalogItem> ServiceCatalogItems { get; private set; } = new();

    public IndexModel(ClinicFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task OnGetAsync()
    {
        ServiceCatalogItems = await _dbContext.ServiceCatalogItems
            .AsNoTracking()
            .OrderBy(item => item.Code)
            .ToListAsync();
    }
}