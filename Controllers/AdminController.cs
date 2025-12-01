using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SDGP.Data;
using SDGP.Filters;
using SDGP.Models;
using SDGP.Models.ViewModels;
using System.Text;
using System.Data.SqlClient;

namespace SDGP.Controllers
{
    [AdminOnly]
    public class AdminController : Controller
    {
        private readonly DatabaseContext _context;

        public AdminController(DatabaseContext context)
        {
            _context = context;
        }

        // GET: /Admin/Dashboard
        public IActionResult Dashboard()
        {
            var model = new DashboardViewModel
            {
                UserEmail = HttpContext.Session.GetString("UserEmail"),
                UserRol = HttpContext.Session.GetString("UserRol"),
                TotalCitasHoy = 5,
                CitasPendientes = 3,
                TotalPacientes = 10
            };
            return View(model);
        }

        // GET: /Admin/Usuarios
        public async Task<IActionResult> Usuarios()
        {
            var usuarios = new List<UsuarioViewModel>();
            var query = @"
                SELECT u.UsuarioID, u.Email, u.Rol, u.Activo, u.FechaRegistro,
                       COALESCE(m.Nombre + ' ' + m.Apellido, p.Nombre + ' ' + p.Apellido, 'SIN DATOS') as NombreCompleto,
                       e.Nombre as Especialidad
                FROM Usuarios u
                LEFT JOIN Medicos m ON u.UsuarioID = m.UsuarioID
                LEFT JOIN Pacientes p ON u.UsuarioID = p.UsuarioID
                LEFT JOIN Especialidades e ON m.EspecialidadID = e.EspecialidadID
                ORDER BY u.FechaRegistro DESC";

            using var reader = await _context.ExecuteReaderAsync(query);

            while (await reader.ReadAsync())
            {
                usuarios.Add(new UsuarioViewModel
                {
                    UsuarioID = Convert.ToInt32(reader["UsuarioID"]),
                    Email = reader["Email"].ToString(),
                    Rol = reader["Rol"].ToString(),
                    Activo = Convert.ToBoolean(reader["Activo"]),
                    FechaRegistro = Convert.ToDateTime(reader["FechaRegistro"]),
                    NombreCompleto = reader["NombreCompleto"].ToString(),
                    Especialidad = reader["Especialidad"]?.ToString()
                });
            }

            return View(usuarios);
        }

        // GET: /Admin/Medicos
        public async Task<IActionResult> Medicos()
        {
            var medicos = new List<MedicoViewModel>();
            var query = @"
                SELECT m.MedicoID, m.Nombre, m.Apellido, m.Telefono, m.Activo,
                       u.Email, e.Nombre as Especialidad
                FROM Medicos m
                INNER JOIN Usuarios u ON m.UsuarioID = u.UsuarioID
                INNER JOIN Especialidades e ON m.EspecialidadID = e.EspecialidadID
                ORDER BY m.Nombre, m.Apellido";

            using var reader = await _context.ExecuteReaderAsync(query);

            while (await reader.ReadAsync())
            {
                medicos.Add(new MedicoViewModel
                {
                    MedicoID = Convert.ToInt32(reader["MedicoID"]),
                    Nombre = reader["Nombre"].ToString(),
                    Apellido = reader["Apellido"].ToString(),
                    Telefono = reader["Telefono"].ToString(),
                    Email = reader["Email"].ToString(),
                    Especialidad = reader["Especialidad"].ToString(),
                    Activo = Convert.ToBoolean(reader["Activo"])
                });
            }

            return View(medicos);
        }

