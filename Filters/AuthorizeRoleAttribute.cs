using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace GasicLPGMvc.Filters
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class AuthorizeRoleAttribute : Attribute, IAuthorizationFilter
    {
        private readonly string[] _roles;

        public AuthorizeRoleAttribute(params string[] roles)
        {
            _roles = roles;
        }

        public void OnAuthorization(AuthorizationFilterContext context)
        {
            var httpContext = context.HttpContext;
            var role = httpContext.Session.GetString("Role");

            if (string.IsNullOrEmpty(role) ||
                !_roles.Any(r => string.Equals(r, role, StringComparison.OrdinalIgnoreCase)))
            {
                context.Result = new RedirectToActionResult("Login", "Auth", null);
            }
        }
    }
}
