namespace SDGP.Models.ViewModels
{
    public class CitaConsultaViewModel
    {
        public int CitaID { get; set; }
        public DateTime FechaCita { get; set; }
        public string Motivo { get; set; }
        public string PacienteNombre { get; set; }
        public int PacienteID { get; set; }
    }
}