        // GET: /Admin/Pacientes
        public async Task<IActionResult> Pacientes()
        {
            var pacientes = new List<PacienteViewModel>();
            var query = @"
                SELECT p.PacienteID, p.Nombre, p.Apellido, p.FechaNacimiento, 
                       p.Telefono, p.Direccion, p.FechaRegistro, u.Email,
                       (SELECT COUNT(*) FROM Citas c WHERE c.PacienteID = p.PacienteID) as TotalCitas
                FROM Pacientes p
                INNER JOIN Usuarios u ON p.UsuarioID = u.UsuarioID
                ORDER BY p.FechaRegistro DESC";

            using var reader = await _context.ExecuteReaderAsync(query);

            while (await reader.ReadAsync())
            {
                var fechaNacimiento = Convert.ToDateTime(reader["FechaNacimiento"]);
                pacientes.Add(new PacienteViewModel
                {
                    PacienteID = Convert.ToInt32(reader["PacienteID"]),
                    Nombre = reader["Nombre"].ToString(),
                    Apellido = reader["Apellido"].ToString(),
                    Edad = DateTime.Now.Year - fechaNacimiento.Year,
                    Telefono = reader["Telefono"].ToString(),
                    Direccion = reader["Direccion"].ToString(),
                    Email = reader["Email"].ToString(),
                    FechaRegistro = Convert.ToDateTime(reader["FechaRegistro"])
                });
            }

            return View(pacientes);
        }

  

        // GET: /Admin/CrearUsuario
        public async Task<IActionResult> CrearUsuario()
        {
            var especialidades = await GetEspecialidades();
            ViewBag.Especialidades = especialidades;
            return View();
        }

        // POST: /Admin/CrearUsuario
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CrearUsuario(UsuarioCreateViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Especialidades = await GetEspecialidades();
                return View(model);
            }

            try
            {
                // 1. Crear usuario
                var passwordHash = HashPassword(model.Password);
                var queryUsuario = @"
                    INSERT INTO Usuarios (Email, PasswordHash, Rol)
                    VALUES (@Email, @PasswordHash, @Rol);
                    SELECT SCOPE_IDENTITY();";

                var parameters = new SqlParameter[]
                {
                    new SqlParameter("@Email", model.Email),
                    new SqlParameter("@PasswordHash", passwordHash),
                    new SqlParameter("@Rol", model.Rol)
                };

                var usuarioId = Convert.ToInt32(await _context.ExecuteScalarAsync(queryUsuario, parameters));

                // 2. Crear registro específico según el rol
                if (model.Rol == "Medico" && model.EspecialidadID.HasValue)
                {
                    var queryMedico = @"
                        INSERT INTO Medicos (UsuarioID, Nombre, Apellido, EspecialidadID, Telefono)
                        VALUES (@UsuarioID, @Nombre, @Apellido, @EspecialidadID, @Telefono)";

                    var medicoParams = new SqlParameter[]
                    {
                        new SqlParameter("@UsuarioID", usuarioId),
                        new SqlParameter("@Nombre", model.Nombre),
                        new SqlParameter("@Apellido", model.Apellido),
                        new SqlParameter("@EspecialidadID", model.EspecialidadID.Value),
                        new SqlParameter("@Telefono", model.Telefono ?? "")
                    };

                    await _context.ExecuteNonQueryAsync(queryMedico, medicoParams);
                }
                else if (model.Rol == "Paciente")
                {
                    var queryPaciente = @"
                        INSERT INTO Pacientes (UsuarioID, Nombre, Apellido, FechaNacimiento, Telefono, Direccion)
                        VALUES (@UsuarioID, @Nombre, @Apellido, @FechaNacimiento, @Telefono, @Direccion)";

                    var pacienteParams = new SqlParameter[]
                    {
                        new SqlParameter("@UsuarioID", usuarioId),
                        new SqlParameter("@Nombre", model.Nombre),
                        new SqlParameter("@Apellido", model.Apellido),
                        new SqlParameter("@FechaNacimiento", model.FechaNacimiento.Value),
                        new SqlParameter("@Telefono", model.Telefono ?? ""),
                        new SqlParameter("@Direccion", model.Direccion ?? "")
                    };

                    await _context.ExecuteNonQueryAsync(queryPaciente, pacienteParams);
                }

                TempData["Success"] = "Usuario creado exitosamente";
                return RedirectToAction("Usuarios");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Error al crear el usuario: " + ex.Message);
                ViewBag.Especialidades = await GetEspecialidades();
                return View(model);
            }
        }

