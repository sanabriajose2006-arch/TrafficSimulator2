namespace SimuladorTrafico.Models
{
    public class Semaforo
    {
        public int Id { get; set; }
        public double X { get; set; }
        public double Y { get; set; }

        // "rojo", "verde", "amarillo"
        public string Estado { get; set; } = "rojo";

        // eje que controla: "horizontal" o "vertical"
        public string Eje { get; set; } = "horizontal";

        // ticks restantes antes de cambiar
        public int TicksRestantes { get; set; } = 30;

        // duración de cada fase en ticks
        public int DuracionVerde { get; set; } = 30;
        public int DuracionAmarillo { get; set; } = 8;
        public int DuracionRojo { get; set; } = 30;

        // ── NUEVO: a qué cruce pertenece (1 o 2) ──────────────────────
        // permite tener varios semáforos horizontales sin que se confundan
        public int CruceId { get; set; } = 1;
    }
}