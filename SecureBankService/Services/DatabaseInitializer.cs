using Microsoft.AspNetCore.Identity;
using SecureBankService.Models;

namespace SecureBankService.Services
{
    public class DatabaseInitializer
    {
        public static async Task InitializeAsync(IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<AppRole>>();

            if (!await roleManager.RoleExistsAsync("Client"))
            {
                await roleManager.CreateAsync(new AppRole { Name = "Client", Description = "Regular client" });
            }
            if (!await roleManager.RoleExistsAsync("Operator"))
            {
                await roleManager.CreateAsync(new AppRole { Name = "Operator", Description = "Bank operator" });
            }
            if (!await roleManager.RoleExistsAsync("Administrator"))
            {
                await roleManager.CreateAsync(new AppRole { Name = "Administrator", Description = "System administrator" });
            }

            await CreateUserIfNotExists(userManager, "client_user", "Password123!", "Client User", "Client");
            await CreateUserIfNotExists(userManager, "operator_user", "Password123!", "Operator User", "Operator");
            await CreateUserIfNotExists(userManager, "admin_user", "Password123!", "Admin User", "Administrator");
        }

        private static async Task CreateUserIfNotExists(UserManager<ApplicationUser> userManager,
            string username, string password, string fullName, string role)
        {
            if (await userManager.FindByNameAsync(username) == null)
            {
                var user = new ApplicationUser
                {
                    UserName = username,
                    Email = $"{username}@bank.com",
                    FullName = fullName,
                    RegisteredDate = DateTime.UtcNow
                };

                var result = await userManager.CreateAsync(user, password);
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(user, role);
                }
            }
        }
    }
}