        private async Task<List<Especialidad>> GetEspecialidades()
        {
            var especialidades = new List<Especialidad>();
            var query = "SELECT EspecialidadID, Nombre FROM Especialidades ORDER BY Nombre";

            using var reader = await _context.ExecuteReaderAsync(query);
            while (await reader.ReadAsync())
            {
                especialidades.Add(new Especialidad
                {
                    EspecialidadID = Convert.ToInt32(reader["EspecialidadID"]),
                    Nombre = reader["Nombre"].ToString()
                });
            }

            return especialidades;
        }

        private string HashPassword(string password)
        {
            using var sha256 = System.Security.Cryptography.SHA256.Create();
            var bytes = System.Text.Encoding.UTF8.GetBytes(password);
            var hash = sha256.ComputeHash(bytes);
            return Convert.ToBase64String(hash);
        }

        // GET: /Admin/Reportes
        public IActionResult Reportes()
        {
            return View();
        }

        // POST: /Admin/GenerarReporte
        [HttpPost]
        public async Task<IActionResult> GenerarReporte(string tipo, string formato)
        {
            try
            {
                var reporteData = await GenerarDatosReporte(tipo);
                var fileName = $"Reporte_{tipo}_{DateTime.Now:yyyyMMddHHmmss}";

                return formato.ToLower() switch
                {
                    "html" => GenerarReporteHtml(reporteData, fileName),
                    "csv" => GenerarReporteCsv(reporteData, fileName),
                    "txt" => GenerarReporteTexto(reporteData, fileName),
                    _ => BadRequest("Formato no soportado")
                };
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error al generar el reporte: " + ex.Message;
                return RedirectToAction("Reportes");
            }
        }

        // GET: /Admin/PrevisualizarReporte
        public async Task<IActionResult> PrevisualizarReporte(string tipo)
        {
            try
            {
                var reporteData = await GenerarDatosReporte(tipo);
                var model = new ReportePrevisualizacionViewModel
                {
                    TipoReporte = tipo,
                    Datos = reporteData,
                    FechaGeneracion = DateTime.Now
                };
                return View(model);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error al previsualizar el reporte: " + ex.Message;
                return RedirectToAction("Reportes");
            }
        }

        private async Task<ReporteData> GenerarDatosReporte(string tipo)
        {
            var reporte = new ReporteData { Tipo = tipo };

            switch (tipo.ToLower())
            {
                case "citas":
                    await GenerarReporteCitas(reporte);
                    break;
                case "usuarios":
                    await GenerarReporteUsuarios(reporte);
                    break;
                case "pacientes":
                    await GenerarReportePacientes(reporte);
                    break;
                case "medicos":
                    await GenerarReporteMedicos(reporte);
                    break;
                case "estadisticas":
                    await GenerarReporteEstadisticas(reporte);
                    break;
            }

            return reporte;
        }

        private async Task GenerarReporteCitas(ReporteData reporte)
        {
            var query = @"
                SELECT 
                    c.CitaID,
                    c.FechaCita,
                    c.Estado,
                    c.Motivo,
                    p.Nombre + ' ' + p.Apellido as PacienteNombre,
                    m.Nombre + ' ' + m.Apellido as MedicoNombre,
                    e.Nombre as Especialidad
                FROM Citas c
                INNER JOIN Pacientes p ON c.PacienteID = p.PacienteID
                INNER JOIN Medicos m ON c.MedicoID = m.MedicoID
                INNER JOIN Especialidades e ON m.EspecialidadID = e.EspecialidadID
                WHERE c.FechaCita >= DATEADD(DAY, -30, GETDATE())
                ORDER BY c.FechaCita DESC";

            using var reader = await _context.ExecuteReaderAsync(query);

            while (await reader.ReadAsync())
            {
                reporte.Citas.Add(new CitaReporte
                {
                    CitaID = Convert.ToInt32(reader["CitaID"]),
                    FechaCita = Convert.ToDateTime(reader["FechaCita"]),
                    Estado = reader["Estado"].ToString(),
                    Motivo = reader["Motivo"].ToString(),
                    PacienteNombre = reader["PacienteNombre"].ToString(),
                    MedicoNombre = reader["MedicoNombre"].ToString(),
                    Especialidad = reader["Especialidad"].ToString()
                });
            }
        }

