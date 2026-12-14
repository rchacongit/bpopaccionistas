// Configuración por variables de entorno (sección 10 de la ARQ-01). Sin secretos ni valores reales del banco.
export function leerConfig(env = process.env) {
  const entero = (valor, defecto) => {
    const n = Number.parseInt(valor ?? '', 10);
    return Number.isInteger(n) && n > 0 ? n : defecto;
  };
  return {
    urlServicio: (env.RETENCION_API_URL || 'http://127.0.0.1:5080').replace(/\/+$/, ''),
    puerto: entero(env.WEB_PUERTO, 3000),
    concurrencia: entero(env.CORRIDA_CONCURRENCIA, 4),
    // PA-ARQ-03: valores propuestos en el contrato (5 MB), por confirmar con la usuaria.
    tamanoMaximoBytes: entero(env.ARCHIVO_MAXIMO_BYTES, 5 * 1024 * 1024),
    sesionMinutos: entero(env.SESION_MINUTOS, 30),
    tiempoEsperaMs: entero(env.SERVICIO_TIEMPO_ESPERA_MS, 15000),
    // Escucha solo en la propia máquina (SG-01).
    host: '127.0.0.1',
  };
}
