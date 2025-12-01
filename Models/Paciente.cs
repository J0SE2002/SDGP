using System.ComponentModel.DataAnnotations;

namespace SDGP.Models
{
    public class Paciente
    {
        public int PacienteID { get; set; }
        public int UsuarioID { get; set; }

        [Required]
        public string Nombre { get; set; }

        [Required]
        public string Apellido { get; set; }

        [Required]
        public DateTime FechaNacimiento { get; set; }

        public string Telefono { get; set; }
        public string Direccion { get; set; }
        public DateTime FechaRegistro { get; set; } = DateTime.Now;

        // Propiedad calculada
        public int Edad => DateTime.Now.Year - FechaNacimiento.Year;

        // Para las relaciones (opcional, pero útil)
        public Usuario Usuario { get; set; }
    }
}