        private async Task GenerarReporteUsuarios(ReporteData reporte)
        {
            var query = @"
                SELECT 
                    u.UsuarioID,
                    u.Email,
                    u.Rol,
                    u.Activo,
                    u.FechaRegistro,
                    COALESCE(m.Nombre + ' ' + m.Apellido, p.Nombre + ' ' + p.Apellido, 'Sistema') as NombreCompleto
                FROM Usuarios u
                LEFT JOIN Medicos m ON u.UsuarioID = m.UsuarioID
                LEFT JOIN Pacientes p ON u.UsuarioID = p.UsuarioID
                ORDER BY u.FechaRegistro DESC";

            using var reader = await _context.ExecuteReaderAsync(query);

            while (await reader.ReadAsync())
            {
                reporte.Usuarios.Add(new UsuarioReporte
                {
                    UsuarioID = Convert.ToInt32(reader["UsuarioID"]),
                    Email = reader["Email"].ToString(),
                    Rol = reader["Rol"].ToString(),
                    Activo = Convert.ToBoolean(reader["Activo"]),
                    FechaRegistro = Convert.ToDateTime(reader["FechaRegistro"]),
                    NombreCompleto = reader["NombreCompleto"].ToString()
                });
            }
        }

        private async Task GenerarReportePacientes(ReporteData reporte)
        {
            var query = @"
                SELECT 
                    p.PacienteID,
                    p.Nombre,
                    p.Apellido,
                    p.FechaNacimiento,
                    p.Telefono,
                    p.Direccion,
                    p.FechaRegistro,
                    u.Email,
                    (SELECT COUNT(*) FROM Citas c WHERE c.PacienteID = p.PacienteID) as TotalCitas
                FROM Pacientes p
                INNER JOIN Usuarios u ON p.UsuarioID = u.UsuarioID
                ORDER BY p.FechaRegistro DESC";

            using var reader = await _context.ExecuteReaderAsync(query);

            while (await reader.ReadAsync())
            {
                reporte.Pacientes.Add(new PacienteReporte
                {
                    PacienteID = Convert.ToInt32(reader["PacienteID"]),
                    Nombre = reader["Nombre"].ToString(),
                    Apellido = reader["Apellido"].ToString(),
                    FechaNacimiento = Convert.ToDateTime(reader["FechaNacimiento"]),
                    Telefono = reader["Telefono"].ToString(),
                    Direccion = reader["Direccion"].ToString(),
                    Email = reader["Email"].ToString(),
                    TotalCitas = Convert.ToInt32(reader["TotalCitas"])
                });
            }
        }

        private async Task GenerarReporteMedicos(ReporteData reporte)
        {
            var query = @"
                SELECT 
                    m.MedicoID,
                    m.Nombre,
                    m.Apellido,
                    e.Nombre as Especialidad,
                    m.Telefono,
                    u.Email,
                    (SELECT COUNT(*) FROM Citas c WHERE c.MedicoID = m.MedicoID) as TotalCitasAtendidas
                FROM Medicos m
                INNER JOIN Especialidades e ON m.EspecialidadID = e.EspecialidadID
                INNER JOIN Usuarios u ON m.UsuarioID = u.UsuarioID
                WHERE m.Activo = 1
                ORDER BY m.Nombre, m.Apellido";

            using var reader = await _context.ExecuteReaderAsync(query);

            while (await reader.ReadAsync())
            {
                reporte.Medicos.Add(new MedicoReporte
                {
                    MedicoID = Convert.ToInt32(reader["MedicoID"]),
                    Nombre = reader["Nombre"].ToString(),
                    Apellido = reader["Apellido"].ToString(),
                    Especialidad = reader["Especialidad"].ToString(),
                    Telefono = reader["Telefono"].ToString(),
                    Email = reader["Email"].ToString(),
                    TotalCitasAtendidas = Convert.ToInt32(reader["TotalCitasAtendidas"])
                });
            }
        }

