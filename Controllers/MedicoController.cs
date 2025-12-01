using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using SDGP.Data;
using SDGP.Models.ViewModels;
using SDGP.Filters;
using System.Data.SqlClient;

namespace SDGP.Controllers
{
    [MedicoOnly]
    public class MedicoController : Controller
    {
        private readonly DatabaseContext _context;

        public MedicoController(DatabaseContext context)
        {
            _context = context;
        }

        // GET: /Medico/Dashboard
        public IActionResult Dashboard()
        {
            var model = new DashboardViewModel
            {
                UserEmail = HttpContext.Session.GetString("UserEmail"),
                UserRol = HttpContext.Session.GetString("UserRol"),
                TotalCitasHoy = GetCitasHoy(),
                CitasPendientes = GetCitasPendientes(),
                TotalPacientes = GetTotalPacientes()
            };
            return View(model);
        }

        // GET: /Medico/Citas
        public async Task<IActionResult> Citas()
        {
            var citas = new List<CitaListViewModel>();
            var userId = HttpContext.Session.GetInt32("UserId");

            var query = @"
                SELECT c.CitaID, c.FechaCita, c.Estado, c.Motivo, c.FechaSolicitud,
                       p.Nombre + ' ' + p.Apellido as PacienteNombre,
                       p.Telefono as PacienteTelefono,
                       p.PacienteID
                FROM Citas c
                INNER JOIN Pacientes p ON c.PacienteID = p.PacienteID
                INNER JOIN Medicos m ON c.MedicoID = m.MedicoID
                WHERE m.UsuarioID = @UsuarioID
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
                    PacienteNombre = reader["PacienteNombre"].ToString(),
                    PacienteTelefono = reader["PacienteTelefono"].ToString(),
                    PacienteID = Convert.ToInt32(reader["PacienteID"])
                });
            }

            return View(citas);
        }

        // POST: /Medico/ActualizarEstadoCita
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ActualizarEstadoCita(int citaId, string estado)
        {
            var userId = HttpContext.Session.GetInt32("UserId");

            var query = @"
                UPDATE Citas 
                SET Estado = @Estado 
                WHERE CitaID = @CitaID 
                AND MedicoID IN (SELECT MedicoID FROM Medicos WHERE UsuarioID = @UsuarioID)";

            var parameters = new SqlParameter[]
            {
                new SqlParameter("@Estado", estado),
                new SqlParameter("@CitaID", citaId),
                new SqlParameter("@UsuarioID", userId)
            };

            var result = await _context.ExecuteNonQueryAsync(query, parameters);

            if (result > 0)
                TempData["Success"] = "Estado de cita actualizado correctamente";
            else
                TempData["Error"] = "Error al actualizar la cita";

            return RedirectToAction("Citas");
        }

        // GET: /Medico/Consultas
        public async Task<IActionResult> Consultas()
        {
            var consultas = new List<ConsultaViewModel>();
            var userId = HttpContext.Session.GetInt32("UserId");

            var query = @"
                SELECT con.ConsultaID, con.Diagnostico, con.Tratamiento, con.Observaciones, con.FechaConsulta,
                       c.CitaID, c.FechaCita, c.Motivo as MotivoCita,
                       p.Nombre + ' ' + p.Apellido as PacienteNombre
                FROM Consultas con
                INNER JOIN Citas c ON con.CitaID = c.CitaID
                INNER JOIN Pacientes p ON c.PacienteID = p.PacienteID
                INNER JOIN Medicos m ON c.MedicoID = m.MedicoID
                WHERE m.UsuarioID = @UsuarioID
                ORDER BY con.FechaConsulta DESC";

            var parameters = new SqlParameter[]
            {
                new SqlParameter("@UsuarioID", userId)
            };

            using var reader = await _context.ExecuteReaderAsync(query, parameters);

            while (await reader.ReadAsync())
            {
                consultas.Add(new ConsultaViewModel
                {
                    ConsultaID = Convert.ToInt32(reader["ConsultaID"]),
                    CitaID = Convert.ToInt32(reader["CitaID"]),
                    Diagnostico = reader["Diagnostico"].ToString(),
                    Tratamiento = reader["Tratamiento"].ToString(),
                    Observaciones = reader["Observaciones"].ToString(),
                    FechaConsulta = Convert.ToDateTime(reader["FechaConsulta"]),
                    PacienteNombre = reader["PacienteNombre"].ToString(),
                    FechaCita = Convert.ToDateTime(reader["FechaCita"]),
                    MotivoCita = reader["MotivoCita"].ToString()
                });
            }

            ViewBag.CitasPendientes = await GetCitasParaConsulta();
            return View(consultas);
        }

        // GET: /Medico/CrearConsulta
        public async Task<IActionResult> CrearConsulta(int? citaId = null)
        {
            var citas = await GetCitasParaConsulta();
            ViewBag.Citas = citas;

            if (citaId.HasValue)
            {
                var cita = citas.FirstOrDefault(c => c.CitaID == citaId.Value);
                if (cita != null)
                {
                    var model = new ConsultaViewModel
                    {
                        CitaID = cita.CitaID,
                        PacienteNombre = cita.PacienteNombre,
                        FechaCita = cita.FechaCita,
                        MotivoCita = cita.Motivo
                    };
                    return View(model);
                }
            }

            return View(new ConsultaViewModel());
        }

        // POST: /Medico/CrearConsulta
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CrearConsulta(ConsultaViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Citas = await GetCitasParaConsulta();
                return View(model);
            }

            try
            {
                var userId = HttpContext.Session.GetInt32("UserId");

                // Verificar que la cita pertenece al médico
                var verificarQuery = @"
                    SELECT COUNT(*) 
                    FROM Citas c
                    INNER JOIN Medicos m ON c.MedicoID = m.MedicoID
                    WHERE c.CitaID = @CitaID AND m.UsuarioID = @UsuarioID";

                var verificarParams = new SqlParameter[]
                {
                    new SqlParameter("@CitaID", model.CitaID),
                    new SqlParameter("@UsuarioID", userId)
                };

                var existe = Convert.ToInt32(await _context.ExecuteScalarAsync(verificarQuery, verificarParams)) > 0;

                if (!existe)
                {
                    TempData["Error"] = "No tiene permisos para acceder a esta cita";
                    ViewBag.Citas = await GetCitasParaConsulta();
                    return View(model);
                }

                // Insertar la consulta
                var insertQuery = @"
                    INSERT INTO Consultas (CitaID, Diagnostico, Tratamiento, Observaciones, FechaConsulta)
                    VALUES (@CitaID, @Diagnostico, @Tratamiento, @Observaciones, GETDATE())";

                var insertParams = new SqlParameter[]
                {
                    new SqlParameter("@CitaID", model.CitaID),
                    new SqlParameter("@Diagnostico", model.Diagnostico),
                    new SqlParameter("@Tratamiento", model.Tratamiento),
                    new SqlParameter("@Observaciones", model.Observaciones ?? "")
                };

                var result = await _context.ExecuteNonQueryAsync(insertQuery, insertParams);

                if (result > 0)
                {
                    // Actualizar el estado de la cita a "Completada"
                    await ActualizarEstadoCita(model.CitaID, "Completada");

                    TempData["Success"] = "Consulta registrada exitosamente";
                    return RedirectToAction("Consultas");
                }
                else
                {
                    TempData["Error"] = "Error al registrar la consulta";
                    ViewBag.Citas = await GetCitasParaConsulta();
                    return View(model);
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error al registrar la consulta: " + ex.Message;
                ViewBag.Citas = await GetCitasParaConsulta();
                return View(model);
            }
        }

        // GET: /Medico/EditarConsulta/{id}
        public async Task<IActionResult> EditarConsulta(int id)
        {
            var userId = HttpContext.Session.GetInt32("UserId");

            var query = @"
                SELECT con.ConsultaID, con.CitaID, con.Diagnostico, con.Tratamiento, con.Observaciones, con.FechaConsulta,
                       p.Nombre + ' ' + p.Apellido as PacienteNombre,
                       c.FechaCita, c.Motivo as MotivoCita
                FROM Consultas con
                INNER JOIN Citas c ON con.CitaID = c.CitaID
                INNER JOIN Pacientes p ON c.PacienteID = p.PacienteID
                INNER JOIN Medicos m ON c.MedicoID = m.MedicoID
                WHERE con.ConsultaID = @ConsultaID AND m.UsuarioID = @UsuarioID";

            var parameters = new SqlParameter[]
            {
                new SqlParameter("@ConsultaID", id),
                new SqlParameter("@UsuarioID", userId)
            };

            using var reader = await _context.ExecuteReaderAsync(query, parameters);

            if (await reader.ReadAsync())
            {
                var consulta = new ConsultaViewModel
                {
                    ConsultaID = Convert.ToInt32(reader["ConsultaID"]),
                    CitaID = Convert.ToInt32(reader["CitaID"]),
                    Diagnostico = reader["Diagnostico"].ToString(),
                    Tratamiento = reader["Tratamiento"].ToString(),
                    Observaciones = reader["Observaciones"].ToString(),
                    FechaConsulta = Convert.ToDateTime(reader["FechaConsulta"]),
                    PacienteNombre = reader["PacienteNombre"].ToString(),
                    FechaCita = Convert.ToDateTime(reader["FechaCita"]),
                    MotivoCita = reader["MotivoCita"].ToString()
                };

                return View(consulta);
            }

            TempData["Error"] = "Consulta no encontrada";
            return RedirectToAction("Consultas");
        }

        // POST: /Medico/EditarConsulta
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditarConsulta(ConsultaViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var userId = HttpContext.Session.GetInt32("UserId");

                // Verificar que la consulta pertenece al médico
                var verificarQuery = @"
                    SELECT COUNT(*) 
                    FROM Consultas con
                    INNER JOIN Citas c ON con.CitaID = c.CitaID
                    INNER JOIN Medicos m ON c.MedicoID = m.MedicoID
                    WHERE con.ConsultaID = @ConsultaID AND m.UsuarioID = @UsuarioID";

                var verificarParams = new SqlParameter[]
                {
                    new SqlParameter("@ConsultaID", model.ConsultaID),
                    new SqlParameter("@UsuarioID", userId)
                };

                var existe = Convert.ToInt32(await _context.ExecuteScalarAsync(verificarQuery, verificarParams)) > 0;

                if (!existe)
                {
                    TempData["Error"] = "No tiene permisos para editar esta consulta";
                    return View(model);
                }

                // Actualizar la consulta
                var updateQuery = @"
                    UPDATE Consultas 
                    SET Diagnostico = @Diagnostico, 
                        Tratamiento = @Tratamiento, 
                        Observaciones = @Observaciones
                    WHERE ConsultaID = @ConsultaID";

                var updateParams = new SqlParameter[]
                {
                    new SqlParameter("@ConsultaID", model.ConsultaID),
                    new SqlParameter("@Diagnostico", model.Diagnostico),
                    new SqlParameter("@Tratamiento", model.Tratamiento),
                    new SqlParameter("@Observaciones", model.Observaciones ?? "")
                };

                var result = await _context.ExecuteNonQueryAsync(updateQuery, updateParams);

                if (result > 0)
                {
                    TempData["Success"] = "Consulta actualizada exitosamente";
                    return RedirectToAction("Consultas");
                }
                else
                {
                    TempData["Error"] = "Error al actualizar la consulta";
                    return View(model);
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error al actualizar la consulta: " + ex.Message;
                return View(model);
            }
        }

        // POST: /Medico/EliminarConsulta
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EliminarConsulta(int consultaId)
        {
            try
            {
                var userId = HttpContext.Session.GetInt32("UserId");

                // Verificar que la consulta pertenece al médico
                var verificarQuery = @"
                    SELECT COUNT(*) 
                    FROM Consultas con
                    INNER JOIN Citas c ON con.CitaID = c.CitaID
                    INNER JOIN Medicos m ON c.MedicoID = m.MedicoID
                    WHERE con.ConsultaID = @ConsultaID AND m.UsuarioID = @UsuarioID";

                var verificarParams = new SqlParameter[]
                {
                    new SqlParameter("@ConsultaID", consultaId),
                    new SqlParameter("@UsuarioID", userId)
                };

                var existe = Convert.ToInt32(await _context.ExecuteScalarAsync(verificarQuery, verificarParams)) > 0;

                if (!existe)
                {
                    TempData["Error"] = "No tiene permisos para eliminar esta consulta";
                    return RedirectToAction("Consultas");
                }

                // Eliminar la consulta
                var deleteQuery = "DELETE FROM Consultas WHERE ConsultaID = @ConsultaID";
                var deleteParams = new SqlParameter[] { new SqlParameter("@ConsultaID", consultaId) };

                var result = await _context.ExecuteNonQueryAsync(deleteQuery, deleteParams);

                if (result > 0)
                {
                    TempData["Success"] = "Consulta eliminada exitosamente";
                }
                else
                {
                    TempData["Error"] = "Error al eliminar la consulta";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error al eliminar la consulta: " + ex.Message;
            }

            return RedirectToAction("Consultas");
        }

        // MÉTODOS AUXILIARES PRIVADOS
        private int GetCitasHoy()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var query = @"
                SELECT COUNT(*) 
                FROM Citas c
                INNER JOIN Medicos m ON c.MedicoID = m.MedicoID
                WHERE m.UsuarioID = @UsuarioID 
                AND CAST(c.FechaCita AS DATE) = CAST(GETDATE() AS DATE)";

            var parameters = new SqlParameter[] { new SqlParameter("@UsuarioID", userId) };

            using var reader = _context.ExecuteReaderAsync(query, parameters).Result;
            if (reader.Read())
            {
                return Convert.ToInt32(reader[0]);
            }
            return 0;
        }

        private int GetCitasPendientes()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var query = @"
                SELECT COUNT(*) 
                FROM Citas c
                INNER JOIN Medicos m ON c.MedicoID = m.MedicoID
                WHERE m.UsuarioID = @UsuarioID 
                AND c.Estado = 'Pendiente'";

            var parameters = new SqlParameter[] { new SqlParameter("@UsuarioID", userId) };

            using var reader = _context.ExecuteReaderAsync(query, parameters).Result;
            if (reader.Read())
            {
                return Convert.ToInt32(reader[0]);
            }
            return 0;
        }

        private int GetTotalPacientes()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var query = @"
                SELECT COUNT(DISTINCT p.PacienteID)
                FROM Citas c
                INNER JOIN Pacientes p ON c.PacienteID = p.PacienteID
                INNER JOIN Medicos m ON c.MedicoID = m.MedicoID
                WHERE m.UsuarioID = @UsuarioID";

            var parameters = new SqlParameter[] { new SqlParameter("@UsuarioID", userId) };

            using var reader = _context.ExecuteReaderAsync(query, parameters).Result;
            if (reader.Read())
            {
                return Convert.ToInt32(reader[0]);
            }
            return 0;
        }

        private async Task<List<CitaConsultaViewModel>> GetCitasParaConsulta()
        {
            var citas = new List<CitaConsultaViewModel>();
            var userId = HttpContext.Session.GetInt32("UserId");

            var query = @"
                SELECT c.CitaID, c.FechaCita, c.Motivo,
                       p.Nombre + ' ' + p.Apellido as PacienteNombre,
                       p.PacienteID
                FROM Citas c
                INNER JOIN Pacientes p ON c.PacienteID = p.PacienteID
                INNER JOIN Medicos m ON c.MedicoID = m.MedicoID
                WHERE m.UsuarioID = @UsuarioID 
                AND c.Estado IN ('Confirmada', 'Pendiente')
                AND NOT EXISTS (SELECT 1 FROM Consultas con WHERE con.CitaID = c.CitaID)
                ORDER BY c.FechaCita DESC";

            var parameters = new SqlParameter[] { new SqlParameter("@UsuarioID", userId) };

            using var reader = await _context.ExecuteReaderAsync(query, parameters);

            while (await reader.ReadAsync())
            {
                citas.Add(new CitaConsultaViewModel
                {
                    CitaID = Convert.ToInt32(reader["CitaID"]),
                    FechaCita = Convert.ToDateTime(reader["FechaCita"]),
                    Motivo = reader["Motivo"].ToString(),
                    PacienteNombre = reader["PacienteNombre"].ToString(),
                    PacienteID = Convert.ToInt32(reader["PacienteID"])
                });
            }

            return citas;
        }
    }
}