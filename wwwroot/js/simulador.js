// ── NUEVO: canvas más ancho para los dos cruces ───────────────────────
var W = 900, H = 600, CX1 = 300, CX2 = 580, CY = 300;
var intervalo = null;
var msTickActual = 500;

var canvas = document.getElementById('canvas');
var ctx = canvas.getContext('2d');

// ── NUEVO: canvas de la gráfica comparativa ───────────────────────────
var canvasGrafica = document.getElementById('canvasGrafica');
var ctxGrafica = canvasGrafica.getContext('2d');

function dibujar(estado) {
    ctx.clearRect(0, 0, W, H);
    dibujarCalles();
    dibujarSemaforos(estado.semaforos);
    dibujarVehiculos(estado.vehiculos);
}

function dibujarCalles() {
    ctx.fillStyle = '#555';
    // avenida horizontal completa, atraviesa todo el canvas
    ctx.fillRect(0, CY - 30, W, 60);
    // calles verticales en AMBOS cruces
    ctx.fillRect(CX1 - 30, 0, 60, H);
    ctx.fillRect(CX2 - 30, 0, 60, H);

    ctx.setLineDash([20, 20]);
    ctx.strokeStyle = 'white';
    ctx.lineWidth = 2;
    ctx.beginPath(); ctx.moveTo(0, CY); ctx.lineTo(W, CY); ctx.stroke();
    ctx.beginPath(); ctx.moveTo(CX1, 0); ctx.lineTo(CX1, H); ctx.stroke();
    ctx.beginPath(); ctx.moveTo(CX2, 0); ctx.lineTo(CX2, H); ctx.stroke();
    ctx.setLineDash([]);

    // ── ambos cruces ahora son intersecciones completas ───────────────
    dibujarCruce(CX1, true);
    dibujarCruce(CX2, true);
}

function dibujarCruce(cx, conVertical) {
    ctx.fillStyle = '#666';
    ctx.fillRect(cx - 30, CY - 30, 60, 60);

    ctx.strokeStyle = 'white';
    ctx.lineWidth = 3;
    // líneas de parada horizontales (izquierda/derecha del cruce)
    ctx.beginPath(); ctx.moveTo(cx - 55, CY - 30); ctx.lineTo(cx - 55, CY + 30); ctx.stroke();
    ctx.beginPath(); ctx.moveTo(cx + 55, CY - 30); ctx.lineTo(cx + 55, CY + 30); ctx.stroke();

    if (conVertical) {
        // líneas de parada verticales (arriba/abajo del cruce)
        ctx.beginPath(); ctx.moveTo(cx - 30, CY - 55); ctx.lineTo(cx + 30, CY - 55); ctx.stroke();
        ctx.beginPath(); ctx.moveTo(cx - 30, CY + 55); ctx.lineTo(cx + 30, CY + 55); ctx.stroke();
    }
}

function dibujarSemaforos(semaforos) {
    for (var i = 0; i < semaforos.length; i++) {
        var s = semaforos[i];
        ctx.fillStyle = '#222';
        ctx.fillRect(s.x - 10, s.y - 26, 20, 54);
        ctx.strokeStyle = '#000';
        ctx.lineWidth = 1;
        ctx.strokeRect(s.x - 10, s.y - 26, 20, 54);

        var apagado = '#333';
        dibujarLuz(s.x, s.y - 14, s.estado === 'rojo' ? '#ff3333' : apagado);
        dibujarLuz(s.x, s.y, s.estado === 'amarillo' ? '#ffdd00' : apagado);
        dibujarLuz(s.x, s.y + 14, s.estado === 'verde' ? '#33ff33' : apagado);
    }
}

function dibujarLuz(x, y, color) {
    ctx.beginPath();
    ctx.arc(x, y, 7, 0, Math.PI * 2);
    ctx.fillStyle = color;
    ctx.fill();
}

function dibujarVehiculos(vehiculos) {
    var colores = { rojo: '#e74c3c', azul: '#3498db', verde: '#2ecc71', naranja: '#e67e22', morado: '#9b59b6' };
    var angulos = { este: 0, sur: 1.5708, oeste: 3.1416, norte: -1.5708 };

    // ── NUEVO: dimensiones según tipo de vehículo ─────────────────────
    var tamanos = {
        auto: { largo: 28, ancho: 16 },
        moto: { largo: 18, ancho: 9 },
        camion: { largo: 38, ancho: 20 }
    };

    for (var i = 0; i < vehiculos.length; i++) {
        var v = vehiculos[i];
        var tam = tamanos[v.tipo] || tamanos.auto;

        ctx.save();
        ctx.translate(v.x, v.y);
        ctx.rotate(angulos[v.direccion] || 0);

        if (v.estado === 'esperando') {
            ctx.shadowColor = 'rgba(255,0,0,0.4)';
            ctx.shadowBlur = 8;
        }

        ctx.fillStyle = colores[v.color] || '#3498db';
        ctx.fillRect(-tam.largo / 2, -tam.ancho / 2, tam.largo, tam.ancho);

        // parabrisas, proporcional al tamaño del vehículo
        ctx.fillStyle = 'rgba(200,230,255,0.7)';
        ctx.fillRect(tam.largo / 2 - tam.largo * 0.4, -tam.ancho / 2 + 2,
                      tam.largo * 0.35, tam.ancho - 4);

        ctx.restore();
    }
}

