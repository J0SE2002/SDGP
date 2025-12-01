using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using SDGP.Data;
using SDGP.Models.ViewModels;
using System.Data.SqlClient;
using System.Security.Cryptography;
using System.Text;

namespace SDGP.Controllers
{
    public class AccountController : Controller
    {
        private readonly DatabaseContext _context;

        public AccountController(DatabaseContext context)
        {
            _context = context;
        }

        // GET: /Account/Login
        public IActionResult Login()
        {
            // Si ya está logueado, redirigir al dashboard correspondiente
            var userRol = HttpContext.Session.GetString("UserRol");
            if (!string.IsNullOrEmpty(userRol))
            {
                return RedirectToAction("Dashboard", userRol);
            }

            // Limpiar sesión completamente
            HttpContext.Session.Clear();

            return View();
        }

        // POST: /Account/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                // Credenciales de prueba directas (para desarrollo)
                if (model.Email == "admin@hospital.com" && model.Password == "admin123")
                {
                    HttpContext.Session.SetInt32("UserId", 1);
                    HttpContext.Session.SetString("UserRol", "Administrador");
                    HttpContext.Session.SetString("UserEmail", "admin@hospital.com");
                    HttpContext.Session.SetString("LoginTime", DateTime.Now.ToString());
                    return RedirectToAction("Dashboard", "Admin");
                }

                if (model.Email == "medico@hospital.com" && model.Password == "admin123")
                {
                    HttpContext.Session.SetInt32("UserId", 2);
                    HttpContext.Session.SetString("UserRol", "Medico");
                    HttpContext.Session.SetString("UserEmail", "medico@hospital.com");
                    HttpContext.Session.SetString("LoginTime", DateTime.Now.ToString());
                    return RedirectToAction("Dashboard", "Medico");
                }

                if (model.Email == "paciente@hospital.com" && model.Password == "admin123")
                {
                    HttpContext.Session.SetInt32("UserId", 3);
                    HttpContext.Session.SetString("UserRol", "Paciente");
                    HttpContext.Session.SetString("UserEmail", "paciente@hospital.com");
                    HttpContext.Session.SetString("LoginTime", DateTime.Now.ToString());
                    return RedirectToAction("Dashboard", "Paciente");
                }

                // Buscar usuario en la base de datos
                var query = @"
                    SELECT UsuarioID, Email, PasswordHash, Rol, Activo 
                    FROM Usuarios 
                    WHERE Email = @Email AND Activo = 1";

                var parameters = new SqlParameter[]
                {
                    new SqlParameter("@Email", model.Email)
                };

                using var reader = await _context.ExecuteReaderAsync(query, parameters);

                if (await reader.ReadAsync())
                {
                    var storedHash = reader["PasswordHash"].ToString();
                    var userId = Convert.ToInt32(reader["UsuarioID"]);
                    var rol = reader["Rol"].ToString();

                    // Verificar contraseña
                    if (VerifyPassword(model.Password, storedHash))
                    {
                        HttpContext.Session.SetInt32("UserId", userId);
                        HttpContext.Session.SetString("UserRol", rol);
                        HttpContext.Session.SetString("UserEmail", model.Email);
                        HttpContext.Session.SetString("LoginTime", DateTime.Now.ToString());

                        // Redirigir según el rol
                        return rol switch
                        {
                            "Administrador" => RedirectToAction("Dashboard", "Admin"),
                            "Medico" => RedirectToAction("Dashboard", "Medico"),
                            "Paciente" => RedirectToAction("Dashboard", "Paciente"),
                            _ => RedirectToAction("Login", "Account")
                        };
                    }
                }

                ModelState.AddModelError("", "Email o contraseña incorrectos");
                return View(model);
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Error en el servidor. Intente nuevamente.");
                return View(model);
            }
        }

        // GET: /Account/Logout
        public IActionResult Logout()
        {
            // Limpiar sesión completamente
            HttpContext.Session.Clear();
            Response.Cookies.Delete(".AspNetCore.Session");

            return RedirectToAction("Login");
        }

        // GET: /Account/AccessDenied
        public IActionResult AccessDenied()
        {
            return View();
        }

        // GET: /Account/SessionExpired
        public IActionResult SessionExpired()
        {
            HttpContext.Session.Clear();
            Response.Cookies.Delete(".AspNetCore.Session");
            ViewBag.Message = "Su sesión ha expirado por inactividad.";
            return View("Login");
        }

        // POST: /Account/VerifySession
        [HttpPost]
        public IActionResult VerifySession()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var userRol = HttpContext.Session.GetString("UserRol");

            if (userId == null || string.IsNullOrEmpty(userRol))
            {
                return Json(new { valid = false });
            }

            return Json(new { valid = true });
        }

        // Métodos Helper para Password
        private string HashPassword(string password)
        {
            using var sha256 = SHA256.Create();
            var bytes = Encoding.UTF8.GetBytes(password);
            var hash = sha256.ComputeHash(bytes);
            return Convert.ToBase64String(hash);
        }

        private bool VerifyPassword(string password, string storedHash)
        {
            try
            {
                var hash = HashPassword(password);
                return hash == storedHash;
            }
            catch
            {
                return false;
            }
        }
    }
}