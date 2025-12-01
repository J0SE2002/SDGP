namespace SDGP.Models.ViewModels
{
    public class UsuarioViewModel
    {
        public int UsuarioID { get; set; }
        public string Email { get; set; }
        public string Rol { get; set; }
        public bool Activo { get; set; }
        public DateTime FechaRegistro { get; set; }
        public string NombreCompleto { get; set; }
        public string Especialidad { get; set; }
    }
}