        private async Task GenerarReporteEstadisticas(ReporteData reporte)
        {
            // Estadísticas generales
            var query = @"
                SELECT 
                    (SELECT COUNT(*) FROM Usuarios) as TotalUsuarios,
                    (SELECT COUNT(*) FROM Usuarios WHERE Rol = 'Paciente') as TotalPacientes,
                    (SELECT COUNT(*) FROM Usuarios WHERE Rol = 'Medico') as TotalMedicos,
                    (SELECT COUNT(*) FROM Citas WHERE Estado = 'Completada') as CitasCompletadas,
                    (SELECT COUNT(*) FROM Citas WHERE Estado = 'Pendiente') as CitasPendientes,
                    (SELECT COUNT(*) FROM Citas WHERE CAST(FechaCita AS DATE) = CAST(GETDATE() AS DATE)) as CitasHoy,
                    (SELECT COUNT(*) FROM Consultas) as TotalConsultas";

            using var reader = await _context.ExecuteReaderAsync(query);

            if (await reader.ReadAsync())
            {
                // Creamos un reporte especial de estadísticas
                var estadisticas = new List<CitaReporte>
                {
                    new CitaReporte { Estado = "Total Usuarios", PacienteNombre = reader["TotalUsuarios"].ToString() },
                    new CitaReporte { Estado = "Total Pacientes", PacienteNombre = reader["TotalPacientes"].ToString() },
                    new CitaReporte { Estado = "Total Médicos", PacienteNombre = reader["TotalMedicos"].ToString() },
                    new CitaReporte { Estado = "Citas Completadas", PacienteNombre = reader["CitasCompletadas"].ToString() },
                    new CitaReporte { Estado = "Citas Pendientes", PacienteNombre = reader["CitasPendientes"].ToString() },
                    new CitaReporte { Estado = "Citas Hoy", PacienteNombre = reader["CitasHoy"].ToString() },
                    new CitaReporte { Estado = "Total Consultas", PacienteNombre = reader["TotalConsultas"].ToString() }
                };

                reporte.Citas = estadisticas;
            }
        }

        private IActionResult GenerarReporteHtml(ReporteData data, string fileName)
        {
            var html = new StringBuilder();
            html.AppendLine("<!DOCTYPE html>");
            html.AppendLine("<html lang='es'>");
            html.AppendLine("<head>");
            html.AppendLine("<meta charset='UTF-8'>");
            html.AppendLine("<title>Reporte SDGP</title>");
            html.AppendLine("<style>");
            html.AppendLine("body { font-family: Arial, sans-serif; margin: 20px; }");
            html.AppendLine("h1 { color: #1e3a8a; }");
            html.AppendLine("table { width: 100%; border-collapse: collapse; margin-top: 20px; }");
            html.AppendLine("th { background-color: #3b82f6; color: white; padding: 10px; text-align: left; }");
            html.AppendLine("td { padding: 8px; border-bottom: 1px solid #ddd; }");
            html.AppendLine(".header { text-align: center; margin-bottom: 30px; }");
            html.AppendLine(".footer { margin-top: 50px; text-align: center; color: #666; }");
            html.AppendLine("</style>");
            html.AppendLine("</head>");
            html.AppendLine("<body>");

            html.AppendLine("<div class='header'>");
            html.AppendLine($"<h1>SDGP - Reporte de {data.Tipo.ToUpper()}</h1>");
            html.AppendLine($"<p>Generado el: {DateTime.Now.ToString("dd/MM/yyyy HH:mm")}</p>");
            html.AppendLine("</div>");

            switch (data.Tipo.ToLower())
            {
                case "citas":
                    GenerarTablaCitas(html, data);
                    break;
                case "usuarios":
                    GenerarTablaUsuarios(html, data);
                    break;
                case "pacientes":
                    GenerarTablaPacientes(html, data);
                    break;
                case "medicos":
                    GenerarTablaMedicos(html, data);
                    break;
                case "estadisticas":
                    GenerarTablaEstadisticas(html, data);
                    break;
            }

            html.AppendLine("<div class='footer'>");
            html.AppendLine("<p>Sistema de Gestión de Pacientes (SDGP) - Reporte generado automáticamente</p>");
            html.AppendLine("</div>");

            html.AppendLine("</body>");
            html.AppendLine("</html>");

            return File(Encoding.UTF8.GetBytes(html.ToString()), "text/html", $"{fileName}.html");
        }

