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

        // ── NUEVO: modo de operación de los semáforos ──────────────
        // "normal"      = tiempos fijos, cada semáforo es independiente
        // "inteligente" = ajusta el verde según cuántos carros esperan
        public string Modo { get; set; } = "normal";

        // ── NUEVO: estadísticas de tiempo de espera ─────────────────
        public double TiempoEsperaPromedio { get; set; } = 0;

        // acumulados separados para poder comparar ambos modos
        public double TiempoEsperaAcumNormal { get; set; } = 0;
        public int CarrosContadosNormal { get; set; } = 0;

        public double TiempoEsperaAcumInteligente { get; set; } = 0;
        public int CarrosContadosInteligente { get; set; } = 0;

        // promedios ya calculados, listos para mostrar/graficar
        public double PromedioEsperaNormal =>
            CarrosContadosNormal > 0 ? TiempoEsperaAcumNormal / CarrosContadosNormal : 0;

        public double PromedioEsperaInteligente =>
            CarrosContadosInteligente > 0 ? TiempoEsperaAcumInteligente / CarrosContadosInteligente : 0;
    }
}