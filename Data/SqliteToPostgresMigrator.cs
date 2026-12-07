using Microsoft.EntityFrameworkCore;
using SimpleShop.Models;

namespace SimpleShop.Data
{
    public static class SqliteToPostgresMigrator
    {
        public static async Task MigrateAsync(
            ApplicationDbContext pgContext,
            string sqliteConnectionString)
        {
            var sqliteOptions = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlite(sqliteConnectionString)
                .Options;

            await using var sqliteContext = new ApplicationDbContext(sqliteOptions);

            await pgContext.Database.MigrateAsync();

            var existingRoleIds = (await pgContext.Roles.Select(r => r.Id).ToListAsync()).ToHashSet();
            var roles = await sqliteContext.Roles.AsNoTracking().ToListAsync();
            var newRoles = roles.Where(r => !existingRoleIds.Contains(r.Id)).ToList();
            if (newRoles.Count > 0)
            {
                pgContext.Roles.AddRange(newRoles);
                await pgContext.SaveChangesAsync();
            }

            var existingUserIds = (await pgContext.Users.Select(u => u.Id).ToListAsync()).ToHashSet();
            var users = await sqliteContext.Users.AsNoTracking().ToListAsync();
            var newUsers = users.Where(u => !existingUserIds.Contains(u.Id)).ToList();
            foreach (var user in newUsers)
            {
                if (user.LockoutEnd.HasValue)
                {
                    user.LockoutEnd = user.LockoutEnd.Value.ToUniversalTime();
                }
            }
            if (newUsers.Count > 0)
            {
                pgContext.Users.AddRange(newUsers);
                await pgContext.SaveChangesAsync();
            }

            var existingUserRoles = (await pgContext.UserRoles
                .Select(ur => new { ur.UserId, ur.RoleId })
                .ToListAsync())
                .Select(ur => (ur.UserId, ur.RoleId))
                .ToHashSet();
            var userRoles = await sqliteContext.UserRoles.AsNoTracking().ToListAsync();
            var newUserRoles = userRoles
                .Where(ur => !existingUserRoles.Contains((ur.UserId, ur.RoleId)))
                .ToList();
            if (newUserRoles.Count > 0)
            {
                pgContext.UserRoles.AddRange(newUserRoles);
                await pgContext.SaveChangesAsync();
            }

            var existingRoleClaimIds = (await pgContext.RoleClaims.Select(rc => rc.Id).ToListAsync()).ToHashSet();
            var roleClaims = await sqliteContext.RoleClaims.AsNoTracking().ToListAsync();
            var newRoleClaims = roleClaims.Where(rc => !existingRoleClaimIds.Contains(rc.Id)).ToList();
            if (newRoleClaims.Count > 0)
            {
                pgContext.RoleClaims.AddRange(newRoleClaims);
                await pgContext.SaveChangesAsync();
            }

            var existingUserClaimIds = (await pgContext.UserClaims.Select(uc => uc.Id).ToListAsync()).ToHashSet();
            var userClaims = await sqliteContext.UserClaims.AsNoTracking().ToListAsync();
            var newUserClaims = userClaims.Where(uc => !existingUserClaimIds.Contains(uc.Id)).ToList();
            if (newUserClaims.Count > 0)
            {
                pgContext.UserClaims.AddRange(newUserClaims);
                await pgContext.SaveChangesAsync();
            }

            var existingUserLogins = (await pgContext.UserLogins
                .Select(ul => new { ul.LoginProvider, ul.ProviderKey })
                .ToListAsync())
                .Select(ul => (ul.LoginProvider, ul.ProviderKey))
                .ToHashSet();
            var userLogins = await sqliteContext.UserLogins.AsNoTracking().ToListAsync();
            var newUserLogins = userLogins
                .Where(ul => !existingUserLogins.Contains((ul.LoginProvider, ul.ProviderKey)))
                .ToList();
            if (newUserLogins.Count > 0)
            {
                pgContext.UserLogins.AddRange(newUserLogins);
                await pgContext.SaveChangesAsync();
            }

            var existingUserTokens = (await pgContext.UserTokens
                .Select(ut => new { ut.UserId, ut.LoginProvider, ut.Name })
                .ToListAsync())
                .Select(ut => (ut.UserId, ut.LoginProvider, ut.Name))
                .ToHashSet();
            var userTokens = await sqliteContext.UserTokens.AsNoTracking().ToListAsync();
            var newUserTokens = userTokens
                .Where(ut => !existingUserTokens.Contains((ut.UserId, ut.LoginProvider, ut.Name)))
                .ToList();
            if (newUserTokens.Count > 0)
            {
                pgContext.UserTokens.AddRange(newUserTokens);
                await pgContext.SaveChangesAsync();
            }

            var existingProductIds = (await pgContext.Products.Select(p => p.Id).ToListAsync()).ToHashSet();
            var products = await sqliteContext.Products.AsNoTracking().ToListAsync();
            var newProducts = products.Where(p => !existingProductIds.Contains(p.Id)).ToList();
            foreach (var product in newProducts)
            {
                product.CreatedAt = product.CreatedAt.Kind switch
                {
                    DateTimeKind.Utc => product.CreatedAt,
                    DateTimeKind.Local => product.CreatedAt.ToUniversalTime(),
                    _ => DateTime.SpecifyKind(product.CreatedAt, DateTimeKind.Utc)
                };
            }
            if (newProducts.Count > 0)
            {
                pgContext.Products.AddRange(newProducts);
                await pgContext.SaveChangesAsync();
            }

            await pgContext.Database.ExecuteSqlRawAsync(
                """SELECT setval(pg_get_serial_sequence('"Products"', 'Id'), COALESCE(MAX("Id"), 1)) FROM "Products";""");

            Console.WriteLine(
                $"SQLite -> PostgreSQL migration complete. Inserted: {newRoles.Count} roles, {newUsers.Count} users, {newUserRoles.Count} user-roles, {newProducts.Count} products.");
        }
    }
}

