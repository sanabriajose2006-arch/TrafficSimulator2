using SimuladorTrafico.Models;

namespace SimuladorTrafico.Services
{
    public class TraficoService
    {
        private EstadoSimulacion _estado = new();
        private int _nextId = 1;
        private readonly Random _rng = new();

        // dimensiones del canvas (deben coincidir con el JS)
        private const double CanvasW = 600;
        private const double CanvasH = 600;
        private const double CentroX = 300;
        private const double CentroY = 300;
        private const double ZonaInterseccion = 60; // radio de la zona del cruce

        // ── INICIALIZAR ──────────────────────────────────────────────
        public void Iniciar()
        {
            _estado = new EstadoSimulacion { EnEjecucion = true };
            _nextId = 1;

            // dos semáforos: uno controla horizontal, otro vertical
            _estado.Semaforos.Add(new Semaforo
            {
                Id = 1,
                X = CentroX + 10,
                Y = CentroY - 70,
                Eje = "horizontal",
                Estado = "verde",
                TicksRestantes = 30
            });
            _estado.Semaforos.Add(new Semaforo
            {
                Id = 2,
                X = CentroX + 10,
                Y = CentroY + 50,
                Eje = "vertical",
                Estado = "rojo",
                TicksRestantes = 38   // desplazado para que no coincidan
            });

            // carros iniciales
            for (int i = 0; i < 6; i++)
                AgregarVehiculoAleatorio();
        }

        public void Pausar() => _estado.EnEjecucion = false;
        public void Reanudar() => _estado.EnEjecucion = true;

        public void Reiniciar() => Iniciar();

        public EstadoSimulacion ObtenerEstado() => _estado;

        // ── TICK PRINCIPAL ───────────────────────────────────────────
        public EstadoSimulacion Avanzar()
        {
            if (!_estado.EnEjecucion) return _estado;

            _estado.Tick++;

            AvanzarSemaforos();
            MoverVehiculos();
            EliminarFueraDeCanvas();
            GenerarVehiculoSiToca();
            ActualizarEstadisticas();

            return _estado;
        }

        // ── SEMÁFOROS ────────────────────────────────────────────────
        private void AvanzarSemaforos()
        {
            foreach (var s in _estado.Semaforos)
            {
                s.TicksRestantes--;
                if (s.TicksRestantes > 0) continue;

                s.Estado = s.Estado switch
                {
                    "verde" => "amarillo",
                    "amarillo" => "rojo",
                    "rojo" => "verde",
                    _ => "rojo"
                };
                s.TicksRestantes = s.Estado switch
                {
                    "verde" => s.DuracionVerde,
                    "amarillo" => s.DuracionAmarillo,
                    "rojo" => s.DuracionRojo,
                    _ => 30
                };
            }
        }

        // ── VEHÍCULOS ────────────────────────────────────────────────
        private void MoverVehiculos()
        {
            foreach (var v in _estado.Vehiculos)
            {
                if (DebeEsperar(v))
                {
                    v.Estado = "esperando";
                    continue;
                }

                v.Estado = "avanzando";
                switch (v.Direccion)
                {
                    case "este": v.X += v.Velocidad; break;
                    case "oeste": v.X -= v.Velocidad; break;
                    case "sur": v.Y += v.Velocidad; break;
                    case "norte": v.Y -= v.Velocidad; break;
                }
            }
        }

        private bool DebeEsperar(Vehiculo v)
        {
            // solo frena si se acerca a la intersección
            bool enEjeHorizontal = v.Direccion == "este" || v.Direccion == "oeste";
            bool enEjeVertical = v.Direccion == "norte" || v.Direccion == "sur";

            // semáforo que afecta a este vehículo
            var semaforo = _estado.Semaforos.FirstOrDefault(s =>
                (enEjeHorizontal && s.Eje == "horizontal") ||
                (enEjeVertical && s.Eje == "vertical"));

            if (semaforo == null) return false;
            if (semaforo.Estado == "verde") return false;

            // distancia al borde de la intersección
            double dist = enEjeHorizontal
                ? Math.Abs(v.X - CentroX)
                : Math.Abs(v.Y - CentroY);

            // frena cuando está entre 55 y 80 px del centro y viene hacia él
            bool vieneHacia = enEjeHorizontal
                ? (v.Direccion == "este" && v.X < CentroX)
                  || (v.Direccion == "oeste" && v.X > CentroX)
                : (v.Direccion == "sur" && v.Y < CentroY)
                  || (v.Direccion == "norte" && v.Y > CentroY);

            return vieneHacia && dist > ZonaInterseccion - 5 && dist < ZonaInterseccion + 30;
        }

        private void EliminarFueraDeCanvas()
        {
            _estado.Vehiculos.RemoveAll(v =>
                v.X < -30 || v.X > CanvasW + 30 ||
                v.Y < -30 || v.Y > CanvasH + 30);
        }

        private void GenerarVehiculoSiToca()
        {
            // aparece uno nuevo cada ~40 ticks o si hay pocos carros
            if (_estado.Vehiculos.Count < 3 || (_estado.Tick % 40 == 0 && _estado.Vehiculos.Count < 12))
                AgregarVehiculoAleatorio();
        }

        private void AgregarVehiculoAleatorio()
        {
            var direcciones = new[] { "este", "oeste", "norte", "sur" };
            var colores = new[] { "rojo", "azul", "verde", "naranja", "morado" };
            var dir = direcciones[_rng.Next(direcciones.Length)];

            var v = new Vehiculo
            {
                Id = _nextId++,
                Direccion = dir,
                Velocidad = 1.5 + _rng.NextDouble() * 1.5,
                Color = colores[_rng.Next(colores.Length)]
            };

            // posición de entrada según dirección, en un carril aleatorio
            double offset = _rng.Next(-20, 21); // variación de carril
            switch (dir)
            {
                case "este": v.X = -20; v.Y = CentroY - 15 + offset; break;
                case "oeste": v.X = CanvasW + 20; v.Y = CentroY + 15 + offset; break;
                case "sur": v.X = CentroX + 15 + offset; v.Y = -20; break;
                case "norte": v.X = CentroX - 15 + offset; v.Y = CanvasH + 20; break;
            }

            _estado.Vehiculos.Add(v);
        }

        private void ActualizarEstadisticas()
        {
            _estado.CarrosEsperando = _estado.Vehiculos.Count(v => v.Estado == "esperando");
            _estado.CarrosPasados = _estado.Tick / 10; // aproximación simple
        }
    }
}