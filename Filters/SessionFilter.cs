using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Http;

namespace SDGP.Filters
{
    public class SessionFilter : ActionFilterAttribute
    {
        private readonly string[] _allowedRoles;

        public SessionFilter()
        {
            _allowedRoles = new string[0]; // Constructor sin parámetros
        }

        public SessionFilter(params string[] allowedRoles)
        {
            _allowedRoles = allowedRoles;
        }

        public override void OnActionExecuting(ActionExecutingContext context)
        {
            // EXCLUIR AccountController del filtro
            var controllerName = context.Controller.GetType().Name;
            if (controllerName == "AccountController")
            {
                base.OnActionExecuting(context);
                return;
            }

            var session = context.HttpContext.Session;
            var userRol = session.GetString("UserRol");
            var userId = session.GetInt32("UserId");

            // Verificar si hay sesión activa
            if (userId == null || string.IsNullOrEmpty(userRol))
            {
                // Limpiar cualquier sesión residual
                session.Clear();

                // Redirigir al login
                context.Result = new RedirectToActionResult("Login", "Account", null);
                return;
            }

            // Verificar si el rol tiene acceso (si se especificaron roles)
            if (_allowedRoles.Length > 0 && !_allowedRoles.Contains(userRol))
            {
                context.Result = new RedirectToActionResult("AccessDenied", "Account", null);
                return;
            }

            base.OnActionExecuting(context);
        }
    }

    // Filtros específicos por rol
    public class AdminOnly : SessionFilter
    {
        public AdminOnly() : base("Administrador") { }
    }

    public class MedicoOnly : SessionFilter
    {
        public MedicoOnly() : base("Medico") { }
    }

    public class PacienteOnly : SessionFilter
    {
        public PacienteOnly() : base("Paciente") { }
    }

    public class AuthenticatedOnly : SessionFilter
    {
        public AuthenticatedOnly() : base() { } // Todos los roles permitidos
    }
}