        private void GenerarTablaCitas(StringBuilder html, ReporteData data)
        {
            html.AppendLine("<table>");
            html.AppendLine("<thead><tr><th>ID</th><th>Fecha</th><th>Paciente</th><th>Médico</th><th>Especialidad</th><th>Estado</th><th>Motivo</th></tr></thead>");
            html.AppendLine("<tbody>");

            foreach (var cita in data.Citas)
            {
                html.AppendLine($"<tr>");
                html.AppendLine($"<td>{cita.CitaID}</td>");
                html.AppendLine($"<td>{cita.FechaCita:dd/MM/yyyy HH:mm}</td>");
                html.AppendLine($"<td>{cita.PacienteNombre}</td>");
                html.AppendLine($"<td>{cita.MedicoNombre}</td>");
                html.AppendLine($"<td>{cita.Especialidad}</td>");
                html.AppendLine($"<td>{cita.Estado}</td>");
                html.AppendLine($"<td>{cita.Motivo}</td>");
                html.AppendLine($"</tr>");
            }

            html.AppendLine("</tbody>");
            html.AppendLine("</table>");
        }

        private void GenerarTablaUsuarios(StringBuilder html, ReporteData data)
        {
            html.AppendLine("<table>");
            html.AppendLine("<thead><tr><th>ID</th><th>Email</th><th>Nombre</th><th>Rol</th><th>Estado</th><th>Fecha Registro</th></tr></thead>");
            html.AppendLine("<tbody>");

            foreach (var usuario in data.Usuarios)
            {
                html.AppendLine($"<tr>");
                html.AppendLine($"<td>{usuario.UsuarioID}</td>");
                html.AppendLine($"<td>{usuario.Email}</td>");
                html.AppendLine($"<td>{usuario.NombreCompleto}</td>");
                html.AppendLine($"<td>{usuario.Rol}</td>");
                html.AppendLine($"<td>{(usuario.Activo ? "Activo" : "Inactivo")}</td>");
                html.AppendLine($"<td>{usuario.FechaRegistro:dd/MM/yyyy}</td>");
                html.AppendLine($"</tr>");
            }

            html.AppendLine("</tbody>");
            html.AppendLine("</table>");
        }

        private void GenerarTablaPacientes(StringBuilder html, ReporteData data)
        {
            html.AppendLine("<table>");
            html.AppendLine("<thead><tr><th>ID</th><th>Nombre</th><th>Email</th><th>Teléfono</th><th>Edad</th><th>Total Citas</th><th>Fecha Registro</th></tr></thead>");
            html.AppendLine("<tbody>");

            foreach (var paciente in data.Pacientes)
            {
                html.AppendLine($"<tr>");
                html.AppendLine($"<td>{paciente.PacienteID}</td>");
                html.AppendLine($"<td>{paciente.Nombre} {paciente.Apellido}</td>");
                html.AppendLine($"<td>{paciente.Email}</td>");
                html.AppendLine($"<td>{paciente.Telefono}</td>");
                html.AppendLine($"<td>{paciente.Edad} años</td>");
                html.AppendLine($"<td>{paciente.TotalCitas}</td>");
                html.AppendLine($"<td>{paciente.FechaNacimiento:dd/MM/yyyy}</td>");
                html.AppendLine($"</tr>");
            }

            html.AppendLine("</tbody>");
            html.AppendLine("</table>");
        }

