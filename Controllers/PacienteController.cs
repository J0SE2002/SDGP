using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using SDGP.Data;
using SDGP.Models.ViewModels;
using SDGP.Filters;
using System.Data.SqlClient;

namespace SDGP.Controllers
{
    [PacienteOnly]
    public class PacienteController : Controller
    {
        private readonly DatabaseContext _context;

        public PacienteController(DatabaseContext context)
        {
            _context = context;
        }

        // GET: /Paciente/Dashboard
        public IActionResult Dashboard()
        {
            var model = new DashboardViewModel
            {
                UserEmail = HttpContext.Session.GetString("UserEmail"),
                UserRol = HttpContext.Session.GetString("UserRol"),
                TotalCitasHoy = 1,
                CitasPendientes = 2,
                TotalPacientes = 1
            };
            return View(model);
        }

        // GET: /Paciente/MisCitas
        public async Task<IActionResult> MisCitas()
        {
            var citas = new List<CitaListViewModel>();
            var userId = HttpContext.Session.GetInt32("UserId");

            var query = @"
                SELECT c.CitaID, c.FechaCita, c.Estado, c.Motivo, c.FechaSolicitud,
                       m.Nombre + ' ' + m.Apellido as MedicoNombre,
                       e.Nombre as Especialidad
                FROM Citas c
                INNER JOIN Medicos m ON c.MedicoID = m.MedicoID
                INNER JOIN Especialidades e ON m.EspecialidadID = e.EspecialidadID
                INNER JOIN Pacientes p ON c.PacienteID = p.PacienteID
                WHERE p.UsuarioID = @UsuarioID
                ORDER BY c.FechaCita DESC";

            var parameters = new SqlParameter[]
            {
                new SqlParameter("@UsuarioID", userId)
            };

            using var reader = await _context.ExecuteReaderAsync(query, parameters);

            while (await reader.ReadAsync())
            {
                citas.Add(new CitaListViewModel
                {
                    CitaID = Convert.ToInt32(reader["CitaID"]),
                    FechaCita = Convert.ToDateTime(reader["FechaCita"]),
                    Estado = reader["Estado"].ToString(),
                    Motivo = reader["Motivo"].ToString(),
                    FechaSolicitud = Convert.ToDateTime(reader["FechaSolicitud"]),
                    MedicoNombre = reader["MedicoNombre"].ToString(),
                    Especialidad = reader["Especialidad"].ToString()
                });
            }

            return View(citas);
        }

        // GET: /Paciente/SolicitarCita
        public async Task<IActionResult> SolicitarCita()
        {
            var medicos = await GetMedicos();
            ViewBag.Medicos = medicos;
            return View();
        }

        // POST: /Paciente/SolicitarCita
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SolicitarCita(CitaViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Medicos = await GetMedicos();
                return View(model);
            }

            var userId = HttpContext.Session.GetInt32("UserId");

            try
            {
                var query = @"
                    INSERT INTO Citas (PacienteID, MedicoID, FechaCita, Motivo, Estado)
                    SELECT p.PacienteID, @MedicoID, @FechaCita, @Motivo, 'Pendiente'
                    FROM Pacientes p
                    WHERE p.UsuarioID = @UsuarioID";

                var parameters = new SqlParameter[]
                {
                    new SqlParameter("@UsuarioID", userId),
                    new SqlParameter("@MedicoID", model.MedicoID),
                    new SqlParameter("@FechaCita", model.FechaCita),
                    new SqlParameter("@Motivo", model.Motivo ?? "")
                };

                var result = await _context.ExecuteNonQueryAsync(query, parameters);

                if (result > 0)
                {
                    TempData["Success"] = "Cita solicitada correctamente. Espere la confirmación del médico.";
                    return RedirectToAction("MisCitas");
                }
                else
                {
                    TempData["Error"] = "Error al solicitar la cita";
                    ViewBag.Medicos = await GetMedicos();
                    return View(model);
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error al solicitar la cita: " + ex.Message;
                ViewBag.Medicos = await GetMedicos();
                return View(model);
            }
        }

        private async Task<List<MedicoViewModel>> GetMedicos()
        {
            var medicos = new List<MedicoViewModel>();
            var query = @"
                SELECT m.MedicoID, m.Nombre, m.Apellido, e.Nombre as Especialidad
                FROM Medicos m
                INNER JOIN Especialidades e ON m.EspecialidadID = e.EspecialidadID
                WHERE m.Activo = 1
                ORDER BY m.Nombre, m.Apellido";

            using var reader = await _context.ExecuteReaderAsync(query);

            while (await reader.ReadAsync())
            {
                medicos.Add(new MedicoViewModel
                {
                    MedicoID = Convert.ToInt32(reader["MedicoID"]),
                    Nombre = reader["Nombre"].ToString(),
                    Apellido = reader["Apellido"].ToString(),
                    Especialidad = reader["Especialidad"].ToString()
                });
            }

            return medicos;
        }
    }
}