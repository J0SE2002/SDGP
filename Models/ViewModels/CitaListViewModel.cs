namespace SDGP.Models.ViewModels
{
    public class CitaListViewModel
    {
        public int CitaID { get; set; }
        public DateTime FechaCita { get; set; }
        public string Estado { get; set; }
        public string Motivo { get; set; }
        public DateTime FechaSolicitud { get; set; }
        public string PacienteNombre { get; set; }
        public string PacienteTelefono { get; set; }
        public int PacienteID { get; set; }
        public string MedicoNombre { get; set; }
        public string Especialidad { get; set; }

        public string FechaCitaFormateada => FechaCita.ToString("dd/MM/yyyy HH:mm");
        public string EstadoColor => Estado switch
        {
            "Pendiente" => "warning",
            "Confirmada" => "info",
            "Completada" => "success",
            "Cancelada" => "danger",
            _ => "secondary"
        };
    }
}