using Microsoft.AspNetCore.Mvc;
using SimuladorTrafico.Services;

namespace SimuladorTrafico.Controllers
{
    public class TraficoController : Controller
    {
        private readonly TraficoService _servicio;

        public TraficoController(TraficoService servicio)
        {
            _servicio = servicio;
        }

        // GET /Trafico  → carga la página con el canvas
        public IActionResult Index()
        {
            return View();
        }

        // POST /Trafico/Tick  → avanza la simulación y devuelve el estado en JSON
        [HttpPost]
        public IActionResult Tick()
        {
            var estado = _servicio.Avanzar();
            return Json(estado);
        }

        // POST /Trafico/Iniciar
        [HttpPost]
        public IActionResult Iniciar()
        {
            _servicio.Iniciar();
            return Json(new { ok = true });
        }

        // POST /Trafico/Pausar
        [HttpPost]
        public IActionResult Pausar()
        {
            _servicio.Pausar();
            return Json(new { ok = true });
        }

        // POST /Trafico/Reanudar
        [HttpPost]
        public IActionResult Reanudar()
        {
            _servicio.Reanudar();
            return Json(new { ok = true });
        }

        // POST /Trafico/Reiniciar
        [HttpPost]
        public IActionResult Reiniciar()
        {
            _servicio.Reiniciar();
            return Json(new { ok = true });
        }

        // ── NUEVO: POST /Trafico/CambiarModo?modo=inteligente ──────────
        [HttpPost]
        public IActionResult CambiarModo(string modo)
        {
            _servicio.CambiarModo(modo);
            return Json(new { ok = true, modo });
        }
    }
}