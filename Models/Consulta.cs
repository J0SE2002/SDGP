namespace SDGP.Models
{
    public class Consulta
    {
        public int ConsultaID { get; set; }
        public int CitaID { get; set; }
        public string Diagnostico { get; set; }
        public string Tratamiento { get; set; }
        public string Observaciones { get; set; }
        public DateTime FechaConsulta { get; set; } = DateTime.Now;

        // Propiedad de navegación
        public Cita Cita { get; set; }
    }
}