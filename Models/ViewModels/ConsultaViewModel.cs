using System.ComponentModel.DataAnnotations;

namespace SDGP.Models.ViewModels
{
    public class ConsultaViewModel
    {
        public int ConsultaID { get; set; }
        public int CitaID { get; set; }

        [Required(ErrorMessage = "El diagnóstico es requerido")]
        [StringLength(500, ErrorMessage = "El diagnóstico no puede exceder 500 caracteres")]
        public string Diagnostico { get; set; }

        [StringLength(500, ErrorMessage = "El tratamiento no puede exceder 500 caracteres")]
        public string Tratamiento { get; set; }

        [StringLength(1000, ErrorMessage = "Las observaciones no pueden exceder 1000 caracteres")]
        public string Observaciones { get; set; }

        public DateTime FechaConsulta { get; set; }
        public string PacienteNombre { get; set; }
        public DateTime FechaCita { get; set; }
        public string MotivoCita { get; set; }
    }
}