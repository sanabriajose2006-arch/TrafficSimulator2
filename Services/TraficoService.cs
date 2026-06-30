using SimuladorTrafico.Models;

namespace SimuladorTrafico.Services
{
    public class TraficoService
    {
        private EstadoSimulacion _estado = new();
        private int _nextId = 1;
        private readonly Random _rng = new();

        // ── NUEVO: canvas más ancho para que quepan los dos cruces ───
        private const double CanvasW = 900;
        private const double CanvasH = 600;

        // posiciones de los dos cruces en el eje horizontal
        private const double Cruce1X = 300;
        private const double Cruce2X = 580;
        private const double CentroY = 300;

        private const double ZonaInterseccion = 60; // radio de la zona del cruce

        // límites para el ajuste inteligente de semáforos
        private const int DuracionVerdeMin = 15;
        private const int DuracionVerdeMax = 60;

        private const int MaxCarrosSimultaneos = 25;

        // ── INICIALIZAR ──────────────────────────────────────────────
        public void Iniciar()
        {
            var modoPrevio = _estado.Modo;

            _estado = new EstadoSimulacion { EnEjecucion = true, Modo = modoPrevio };
            _nextId = 1;

            // ── Cruce 1: semáforo horizontal + semáforo vertical ──────
            _estado.Semaforos.Add(new Semaforo
            {
                Id = 1,
                X = Cruce1X + 10,
                Y = CentroY - 70,
                Eje = "horizontal",
                Estado = "verde",
                TicksRestantes = 30,
                CruceId = 1
            });
            _estado.Semaforos.Add(new Semaforo
            {
                Id = 2,
                X = Cruce1X + 10,
                Y = CentroY + 50,
                Eje = "vertical",
                Estado = "rojo",
                TicksRestantes = 38,
                CruceId = 1
            });

            // ── Cruce 2: ahora SÍ con calle vertical, igual que el cruce 1 ─
            // desplazado en el tiempo para que no cambien sincronizados
            // por accidente -- así se nota la diferencia entre modo
            // normal (descoordinado) y modo inteligente (coordinado)
            _estado.Semaforos.Add(new Semaforo
            {
                Id = 3,
                X = Cruce2X + 10,
                Y = CentroY - 70,
                Eje = "horizontal",
                Estado = "rojo",
                TicksRestantes = 18,
                CruceId = 2
            });
            _estado.Semaforos.Add(new Semaforo
            {
                Id = 4,
                X = Cruce2X + 10,
                Y = CentroY + 50,
                Eje = "vertical",
                Estado = "verde",
                TicksRestantes = 22,
                CruceId = 2
            });

            // carros iniciales
            for (int i = 0; i < 10; i++)
                AgregarVehiculoAleatorio();
        }

        public void Pausar() => _estado.EnEjecucion = false;
        public void Reanudar() => _estado.EnEjecucion = true;

        public void Reiniciar() => Iniciar();

        public void CambiarModo(string modo)
        {
            if (modo != "normal" && modo != "inteligente") return;
            _estado.Modo = modo;
        }

        public EstadoSimulacion ObtenerEstado() => _estado;

