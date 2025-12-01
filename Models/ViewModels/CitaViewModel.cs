using System.ComponentModel.DataAnnotations;

namespace SDGP.Models.ViewModels
{
    public class CitaViewModel
    {
        public int CitaID { get; set; }

        [Required(ErrorMessage = "La fecha de la cita es requerida")]
        public DateTime FechaCita { get; set; }

        [Required(ErrorMessage = "El médico es requerido")]
        public int MedicoID { get; set; }

        [StringLength(500, ErrorMessage = "El motivo no puede exceder 500 caracteres")]
        public string Motivo { get; set; }

        public string MedicoNombre { get; set; }
        public string Estado { get; set; }
        public string PacienteNombre { get; set; }
    }
}