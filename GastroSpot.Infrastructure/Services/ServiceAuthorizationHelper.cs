using GastroSpot.Infrastructure.Data;
using GastroSpot.Infrastructure.Extensions;
using GastroSpot.Shared.Models;
using GastroSpot.Shared.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GastroSpot.Infrastructure.Services;

internal static class ServiceAuthorizationHelper
{
    public static bool IsAdmin(CurrentUserInfo user) => user.IsInRole(Roles.Admin);

    public static bool IsManager(CurrentUserInfo user) => user.IsInRole(Roles.Manager);

    public static bool IsStaff(CurrentUserInfo user) => user.IsInRole(Roles.Staff);

    public static async Task<CurrentUserInfo> RequireAuthenticatedAsync(
        ICurrentUserContext currentUserContext,
        ILogger logger,
        string resource,
        string action)
    {
        var user = await currentUserContext.GetCurrentUserAsync();
        if (user.IsAuthenticated)
            return user;

        logger.LogWarning(
            "AUDIT AuthorizationRejected Resource={Resource} Action={Action} Reason=Anonymous",
            resource,
            action);

        throw new UnauthorizedAccessException("Operacja wymaga zalogowanego użytkownika.");
    }

    public static async Task<CurrentUserInfo> RequireAnyRoleAsync(
        ICurrentUserContext currentUserContext,
        ILogger logger,
        string resource,
        string action,
        params string[] roles)
    {
        var user = await RequireAuthenticatedAsync(currentUserContext, logger, resource, action);
        if (roles.Any(user.IsInRole))
            return user;

        logger.LogWarning(
            "AUDIT AuthorizationRejected Resource={Resource} Action={Action} UserId={UserId} UserRoles={UserRoles} RequiredRoles={RequiredRoles} Reason=MissingRole",
            resource,
            action,
            user.UserId ?? "unknown",
            string.Join(",", user.Roles),
            string.Join(",", roles));

        throw new UnauthorizedAccessException("Użytkownik nie ma wymaganych uprawnień.");
    }

    public static IQueryable<Restaurant> ApplyRestaurantReadScope(IQueryable<Restaurant> query, CurrentUserInfo user)
    {
        if (!IsManager(user) || IsAdmin(user) || string.IsNullOrWhiteSpace(user.UserId))
            return query;

        return query.Where(r => r.ManagerUserId == user.UserId || r.CreatedByUserId == user.UserId);
    }

    public static IQueryable<MenuItem> ApplyMenuItemReadScope(IQueryable<MenuItem> query, CurrentUserInfo user)
    {
        if (!IsManager(user) || IsAdmin(user) || string.IsNullOrWhiteSpace(user.UserId))
            return query;

        return query.Where(m => m.Restaurant != null &&
            (m.Restaurant.ManagerUserId == user.UserId || m.Restaurant.CreatedByUserId == user.UserId));
    }

    public static IQueryable<Order> ApplyOrderReadScope(IQueryable<Order> query, CurrentUserInfo user)
    {
        if (IsAdmin(user))
            return query;

        if (IsManager(user) && !string.IsNullOrWhiteSpace(user.UserId))
        {
            return query.Where(o => o.Restaurant != null &&
                (o.Restaurant.ManagerUserId == user.UserId || o.Restaurant.CreatedByUserId == user.UserId));
        }

        if (IsStaff(user) && !string.IsNullOrWhiteSpace(user.UserId))
            return query.Where(o => o.CreatedByUserId == user.UserId);

        return query.Where(_ => false);
    }

    public static async Task EnsureManagerOwnsRestaurantAsync(
        ApplicationDbContext db,
        CurrentUserInfo user,
        ILogger logger,
        int restaurantId,
        string resource,
        string action)
    {
        if (IsAdmin(user))
            return;

        if (!IsManager(user) || string.IsNullOrWhiteSpace(user.UserId))
        {
            logger.LogWarning(
                "AUDIT AuthorizationRejected Resource={Resource} Action={Action} UserId={UserId} RestaurantId={RestaurantId} Reason=OwnershipDenied",
                resource,
                action,
                user.UserId ?? "unknown",
                restaurantId);
            throw new UnauthorizedAccessException("Użytkownik nie może modyfikować zasobów tej restauracji.");
        }

        var ownsRestaurant = await db.Restaurants.AnyAsync(r =>
            r.Id == restaurantId &&
            (r.ManagerUserId == user.UserId || r.CreatedByUserId == user.UserId));

        if (ownsRestaurant)
            return;

        logger.LogWarning(
            "AUDIT AuthorizationRejected Resource={Resource} Action={Action} UserId={UserId} RestaurantId={RestaurantId} Reason=OwnershipDenied",
            resource,
            action,
            user.UserId,
            restaurantId);

        throw new UnauthorizedAccessException("Użytkownik nie może modyfikować zasobów tej restauracji.");
    }

    public static async Task EnsureCanMutateOrderAsync(
        ApplicationDbContext db,
        CurrentUserInfo user,
        ILogger logger,
        Order order,
        string action)
    {
        if (IsAdmin(user))
            return;

        if (IsManager(user) && !string.IsNullOrWhiteSpace(user.UserId))
        {
            var canManage = await db.Restaurants.AnyAsync(r =>
                r.Id == order.RestaurantId &&
                (r.ManagerUserId == user.UserId || r.CreatedByUserId == user.UserId));

            if (canManage)
                return;
        }
        else if (IsStaff(user) && !string.IsNullOrWhiteSpace(user.UserId))
        {
            if (order.CreatedByUserId == user.UserId)
                return;
        }

        logger.LogWarning(
            "AUDIT AuthorizationRejected Resource=Order Action={Action} UserId={UserId} OrderId={OrderId} Reason=OwnershipDenied",
            action,
            user.UserId ?? "unknown",
            order.Id);

        throw new UnauthorizedAccessException("Użytkownik nie może modyfikować tego zamówienia.");
    }
}
