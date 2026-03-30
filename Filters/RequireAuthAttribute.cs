using AgroMart.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace AgroMart.Filters
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class RequireAuthAttribute : Attribute, IAuthorizationFilter
    {
        private readonly UserRole[] _roles;

        public RequireAuthAttribute(params UserRole[] roles)
        {
            _roles = roles;
        }

        public void OnAuthorization(AuthorizationFilterContext context)
        {
            var userId = context.HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                context.Result = new RedirectToActionResult("Login", "Account", null);
                return;
            }

            if (_roles.Length > 0)
            {
                var roleStr = context.HttpContext.Session.GetString("UserRole");
                if (!Enum.TryParse<UserRole>(roleStr, out var role) || !_roles.Contains(role))
                {
                    context.Result = new RedirectToActionResult("AccessDenied", "Account", null);
                }
            }
        }
    }

    public static class SessionExtensions
    {
        public static int? GetCurrentUserId(this IHttpContextAccessor accessor)
            => accessor.HttpContext?.Session.GetInt32("UserId");

        public static UserRole? GetCurrentUserRole(this IHttpContextAccessor accessor)
        {
            var role = accessor.HttpContext?.Session.GetString("UserRole");
            return Enum.TryParse<UserRole>(role, out var r) ? r : null;
        }
    }
}
