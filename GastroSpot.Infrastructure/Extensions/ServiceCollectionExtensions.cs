using GastroSpot.Infrastructure.Data;
using GastroSpot.Infrastructure.Services;
using GastroSpot.Shared.Models;
using GastroSpot.Shared.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace GastroSpot.Infrastructure.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        var isProduction = string.Equals(
            Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"),
            "Production",
            StringComparison.OrdinalIgnoreCase);

        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            // PostgreSQL mode (production / docker)
            services.AddDbContextFactory<ApplicationDbContext>(options =>
                options.UseNpgsql(connectionString, npgsql =>
                    npgsql.EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: TimeSpan.FromSeconds(15), errorCodesToAdd: null)));
        }
        else
        {
            // SQLite fallback for local dev without a running PostgreSQL
            var dbPath = Environment.GetEnvironmentVariable("GASTROSPOT_SQLITE_PATH");
            if (string.IsNullOrWhiteSpace(dbPath))
                dbPath = Path.Combine(Path.GetTempPath(), "gastrospot-dev.db");

            services.AddDbContextFactory<ApplicationDbContext>(options =>
                options.UseSqlite($"Data Source={dbPath}")
                    // SQLite is a local fallback only. Production remains strict
                    // on pending model changes and uses the PostgreSQL snapshot.
                    .ConfigureWarnings(warnings =>
                        warnings.Ignore(RelationalEventId.PendingModelChangesWarning)));
        }

        // Also register ApplicationDbContext so migrations tooling + scoped usage works
        services.AddScoped(sp => sp.GetRequiredService<IDbContextFactory<ApplicationDbContext>>().CreateDbContext());

        services.AddIdentity<ApplicationUser, IdentityRole>(options =>
        {
            // Polityka haseł — silniejsza w produkcji
            options.Password.RequiredLength = isProduction ? 12 : 8;
            options.Password.RequireDigit = true;
            options.Password.RequireUppercase = isProduction;
            options.Password.RequireNonAlphanumeric = isProduction;
            options.Password.RequireLowercase = true;
            options.User.RequireUniqueEmail = true;
            options.SignIn.RequireConfirmedAccount = false;
            // Blokada konta po 5 nieudanych próbach logowania (ochrona przed brute-force)
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.AllowedForNewUsers = true;
        })
        .AddEntityFrameworkStores<ApplicationDbContext>()
        .AddDefaultTokenProviders();

        services.ConfigureApplicationCookie(options =>
        {
            options.LoginPath = "/login";
            options.LogoutPath = "/logout";
            options.AccessDeniedPath = "/access-denied";
            options.SlidingExpiration = true;
            options.ExpireTimeSpan = TimeSpan.FromHours(8);
            // Zabezpieczenia cookie sesji (OWASP ASVS 3.4)
            options.Cookie.HttpOnly = true;
            // Pułapka testowa: Secure=Always blokuje logowanie w scenariuszach HTTP (lokalne E2E).
            // W produkcji wymagamy HTTPS, poza produkcją dopuszczamy schemat aktualnego żądania.
            options.Cookie.SecurePolicy = isProduction ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.Name = ".GastroSpot.Auth";
        });

        // Register EF Core service implementations
        services.AddScoped<IRestaurantService, EfRestaurantService>();
        services.AddScoped<IMenuItemService, EfMenuItemService>();
        services.AddScoped<IOrderService, EfOrderService>();
        services.AddScoped<IUserPreferencesService, EfUserPreferencesService>();
        services.AddScoped<IUserDataExportService, EfUserDataExportService>();
        services.AddScoped<IPrivacyRightsService, EfPrivacyRightsService>();
        services.AddHostedService<PrivacyRetentionHostedService>();

        return services;
    }

    /// <summary>
    /// Applies pending migrations and seeds initial data (admin user, roles).
    /// Demo users and demo orders are only seeded in non-Production environments.
    /// Call this during app startup after building the host.
    /// </summary>
    public static async Task InitializeDatabaseAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var env = scope.ServiceProvider.GetRequiredService<IHostEnvironment>();

        // The PostgreSQL snapshot-sync migration intentionally contains
        // provider-specific type conversions (uuid/timestamptz/identity).
        // It must not be replayed by the SQLite development fallback: SQLite
        // rejects the PostgreSQL identity shape (for example AUTOINCREMENT on
        // a bigint column) before the seed account can be created. SQLite has
        // the complete application schema through the ClientRequestId migration
        // (20260824133000, deliberately sequenced before the provider sync so
        // both providers receive it); PostgreSQL continues through the
        // provider sync migration.
        if (db.Database.IsSqlite())
        {
            await db.Database.MigrateAsync("20260824133000_AddClientRequestIdToOrders");
        }
        else
        {
            await db.Database.MigrateAsync();
        }

        await SeedRolesAsync(roleManager);
        await SeedAdminUserAsync(userManager, services.GetRequiredService<IConfiguration>());

        // Demo users and demo orders: only in Development / Staging — never in Production
        if (!env.IsProduction())
        {
            await SeedDemoUsersAsync(userManager);
            await AssignDemoOwnershipAsync(db, userManager);
            await SeedExtendedDemoDataAsync(db);
        }
    }

    private static async Task AssignDemoOwnershipAsync(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        var managerUser = await userManager.FindByEmailAsync("manager@gastrospot.local");
        if (managerUser is null)
            return;

        var restaurant = await db.Restaurants.FirstOrDefaultAsync(r => r.Id == 1);
        if (restaurant is null)
            return;

        var changed = false;

        if (restaurant.ManagerUserId != managerUser.Id)
        {
            restaurant.ManagerUserId = managerUser.Id;
            changed = true;
        }

        if (string.IsNullOrWhiteSpace(restaurant.CreatedByUserId))
        {
            restaurant.CreatedByUserId = managerUser.Id;
            changed = true;
        }

        if (changed)
            await db.SaveChangesAsync();
    }

    /// <summary>
    /// Seeds extended demo data at runtime (orders with realistic dates relative to now).
    /// Skipped if orders beyond the EF-model seed already exist.
    /// </summary>
    private static async Task SeedExtendedDemoDataAsync(ApplicationDbContext db)
    {
        // Only seed extra demo orders if we still have the original 5 seed orders
        if (await db.Orders.CountAsync() > 5) return;

        var now = DateTime.UtcNow;
        var rand = new Random(42);
        var demoCreatorIds = await db.Users
            .Where(u =>
                u.Email == "manager@gastrospot.local" ||
                u.Email == "staff@gastrospot.local" ||
                u.Email == "user@gastrospot.local")
            .Select(u => u.Id)
            .ToListAsync();

        string[] customers = [
            "Karolina Wójcik", "Marek Lewandowski", "Zofia Kamińska", "Bartosz Nowicki",
            "Agnieszka Dąbrowska", "Paweł Mazur", "Natalia Kowalczyk", "Łukasz Wiśniewski",
            "Monika Piotrowska", "Rafał Szymański", "Ewa Wojciechowska", "Grzegorz Krawczyk",
            "Aleksandra Grabowska", "Michał Zając", "Katarzyna Pawlak", "Jakub Michalski"
        ];
        string[] phones = [
            "+48 601 234 567", "+48 602 345 678", "+48 603 456 789", "+48 604 567 890",
            "+48 605 678 901", "+48 606 789 012", "+48 607 890 123", "+48 608 901 234"
        ];
        string[] deliveryAddresses = [
            "ul. Marszałkowska 10, Warszawa", "ul. Floriańska 5, Kraków",
            "ul. Długa 22, Gdańsk", "ul. Piotrkowska 100, Łódź",
            "ul. Świdnicka 30, Wrocław"
        ];

        // Menu items: restaurant 1 = ids 1-3, restaurant 2 = ids 4-5, restaurant 3 = ids 6-7
        var menuByRestaurant = new Dictionary<int, (int[] ids, decimal[] prices)>
        {
            [1] = ([1, 2, 3], [32m, 28m, 18m]),
            [2] = ([4, 5],    [42m, 38m]),
            [3] = ([6, 7],    [34m, 22m]),
        };

        var statuses = new[]
        {
            OrderStatus.Completed, OrderStatus.Completed, OrderStatus.Completed,
            OrderStatus.Delivered, OrderStatus.Delivered,
            OrderStatus.Cancelled,
            OrderStatus.Pending, OrderStatus.Confirmed, OrderStatus.Preparing, OrderStatus.Ready
        };
        var types = new[] { OrderType.DineIn, OrderType.TakeAway, OrderType.Delivery };

        var newOrders = new List<Order>();
        var newItems = new List<OrderItem>();

        int nextOrderId = 6;
        int nextItemId  = 10;

        // 30 days of history + today
        for (int daysBack = 30; daysBack >= 0; daysBack--)
        {
            // 2-6 orders per day
            int ordersToday = rand.Next(2, 7);
            for (int i = 0; i < ordersToday; i++)
            {
                int restaurantId = rand.Next(1, 4);
                var (menuIds, menuPrices) = menuByRestaurant[restaurantId];

                var status = daysBack > 0
                    ? statuses[rand.Next(statuses.Length - 4)] // mostly historic = completed/delivered
                    : statuses[rand.Next(statuses.Length)];    // today = mix of all

                var type = types[rand.Next(types.Length)];

                var orderDate = now.Date
                    .AddDays(-daysBack)
                    .AddHours(rand.Next(10, 22))
                    .AddMinutes(rand.Next(0, 60));

                var customerIdx = rand.Next(customers.Length);
                var order = new Order
                {
                    Id             = nextOrderId++,
                    RestaurantId   = restaurantId,
                    CustomerName   = customers[customerIdx],
                    CustomerPhone  = phones[customerIdx % phones.Length],
                    CustomerEmail  = $"{customers[customerIdx].ToLower().Replace(" ", ".")}@example.pl",
                    Status         = status,
                    Type           = type,
                    OrderDate      = orderDate,
                    TableNumber    = type == OrderType.DineIn ? rand.Next(1, 16) : 0,
                    DeliveryAddress = type == OrderType.Delivery
                        ? deliveryAddresses[rand.Next(deliveryAddresses.Length)]
                        : null,
                    CreatedByUserId = demoCreatorIds.Count > 0
                        ? demoCreatorIds[rand.Next(demoCreatorIds.Count)]
                        : null,
                };

                // 1–3 items per order
                decimal total = 0m;
                int itemCount = rand.Next(1, 4);
                for (int k = 0; k < itemCount; k++)
                {
                    int idx      = rand.Next(menuIds.Length);
                    int menuId   = menuIds[idx];
                    decimal price = menuPrices[idx];
                    int qty       = rand.Next(1, 4);
                    var oi = new OrderItem
                    {
                        Id         = nextItemId++,
                        OrderId    = nextOrderId - 1,
                        MenuItemId = menuId,
                        Quantity   = qty,
                        UnitPrice  = price,
                        TotalPrice = price * qty,
                    };
                    total += oi.TotalPrice;
                    newItems.Add(oi);
                }
                order.TotalAmount = total;
                newOrders.Add(order);
            }
        }

        await db.Orders.AddRangeAsync(newOrders);
        await db.OrderItems.AddRangeAsync(newItems);
        await db.SaveChangesAsync();

        // NADZOR30 / Q-NADZOR30-20261217-IDENTITY-SEQ (wariant B): seed demo wstawia
        // jawne Id, które na PostgreSQL nie przesuwają sekwencji tożsamości; synchronizacja
        // po zasiańcu zapewnia, że pierwsze zamówienie runtime nie koliduje z seedem (23505).
        if (db.Database.IsNpgsql())
        {
            // Osobne polecenia: Npgsql wysyła każdą komendę jako osobny prepared statement —
            // wiele komend w jednym teksie jest odrzucane.
            // pg_get_serial_sequence wymaga cudzysłowu wokół identyfikatora mieszanej wielkości,
            // inaczej folduje nazwę do małych liter i nie znajduje tabeli (42P01).
            await db.Database.ExecuteSqlRawAsync(
                """
                SELECT setval(pg_get_serial_sequence('"Orders"', 'Id'), (SELECT COALESCE(MAX("Id"), 1) FROM "Orders"));
                """);
            await db.Database.ExecuteSqlRawAsync(
                """
                SELECT setval(pg_get_serial_sequence('"OrderItems"', 'Id'), (SELECT COALESCE(MAX("Id"), 1) FROM "OrderItems"));
                """);
        }
    }

    private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        foreach (var role in new[] { Roles.Admin, Roles.Manager, Roles.Staff })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }
    }

    private static async Task SeedDemoUsersAsync(UserManager<ApplicationUser> userManager)
    {
        var demoUsers = new[]
        {
            (Email: "manager@gastrospot.local", Password: "Manager@1234",
              First: "Anna",    Last: "Kowalska",  Role: Roles.Manager),
            (Email: "staff@gastrospot.local",   Password: "Staff@1234",
             First: "Tomasz",  Last: "Nowak",     Role: Roles.Staff),
            (Email: "user@gastrospot.local",    Password: "User@1234",
             First: "Julia",   Last: "Mazur",     Role: Roles.Staff),
        };

        foreach (var (email, password, first, last, role) in demoUsers)
        {
            if (await userManager.FindByEmailAsync(email) is null)
            {
                var user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FirstName = first,
                    LastName = last,
                    EmailConfirmed = true
                };
                var result = await userManager.CreateAsync(user, password);
                if (result.Succeeded)
                    await userManager.AddToRoleAsync(user, role);
            }
        }
    }

    private static async Task SeedAdminUserAsync(UserManager<ApplicationUser> userManager, IConfiguration configuration)
    {
        var adminEmail = configuration["Seed:AdminEmail"] ?? "admin@gastrospot.local";
        var configuredAdminPassword = configuration["Seed:AdminPassword"];
        var isProduction = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") == "Production";
        var adminPassword = string.IsNullOrWhiteSpace(configuredAdminPassword)
            ? (isProduction ? string.Empty : "Admin@1234")
            : configuredAdminPassword;

        // Ostrzeżenie jeśli domyślne hasło admina nie zostało nadpisane w konfiguracji produkcyjnej
        if (isProduction && string.IsNullOrWhiteSpace(adminPassword))
        {
            throw new InvalidOperationException(
                "BŁĄD BEZPIECZEŃSTWA: Zmienna Seed__AdminPassword nie została ustawiona. " +
                "Ustaw ją przez zmienną środowiskową lub konfigurację produkcyjną. " +
                "W środowisku produkcyjnym hasło admina nie może być puste.");
        }

        if (isProduction && adminPassword == "Admin@1234")
        {
            // Rzuć wyjątek w produkcji — domyślne hasło jest niedopuszczalne
            throw new InvalidOperationException(
                "BŁĄD BEZPIECZEŃSTWA: Zmienna Seed__AdminPassword nie została ustawiona. " +
                "Ustaw ją przez zmienną środowiskową lub konfigurację produkcyjną. " +
                "Nie wolno używać domyślnego hasła 'Admin@1234' w środowisku produkcyjnym.");
        }

        var existingAdmin = await userManager.FindByEmailAsync(adminEmail);
        if (existingAdmin is null)
        {
            var user = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                FirstName = "Admin",
                LastName = "GastroSpot",
                EmailConfirmed = true
            };
            var result = await userManager.CreateAsync(user, adminPassword);
            if (result.Succeeded)
                await userManager.AddToRoleAsync(user, Roles.Admin);
        }
        else if (!isProduction)
        {
            // Test/dev determinism: admin credentials must stay stable for smoke and E2E suites.
            var hasPassword = await userManager.HasPasswordAsync(existingAdmin);
            if (hasPassword)
            {
                var removeResult = await userManager.RemovePasswordAsync(existingAdmin);
                if (!removeResult.Succeeded)
                {
                    throw new InvalidOperationException("Nie udało się usunąć hasła istniejącego konta administratora.");
                }
            }

            var addResult = await userManager.AddPasswordAsync(existingAdmin, adminPassword);
            if (!addResult.Succeeded)
            {
                throw new InvalidOperationException("Nie udało się ustawić hasła konta administratora w środowisku nieprodukcyjnym.");
            }

            await userManager.ResetAccessFailedCountAsync(existingAdmin);
            await userManager.SetLockoutEndDateAsync(existingAdmin, null);

            if (!await userManager.IsInRoleAsync(existingAdmin, Roles.Admin))
            {
                await userManager.AddToRoleAsync(existingAdmin, Roles.Admin);
            }
        }
    }
}

public static class Roles
{
    public const string Admin = "Admin";
    public const string Manager = "Manager";
    public const string Staff = "Staff";
    public const string AdminOrManager = "Admin,Manager";
}
