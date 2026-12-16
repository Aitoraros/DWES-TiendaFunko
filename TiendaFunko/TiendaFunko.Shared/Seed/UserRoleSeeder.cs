using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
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
        var config = services.GetRequiredService<IConfiguration>();

        // crear roles si no existen
        await EnsureRolesExistAsync(roleManager, logger);
        // crea users por defecto
        await EnsureDefaultUsersExistAsync(userManager, logger, config);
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

    private static async Task EnsureDefaultUsersExistAsync(UserManager<AppUser> userManager, ILogger logger, IConfiguration config)
    {
        // admin
        await CreateUserIfNotExistsAsync(
            userManager,
            logger,
            email: "admin@admin.com",
            password: ResolvePassword(config, "Seed:AdminPassword", "admin", logger),
            nombre: "Admin",
            apellido: "Jose Luis",
            role: Roles.Admin
        );

        // user normal
        await CreateUserIfNotExistsAsync(
            userManager,
            logger,
            email: "user@user.com",
            password: ResolvePassword(config, "Seed:UserPassword", "user", logger),
            nombre: "Usuario",
            apellido: "Normal",
            role: Roles.User
        );
    }

    // Las contraseñas NUNCA van en el código: se leen de configuración
    // (user-secrets en desarrollo, variables de entorno en producción).
    // Si no están configuradas se genera una aleatoria y se registra una vez.
    private static string ResolvePassword(IConfiguration config, string key, string usuario, ILogger logger)
    {
        var password = config[key];
        if (!IsNullOrWhiteSpace(password)) return password;

        password = GenerarPasswordAleatoria();
        logger.LogWarning(
            "No hay contraseña configurada para '{Usuario}' ({Key}). Se generó una aleatoria: {Password}",
            usuario, key, password);
        return password;
    }

    private static string GenerarPasswordAleatoria()
    {
        const string minusculas = "abcdefghijkmnopqrstuvwxyz";
        const string mayusculas = "ABCDEFGHJKLMNPQRSTUVWXYZ";
        const string digitos = "23456789";
        const string simbolos = "!@#$%&*?";
        const string todos = minusculas + mayusculas + digitos + simbolos;

        var chars = new List<char>
        {
            minusculas[RandomNumberGenerator.GetInt32(minusculas.Length)],
            mayusculas[RandomNumberGenerator.GetInt32(mayusculas.Length)],
            digitos[RandomNumberGenerator.GetInt32(digitos.Length)],
            simbolos[RandomNumberGenerator.GetInt32(simbolos.Length)]
        };

        while (chars.Count < 14)
        {
            chars.Add(todos[RandomNumberGenerator.GetInt32(todos.Length)]);
        }

        // barajar para que los caracteres obligatorios no siempre vayan delante
        for (var i = chars.Count - 1; i > 0; i--)
        {
            var j = RandomNumberGenerator.GetInt32(i + 1);
            (chars[i], chars[j]) = (chars[j], chars[i]);
        }

        return new string(chars.ToArray());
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