using System.ComponentModel.DataAnnotations;

namespace SDGP.Models
{
    public class Cita
    {
        public int CitaID { get; set; }
        public int PacienteID { get; set; }
        public int MedicoID { get; set; }

        [Required]
        public DateTime FechaCita { get; set; }

        public string Estado { get; set; } = "Pendiente";
        public string Motivo { get; set; }
        public DateTime FechaSolicitud { get; set; } = DateTime.Now;

        // Propiedades de navegación
        public Paciente Paciente { get; set; }
        public Medico Medico { get; set; }

    }
}