        private void GenerarTablaMedicos(StringBuilder html, ReporteData data)
        {
            html.AppendLine("<table>");
            html.AppendLine("<thead><tr><th>ID</th><th>Nombre</th><th>Email</th><th>Especialidad</th><th>Teléfono</th><th>Citas Atendidas</th></tr></thead>");
            html.AppendLine("<tbody>");

            foreach (var medico in data.Medicos)
            {
                html.AppendLine($"<tr>");
                html.AppendLine($"<td>{medico.MedicoID}</td>");
                html.AppendLine($"<td>{medico.Nombre} {medico.Apellido}</td>");
                html.AppendLine($"<td>{medico.Email}</td>");
                html.AppendLine($"<td>{medico.Especialidad}</td>");
                html.AppendLine($"<td>{medico.Telefono}</td>");
                html.AppendLine($"<td>{medico.TotalCitasAtendidas}</td>");
                html.AppendLine($"</tr>");
            }

            html.AppendLine("</tbody>");
            html.AppendLine("</table>");
        }

        private void GenerarTablaEstadisticas(StringBuilder html, ReporteData data)
        {
            html.AppendLine("<table>");
            html.AppendLine("<thead><tr><th>Estadística</th><th>Valor</th></tr></thead>");
            html.AppendLine("<tbody>");

            foreach (var estadistica in data.Citas)
            {
                html.AppendLine($"<tr>");
                html.AppendLine($"<td><strong>{estadistica.Estado}</strong></td>");
                html.AppendLine($"<td>{estadistica.PacienteNombre}</td>");
                html.AppendLine($"</tr>");
            }

            html.AppendLine("</tbody>");
            html.AppendLine("</table>");
        }

        private IActionResult GenerarReporteCsv(ReporteData data, string fileName)
        {
            var csv = new StringBuilder();

            switch (data.Tipo.ToLower())
            {
                case "citas":
                    csv.AppendLine("CitaID,FechaCita,Paciente,Médico,Especialidad,Estado,Motivo");
                    foreach (var cita in data.Citas)
                    {
                        csv.AppendLine($"{cita.CitaID},{cita.FechaCita:yyyy-MM-dd HH:mm},{cita.PacienteNombre},{cita.MedicoNombre},{cita.Especialidad},{cita.Estado},\"{cita.Motivo}\"");
                    }
                    break;

                case "usuarios":
                    csv.AppendLine("UsuarioID,Email,Nombre,Rol,Estado,FechaRegistro");
                    foreach (var usuario in data.Usuarios)
                    {
                        csv.AppendLine($"{usuario.UsuarioID},{usuario.Email},{usuario.NombreCompleto},{usuario.Rol},{(usuario.Activo ? "Activo" : "Inactivo")},{usuario.FechaRegistro:yyyy-MM-dd}");
                    }
                    break;

                case "pacientes":
                    csv.AppendLine("PacienteID,Nombre,Apellido,Email,Telefono,Edad,TotalCitas,FechaNacimiento");
                    foreach (var paciente in data.Pacientes)
                    {
                        csv.AppendLine($"{paciente.PacienteID},{paciente.Nombre},{paciente.Apellido},{paciente.Email},{paciente.Telefono},{paciente.Edad},{paciente.TotalCitas},{paciente.FechaNacimiento:yyyy-MM-dd}");
                    }
                    break;

                case "medicos":
                    csv.AppendLine("MedicoID,Nombre,Apellido,Email,Especialidad,Telefono,CitasAtendidas");
                    foreach (var medico in data.Medicos)
                    {
                        csv.AppendLine($"{medico.MedicoID},{medico.Nombre},{medico.Apellido},{medico.Email},{medico.Especialidad},{medico.Telefono},{medico.TotalCitasAtendidas}");
                    }
                    break;

                case "estadisticas":
                    csv.AppendLine("Estadistica,Valor");
                    foreach (var estadistica in data.Citas)
                    {
                        csv.AppendLine($"{estadistica.Estado},{estadistica.PacienteNombre}");
                    }
                    break;
            }

            return File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv", $"{fileName}.csv");
        }

