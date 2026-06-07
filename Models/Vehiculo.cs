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
    }
}