using ClinicFlow.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

const string staffPolicy = "StaffOnly";
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(staffPolicy, policy => policy.RequireRole("Staff"));
});

builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizePage("/Index", staffPolicy);
    options.Conventions.AuthorizeFolder("/Invoices", staffPolicy);
    options.Conventions.AuthorizeFolder("/Services", staffPolicy);
    options.Conventions.AuthorizeFolder("/Imports", staffPolicy);
});
builder.Services.AddOpenApi();
builder.Services.AddMemoryCache();

builder.Services.AddDbContext<ClinicFlowDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("ClinicFlow")));

builder.Services
    .AddDefaultIdentity<IdentityUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = true;
        options.User.RequireUniqueEmail = true;

        options.Password.RequiredLength = 12;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = true;

        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ClinicFlowDbContext>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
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
    await DevelopmentStaffSeeder.SeedAsync(app);
}

app.Run();
