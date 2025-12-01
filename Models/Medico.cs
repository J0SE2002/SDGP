
using System.ComponentModel.DataAnnotations;

namespace SDGP.Models
{
    public class Medico
    {
        public int MedicoID { get; set; }
        public int UsuarioID { get; set; }
        public int EspecialidadID { get; set; }

        [Required]
        public string Nombre { get; set; }

        [Required]
        public string Apellido { get; set; }

        public string Telefono { get; set; }
        public bool Activo { get; set; } = true;
        public DateTime FechaRegistro { get; set; } = DateTime.Now;

        // Propiedades de navegación
        public Usuario Usuario { get; set; }
        public Especialidad Especialidad { get; set; }

        // Propiedad calculada
        public string NombreCompleto => $"{Nombre} {Apellido}";
    }
}