namespace SimuladorTrafico.Models
{
    public class EstadoSimulacion
    {
        public List<Vehiculo> Vehiculos { get; set; } = new();
        public List<Semaforo> Semaforos { get; set; } = new();

        public bool EnEjecucion { get; set; } = false;
        public int Tick { get; set; } = 0;

        // estadísticas simples
        public int CarrosEsperando { get; set; } = 0;
        public int CarrosPasados { get; set; } = 0;
    }
}