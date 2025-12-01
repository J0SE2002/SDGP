namespace SDGP.Models.ViewModels
{
    public class MedicoViewModel
    {
        public int MedicoID { get; set; }
        public string Nombre { get; set; }
        public string Apellido { get; set; }
        public string NombreCompleto => $"{Nombre} {Apellido}";
        public string Telefono { get; set; }
        public string Especialidad { get; set; }
        public bool Activo { get; set; }
        public string Email { get; set; }
    }
}