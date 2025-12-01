namespace SDGP.Models.ViewModels
{
    public class ReportePrevisualizacionViewModel
    {
        public string TipoReporte { get; set; }
        public ReporteData Datos { get; set; }
        public DateTime FechaGeneracion { get; set; }
    }

    public class ReporteData
    {
        public string Tipo { get; set; }
        public List<CitaReporte> Citas { get; set; } = new List<CitaReporte>();
        public List<UsuarioReporte> Usuarios { get; set; } = new List<UsuarioReporte>();
        public List<PacienteReporte> Pacientes { get; set; } = new List<PacienteReporte>();
        public List<MedicoReporte> Medicos { get; set; } = new List<MedicoReporte>();
    }

    public class CitaReporte
    {
        public int CitaID { get; set; }
        public DateTime FechaCita { get; set; }
        public string Estado { get; set; }
        public string Motivo { get; set; }
        public string PacienteNombre { get; set; }
        public string MedicoNombre { get; set; }
        public string Especialidad { get; set; }
    }

    public class UsuarioReporte
    {
        public int UsuarioID { get; set; }
        public string Email { get; set; }
        public string Rol { get; set; }
        public bool Activo { get; set; }
        public DateTime FechaRegistro { get; set; }
        public string NombreCompleto { get; set; }
    }

    public class PacienteReporte
    {
        public int PacienteID { get; set; }
        public string Nombre { get; set; }
        public string Apellido { get; set; }
        public DateTime FechaNacimiento { get; set; }
        public string Telefono { get; set; }
        public string Direccion { get; set; }
        public string Email { get; set; }
        public int TotalCitas { get; set; }
        public int Edad => DateTime.Now.Year - FechaNacimiento.Year;
    }

    public class MedicoReporte
    {
        public int MedicoID { get; set; }
        public string Nombre { get; set; }
        public string Apellido { get; set; }
        public string Especialidad { get; set; }
        public string Telefono { get; set; }
        public string Email { get; set; }
        public int TotalCitasAtendidas { get; set; }
    }
}