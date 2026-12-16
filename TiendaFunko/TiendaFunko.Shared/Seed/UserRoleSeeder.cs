using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TiendaFunko.Shared.DataUsers;
using TiendaFunko.Shared.Models;
using TiendaFunko.Shared.Security;
using static System.String;

namespace TiendaFunko.Shared.Seed;

public static class UserRoleSeeder
{
    public static async Task SeedIdentityAsync(IServiceProvider services, ILogger logger)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole<long>>>();
        var userManager = services.GetRequiredService<UserManager<AppUser>>();

        // crear roles si no existen
        await EnsureRolesExistAsync(roleManager, logger);
        // crea users por defecto
        await EnsureDefaultUsersExistAsync(userManager, logger);
    }

    private static async Task EnsureRolesExistAsync(RoleManager<IdentityRole<long>> roleManager, ILogger logger)
    {
        string[] rolesRequeridos = [Roles.Admin, Roles.User];

        foreach (var rol in rolesRequeridos)
        {
            if (!await roleManager.RoleExistsAsync(rol)) {
                await roleManager.CreateAsync(new IdentityRole<long>(rol));
            }
        }
    }

    private static async Task EnsureDefaultUsersExistAsync(UserManager<AppUser> userManager, ILogger logger)
    {
        // admin
        await CreateUserIfNotExistsAsync(
            userManager,
            logger,
            email: "admin@admin.com",
            password: DefaultPasswords.AdminPassword,
            nombre: "Admin",
            apellido: "Jose Luis",
            role: Roles.Admin
        );

        // user normal
        await CreateUserIfNotExistsAsync(
            userManager,
            logger,
            email: "user@user.com",
            password: DefaultPasswords.UserPassword,
            nombre: "Usuario",
            apellido: "Normal",
            role: Roles.User
        );
    }

    private static async Task CreateUserIfNotExistsAsync(
        UserManager<AppUser> userManager,
        ILogger logger,
        string email,
        string password,
        string nombre,
        string apellido,
        string role)
    {
        var usuarioExistente = await userManager.FindByEmailAsync(email);
        if (usuarioExistente is not null) return;

        var nuevoUsuario = new AppUser
        {
            UserName = email,
            Email = email,
            Nombre = nombre,
            Apellidos = apellido,
            CreatedAt = DateTime.UtcNow,
            EmailConfirmed = true // Evita bloqueos si la confirmación de email estuviese activa
        };

        var resultadoCreacion = await userManager.CreateAsync(nuevoUsuario, password);

        if (!resultadoCreacion.Succeeded)
        {
            logger.LogError(
                "No se pudo crear el usuario {Email}: {Errores}",
                email,
                Join(" | ", resultadoCreacion.Errors.Select(e => e.Description)));
            return;
        }

        var resultadoRol = await userManager.AddToRoleAsync(nuevoUsuario, role);
        if (!resultadoRol.Succeeded)
        {
            logger.LogError(
                "No se pudo asignar el rol {Role} al usuario {Email}: {Errores}",
                role,
                email,
                Join(" | ", resultadoRol.Errors.Select(e => e.Description)));
        }
    }
}