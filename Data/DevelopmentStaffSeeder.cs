using Microsoft.AspNetCore.Identity;

namespace ClinicFlow.Data;

public static class DevelopmentStaffSeeder
{
    private const string StaffRole = "Staff";
    private const string StaffEmail = "staff@clinicflow.example";
    private const string DemoUserId = "clinicflow-development-staff";

    public static async Task SeedAsync(WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
        {
            return;
        }

        using var scope = app.Services.CreateScope();

        var users = scope.ServiceProvider
            .GetRequiredService<UserManager<IdentityUser>>();

        var roles = scope.ServiceProvider
            .GetRequiredService<RoleManager<IdentityRole>>();

        var user = await users.FindByEmailAsync(StaffEmail);

        if (user is null)
        {
            var password = app.Configuration["DemoStaff:Password"];

            if (string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException(
                    "Set the DemoStaff:Password user secret before creating the demo account.");
            }

            user = new IdentityUser
            {
                Id = DemoUserId,
                UserName = StaffEmail,
                Email = StaffEmail,
                EmailConfirmed = true
            };

            var result = await users.CreateAsync(user, password);
            EnsureSucceeded(result, "create the demo staff account");
        }
        else if (user.Id != DemoUserId)
        {
            throw new InvalidOperationException(
                "The demo staff email belongs to another account. Staff access was not granted.");
        }

        if (!await roles.RoleExistsAsync(StaffRole))
        {
            var result = await roles.CreateAsync(new IdentityRole(StaffRole));
            EnsureSucceeded(result, "create the Staff role");
        }

        if (!await users.IsInRoleAsync(user, StaffRole))
        {
            var result = await users.AddToRoleAsync(user, StaffRole);
            EnsureSucceeded(result, "assign the Staff role");
        }
    }

    private static void EnsureSucceeded(IdentityResult result, string operation)
    {
        if (result.Succeeded)
        {
            return;
        }

        var errors = string.Join(", ", result.Errors.Select(error => error.Code));
        throw new InvalidOperationException($"Could not {operation}. Errors: {errors}");
    }
}