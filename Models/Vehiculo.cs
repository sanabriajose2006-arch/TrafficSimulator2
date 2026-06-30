namespace SimuladorTrafico.Models
{
    public class Vehiculo
    {
        public int Id { get; set; }
        public double X { get; set; }
        public double Y { get; set; }

        // "norte", "sur", "este", "oeste"
        public string Direccion { get; set; } = "este";

        // velocidad en píxeles por tick
        public double Velocidad { get; set; } = 2;

        // "esperando" o "avanzando"
        public string Estado { get; set; } = "avanzando";

        // color visual del carro (rojo, azul, verde, amarillo)
        public string Color { get; set; } = "azul";

        // cuántos ticks lleva este carro esperando en rojo
        public int TicksEsperando { get; set; } = 0;

        // ── NUEVO: tipo de vehículo, cambia tamaño y velocidad ────────
        // "auto", "camion", "moto"
        public string Tipo { get; set; } = "auto";

        // ── NUEVO: a qué cruce vertical pertenece (1 o 2) ─────────────
        // solo aplica a vehículos que van norte/sur
        public int CruceVertical { get; set; } = 1;
    }
}