        private IActionResult GenerarReporteTexto(ReporteData data, string fileName)
        {
            var texto = new StringBuilder();
            texto.AppendLine("==========================================");
            texto.AppendLine($"SDGP - REPORTE DE {data.Tipo.ToUpper()}");
            texto.AppendLine($"Generado el: {DateTime.Now:dd/MM/yyyy HH:mm}");
            texto.AppendLine("==========================================");
            texto.AppendLine();

            switch (data.Tipo.ToLower())
            {
                case "citas":
                    texto.AppendLine("ID | Fecha | Paciente | Médico | Especialidad | Estado | Motivo");
                    texto.AppendLine("----------------------------------------------------------------");
                    foreach (var cita in data.Citas)
                    {
                        texto.AppendLine($"{cita.CitaID} | {cita.FechaCita:dd/MM/yyyy HH:mm} | {cita.PacienteNombre} | {cita.MedicoNombre} | {cita.Especialidad} | {cita.Estado} | {cita.Motivo}");
                    }
                    break;

                case "usuarios":
                    texto.AppendLine("ID | Email | Nombre | Rol | Estado | Fecha Registro");
                    texto.AppendLine("----------------------------------------------------");
                    foreach (var usuario in data.Usuarios)
                    {
                        texto.AppendLine($"{usuario.UsuarioID} | {usuario.Email} | {usuario.NombreCompleto} | {usuario.Rol} | {(usuario.Activo ? "Activo" : "Inactivo")} | {usuario.FechaRegistro:dd/MM/yyyy}");
                    }
                    break;

                case "pacientes":
                    texto.AppendLine("ID | Nombre | Email | Teléfono | Edad | Citas | Fecha Nacimiento");
                    texto.AppendLine("-----------------------------------------------------------------");
                    foreach (var paciente in data.Pacientes)
                    {
                        texto.AppendLine($"{paciente.PacienteID} | {paciente.Nombre} {paciente.Apellido} | {paciente.Email} | {paciente.Telefono} | {paciente.Edad} años | {paciente.TotalCitas} | {paciente.FechaNacimiento:dd/MM/yyyy}");
                    }
                    break;

                case "medicos":
                    texto.AppendLine("ID | Nombre | Email | Especialidad | Teléfono | Citas Atendidas");
                    texto.AppendLine("---------------------------------------------------------------");
                    foreach (var medico in data.Medicos)
                    {
                        texto.AppendLine($"{medico.MedicoID} | {medico.Nombre} {medico.Apellido} | {medico.Email} | {medico.Especialidad} | {medico.Telefono} | {medico.TotalCitasAtendidas}");
                    }
                    break;

                case "estadisticas":
                    texto.AppendLine("ESTADÍSTICA | VALOR");
                    texto.AppendLine("-------------------");
                    foreach (var estadistica in data.Citas)
                    {
                        texto.AppendLine($"{estadistica.Estado} | {estadistica.PacienteNombre}");
                    }
                    break;
            }

            texto.AppendLine();
            texto.AppendLine("==========================================");
            texto.AppendLine("Sistema de Gestión de Pacientes (SDGP)");
            texto.AppendLine("Reporte generado automáticamente");
            texto.AppendLine("==========================================");

            return File(Encoding.UTF8.GetBytes(texto.ToString()), "text/plain", $"{fileName}.txt");
        }







    }
}