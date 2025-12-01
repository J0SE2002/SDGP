namespace SDGP.Models.ViewModels
{
    public class DashboardViewModel
    {
        public string UserEmail { get; set; }
        public string UserRol { get; set; }
        public int TotalCitasHoy { get; set; }
        public int CitasPendientes { get; set; }
        public int TotalPacientes { get; set; }
    }
}