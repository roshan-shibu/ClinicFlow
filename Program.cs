using ClinicFlow.Data;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();
builder.Services.AddOpenApi();

builder.Services.AddDbContext<ClinicFlowDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("ClinicFlow")));

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthorization();

app.MapStaticAssets();

app.MapRazorPages()
    .WithStaticAssets();

app.MapGet("/api/services", async (ClinicFlowDbContext dbContext) =>
{
    var services = await dbContext.ServiceCatalogItems
        .AsNoTracking()
        .Where(item => item.IsActive)
        .OrderBy(item => item.Code)
        .Select(item => new
        {
            item.Code,
            item.Name,
            item.Description,
            item.UnitPrice
        })
        .ToListAsync();

    return Results.Ok(services);
});

app.MapGet("/api/services/{code}", async (
    string code,
    ClinicFlowDbContext dbContext) =>
{
    var service = await dbContext.ServiceCatalogItems
        .AsNoTracking()
        .Where(item =>
            item.IsActive &&
            item.Code == code.ToUpperInvariant())
        .Select(item => new
        {
            item.Code,
            item.Name,
            item.Description,
            item.UnitPrice
        })
        .SingleOrDefaultAsync();

    IResult response = service is null
        ? Results.NotFound()
        : Results.Ok(service);

    return response;
});

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.Run();