function tick() {
    fetch('/Trafico/Tick', { method: 'POST' })
        .then(function (r) { return r.json(); })
        .then(function (estado) {
            dibujar(estado);
            actualizarStats(estado);
        });
}

function actualizarStats(e) {
    document.getElementById('statTick').textContent = e.tick;
    document.getElementById('statCarros').textContent = e.vehiculos.length;
    document.getElementById('statEsperando').textContent = e.carrosEsperando;
    document.getElementById('statPasados').textContent = e.carrosPasados;

    // ── NUEVO: estadísticas de tiempo de espera ──────────────────────
    document.getElementById('statEsperaPromedio').textContent = e.tiempoEsperaPromedio.toFixed(1);
    document.getElementById('statEsperaNormal').textContent = e.promedioEsperaNormal.toFixed(1);
    document.getElementById('statEsperaInteligente').textContent = e.promedioEsperaInteligente.toFixed(1);

    dibujarGrafica(e.promedioEsperaNormal, e.promedioEsperaInteligente);
}

// ── NUEVO: dibuja dos barras comparando el tiempo de espera ───────────
function dibujarGrafica(valorNormal, valorInteligente) {
    var w = canvasGrafica.width, h = canvasGrafica.height;
    ctxGrafica.clearRect(0, 0, w, h);

    var maxValor = Math.max(valorNormal, valorInteligente, 1); // evita división por 0
    var altoDisponible = h - 40; // deja espacio para etiquetas abajo
    var anchoBarra = 60;

    var alturaNormal = (valorNormal / maxValor) * altoDisponible;
    var alturaInteligente = (valorInteligente / maxValor) * altoDisponible;

    // barra normal (roja-naranja)
    var xNormal = 30;
    ctxGrafica.fillStyle = '#e67e22';
    ctxGrafica.fillRect(xNormal, h - 30 - alturaNormal, anchoBarra, alturaNormal);

    // barra inteligente (verde)
    var xInteligente = 130;
    ctxGrafica.fillStyle = '#2ecc71';
    ctxGrafica.fillRect(xInteligente, h - 30 - alturaInteligente, anchoBarra, alturaInteligente);

    // valores numéricos arriba de cada barra
    ctxGrafica.fillStyle = '#000';
    ctxGrafica.font = '12px sans-serif';
    ctxGrafica.textAlign = 'center';
    ctxGrafica.fillText(valorNormal.toFixed(1), xNormal + anchoBarra / 2, h - 35 - alturaNormal);
    ctxGrafica.fillText(valorInteligente.toFixed(1), xInteligente + anchoBarra / 2, h - 35 - alturaInteligente);

    // etiquetas abajo
    ctxGrafica.fillText('Normal', xNormal + anchoBarra / 2, h - 12);
    ctxGrafica.fillText('Inteligente', xInteligente + anchoBarra / 2, h - 12);

    // línea base
    ctxGrafica.strokeStyle = '#999';
    ctxGrafica.beginPath();
    ctxGrafica.moveTo(10, h - 30);
    ctxGrafica.lineTo(w - 10, h - 30);
    ctxGrafica.stroke();
}

function iniciar() {
    fetch('/Trafico/Iniciar', { method: 'POST' }).then(function () {
        intervalo = setInterval(tick, msTickActual);
        document.getElementById('btnIniciar').disabled = true;
        document.getElementById('btnPausar').disabled = false;
        document.getElementById('btnReiniciar').disabled = false;
        document.getElementById('btnReanudar').style.display = 'none';
        document.getElementById('btnPausar').style.display = '';
    });
}

function pausar() {
    fetch('/Trafico/Pausar', { method: 'POST' }).then(function () {
        clearInterval(intervalo);
        document.getElementById('btnPausar').style.display = 'none';
        document.getElementById('btnReanudar').style.display = '';
    });
}

function reanudar() {
    fetch('/Trafico/Reanudar', { method: 'POST' }).then(function () {
        intervalo = setInterval(tick, msTickActual);
        document.getElementById('btnReanudar').style.display = 'none';
        document.getElementById('btnPausar').style.display = '';
    });
}

function reiniciar() {
    clearInterval(intervalo);
    fetch('/Trafico/Reiniciar', { method: 'POST' }).then(function () {
        intervalo = setInterval(tick, msTickActual);
        document.getElementById('btnPausar').style.display = '';
        document.getElementById('btnReanudar').style.display = 'none';
    });
}

function cambiarVelocidad(val) {
    msTickActual = parseInt(val);
    document.getElementById('lblVelocidad').textContent = val + ' ms / tick';
    if (intervalo) {
        clearInterval(intervalo);
        intervalo = setInterval(tick, msTickActual);
    }
}

// ── NUEVO: cambiar entre modo normal e inteligente ───────────────────
function cambiarModo(modo) {
    fetch('/Trafico/CambiarModo?modo=' + modo, { method: 'POST' }).then(function () {
        document.getElementById('lblModoActivo').textContent = 'Modo activo: ' + modo;

        var btnNormal = document.getElementById('btnModoNormal');
        var btnInteligente = document.getElementById('btnModoInteligente');

        if (modo === 'normal') {
            btnNormal.classList.add('active');
            btnInteligente.classList.remove('active');
        } else {
            btnInteligente.classList.add('active');
            btnNormal.classList.remove('active');
        }
    });
}