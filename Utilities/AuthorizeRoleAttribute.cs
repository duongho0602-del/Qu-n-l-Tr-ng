using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace aznews.Utilities
{
    public class AuthorizeRoleAttribute : ActionFilterAttribute
    {
        private readonly string _role;
        public AuthorizeRoleAttribute(string role) { _role = role; }

        public override void OnActionExecuting(ActionExecutingContext context)
        {
            var role = context.HttpContext.Session.GetString("Role");
            if (role == _role) return;

            context.Result = _role switch
            {
                "Admin"   => new RedirectToActionResult("Index", "Login", new { area = "Admin" }),
                "Student" => new RedirectToActionResult("Index", "Login", new { area = "Student" }),
                _         => new RedirectToActionResult("Index", "Login", new { area = "" })
            };
        }
    }
}