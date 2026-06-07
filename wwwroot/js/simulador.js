var W = 600, H = 600, CX = 300, CY = 300;
var intervalo = null;
var msTickActual = 500;

var canvas = document.getElementById('canvas');
var ctx = canvas.getContext('2d');

function dibujar(estado) {
    ctx.clearRect(0, 0, W, H);
    dibujarCalles();
    dibujarSemaforos(estado.semaforos);
    dibujarVehiculos(estado.vehiculos);
}

function dibujarCalles() {
    ctx.fillStyle = '#555';
    ctx.fillRect(0, CY - 30, W, 60);
    ctx.fillRect(CX - 30, 0, 60, H);

    ctx.setLineDash([20, 20]);
    ctx.strokeStyle = 'white';
    ctx.lineWidth = 2;
    ctx.beginPath(); ctx.moveTo(0, CY); ctx.lineTo(W, CY); ctx.stroke();
    ctx.beginPath(); ctx.moveTo(CX, 0); ctx.lineTo(CX, H); ctx.stroke();
    ctx.setLineDash([]);

    ctx.fillStyle = '#666';
    ctx.fillRect(CX - 30, CY - 30, 60, 60);

    ctx.strokeStyle = 'white';
    ctx.lineWidth = 3;
    ctx.beginPath(); ctx.moveTo(CX - 55, CY - 30); ctx.lineTo(CX - 55, CY + 30); ctx.stroke();
    ctx.beginPath(); ctx.moveTo(CX + 55, CY - 30); ctx.lineTo(CX + 55, CY + 30); ctx.stroke();
    ctx.beginPath(); ctx.moveTo(CX - 30, CY - 55); ctx.lineTo(CX + 30, CY - 55); ctx.stroke();
    ctx.beginPath(); ctx.moveTo(CX - 30, CY + 55); ctx.lineTo(CX + 30, CY + 55); ctx.stroke();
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

    for (var i = 0; i < vehiculos.length; i++) {
        var v = vehiculos[i];
        ctx.save();
        ctx.translate(v.x, v.y);
        ctx.rotate(angulos[v.direccion] || 0);

        if (v.estado === 'esperando') {
            ctx.shadowColor = 'rgba(255,0,0,0.4)';
            ctx.shadowBlur = 8;
        }

        ctx.fillStyle = colores[v.color] || '#3498db';
        ctx.fillRect(-14, -8, 28, 16);

        ctx.fillStyle = 'rgba(200,230,255,0.7)';
        ctx.fillRect(2, -6, 10, 12);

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