        // ── TICK PRINCIPAL ───────────────────────────────────────────
        public EstadoSimulacion Avanzar()
        {
            if (!_estado.EnEjecucion) return _estado;

            _estado.Tick++;

            if (_estado.Modo == "inteligente")
                AjustarSemaforosInteligente();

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

        // modo inteligente: ajusta cada semáforo según los carros que
        // esperan en SU PROPIO cruce (cada cruce es independiente)
        private void AjustarSemaforosInteligente()
        {
            foreach (var s in _estado.Semaforos)
            {
                if (s.Estado != "rojo" || s.TicksRestantes != 1) continue;

                int carrosEsperando = ContarCarrosEsperandoEnSemaforo(s);

                int nuevaDuracion = 15 + (carrosEsperando * 3);
                nuevaDuracion = Math.Clamp(nuevaDuracion, DuracionVerdeMin, DuracionVerdeMax);

                s.DuracionVerde = nuevaDuracion;
            }
        }

        // cuenta carros esperando que están afectados específicamente
        // por ESTE semáforo (mismo eje + mismo cruce más cercano)
        private int ContarCarrosEsperandoEnSemaforo(Semaforo s)
        {
            return _estado.Vehiculos.Count(v =>
                v.Estado == "esperando" &&
                ObtenerSemaforoQueAfecta(v) == s);
        }

        // ── VEHÍCULOS ────────────────────────────────────────────────
        private void MoverVehiculos()
        {
            foreach (var v in _estado.Vehiculos)
            {
                if (DebeEsperar(v))
                {
                    v.Estado = "esperando";
                    v.TicksEsperando++;
                    continue;
                }

                if (v.Estado == "esperando" && v.TicksEsperando > 0)
                {
                    RegistrarTiempoEspera(v.TicksEsperando);
                    v.TicksEsperando = 0;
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

        private void RegistrarTiempoEspera(int ticksEsperando)
        {
            if (_estado.Modo == "inteligente")
            {
                _estado.TiempoEsperaAcumInteligente += ticksEsperando;
                _estado.CarrosContadosInteligente++;
            }
            else
            {
                _estado.TiempoEsperaAcumNormal += ticksEsperando;
                _estado.CarrosContadosNormal++;
            }
        }

        // ── NUEVO: determina cuál semáforo controla a este vehículo ───
        // según su dirección y su posición actual en el mapa.
        // los carros este/oeste pueden ser afectados por el cruce 1 o el
        // cruce 2, dependiendo de cuál tengan más cerca en su camino.
        private Semaforo? ObtenerSemaforoQueAfecta(Vehiculo v)
        {
            bool enEjeHorizontal = v.Direccion == "este" || v.Direccion == "oeste";

            if (!enEjeHorizontal)
            {
                // norte/sur: usa el semáforo vertical de SU cruce asignado
                return _estado.Semaforos.FirstOrDefault(s =>
                    s.Eje == "vertical" && s.CruceId == v.CruceVertical);
            }

            // este/oeste: elegir el cruce más cercano que todavía no ha pasado
            if (v.Direccion == "este")
            {
                // si todavía no llegó al cruce 1, ese es su semáforo
                if (v.X < Cruce1X + ZonaInterseccion)
                    return _estado.Semaforos.FirstOrDefault(s => s.Eje == "horizontal" && s.CruceId == 1);

                // si ya pasó el cruce 1 pero no el cruce 2
                if (v.X < Cruce2X + ZonaInterseccion)
                    return _estado.Semaforos.FirstOrDefault(s => s.Eje == "horizontal" && s.CruceId == 2);

                return null; // ya pasó ambos cruces
            }
            else // oeste: viene de la derecha, pasa primero por el cruce 2
            {
                if (v.X > Cruce2X - ZonaInterseccion)
                    return _estado.Semaforos.FirstOrDefault(s => s.Eje == "horizontal" && s.CruceId == 2);

                if (v.X > Cruce1X - ZonaInterseccion)
                    return _estado.Semaforos.FirstOrDefault(s => s.Eje == "horizontal" && s.CruceId == 1);

                return null;
            }
        }

        private bool DebeEsperar(Vehiculo v)
        {
            var semaforo = ObtenerSemaforoQueAfecta(v);
            if (semaforo == null) return false;
            if (semaforo.Estado == "verde") return false;

            bool enEjeHorizontal = v.Direccion == "este" || v.Direccion == "oeste";

            double dist = enEjeHorizontal
                ? Math.Abs(v.X - semaforo.X)
                : Math.Abs(v.Y - semaforo.Y);

            bool vieneHacia = enEjeHorizontal
                ? (v.Direccion == "este" && v.X < semaforo.X)
                  || (v.Direccion == "oeste" && v.X > semaforo.X)
                : (v.Direccion == "sur" && v.Y < semaforo.Y)
                  || (v.Direccion == "norte" && v.Y > semaforo.Y);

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
            if (_estado.Vehiculos.Count < 5 ||
                (_estado.Tick % 25 == 0 && _estado.Vehiculos.Count < MaxCarrosSimultaneos))
                AgregarVehiculoAleatorio();
        }

        private void AgregarVehiculoAleatorio()
        {
            var direcciones = new[] { "este", "oeste", "norte", "sur" };
            var colores = new[] { "rojo", "azul", "verde", "naranja", "morado" };
            var dir = direcciones[_rng.Next(direcciones.Length)];

            string tipo = ElegirTipoAleatorio();
            double velocidad = VelocidadSegunTipo(tipo);

            // si el carro va norte/sur, elegimos a qué cruce vertical pertenece
            int cruceVertical = _rng.Next(2) == 0 ? 1 : 2;
            double cruceX = cruceVertical == 1 ? Cruce1X : Cruce2X;

            var v = new Vehiculo
            {
                Id = _nextId++,
                Direccion = dir,
                Velocidad = velocidad,
                Color = colores[_rng.Next(colores.Length)],
                Tipo = tipo,
                CruceVertical = cruceVertical
            };

            double offset = _rng.Next(-20, 21);
            switch (dir)
            {
                // los carros este/oeste recorren todo el canvas más ancho
                case "este": v.X = -20; v.Y = CentroY - 15 + offset; break;
                case "oeste": v.X = CanvasW + 20; v.Y = CentroY + 15 + offset; break;

                // los carros norte/sur aparecen en el cruce que les tocó
                case "sur": v.X = cruceX + 15 + offset; v.Y = -20; break;
                case "norte": v.X = cruceX - 15 + offset; v.Y = CanvasH + 20; break;
            }

            _estado.Vehiculos.Add(v);
        }

        private string ElegirTipoAleatorio()
        {
            int n = _rng.Next(100);
            if (n < 60) return "auto";
            if (n < 85) return "moto";
            return "camion";
        }

        private double VelocidadSegunTipo(string tipo)
        {
            return tipo switch
            {
                "moto" => 2.5 + _rng.NextDouble() * 1.5,
                "camion" => 1.0 + _rng.NextDouble() * 0.8,
                _ => 1.5 + _rng.NextDouble() * 1.5
            };
        }

        private void ActualizarEstadisticas()
        {
            _estado.CarrosEsperando = _estado.Vehiculos.Count(v => v.Estado == "esperando");
            _estado.CarrosPasados = _estado.Tick / 10;

            _estado.TiempoEsperaPromedio = _estado.Modo == "inteligente"
                ? _estado.PromedioEsperaInteligente
                : _estado.PromedioEsperaNormal;
        }
    }
}