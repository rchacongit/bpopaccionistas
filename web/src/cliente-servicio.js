// W-03: cliente del servicio de retención (contrato OpenAPI 0.2.0). Usa fetch nativo; sin llave de API.
// Los montos viajan como texto decimal y nunca se convierten a Number.
const XLSX = 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet';

async function leerProblema(respuesta) {
  try {
    const p = await respuesta.json();
    return { codigo: p.codigo || 'TEC-002', motivo: p.motivo || 'Error del servicio', status: respuesta.status, problema: p };
  } catch {
    return { codigo: 'TEC-002', motivo: 'Respuesta no válida del servicio', status: respuesta.status };
  }
}

export function crearCliente({ urlBase, fetchImpl = globalThis.fetch, tiempoEsperaMs = 15000 }) {
  const base = `${urlBase}/api/v1`;

  async function llamar(ruta, opciones = {}) {
    const control = new AbortController();
    const temporizador = setTimeout(() => control.abort(), tiempoEsperaMs);
    try {
      return await fetchImpl(`${base}${ruta}`, { ...opciones, signal: control.signal });
    } finally {
      clearTimeout(temporizador);
    }
  }

  return {
    async salud() {
      try {
        const r = await llamar('/salud');
        return r.status === 200;
      } catch {
        return false;
      }
    },

    // Devuelve { tipo: 'ok' | 'rechazo' | 'tecnico', ... }. Nunca lanza.
    async calcular(solicitud) {
      let respuesta;
      try {
        respuesta = await llamar('/calculos', {
          method: 'POST',
          headers: { 'content-type': 'application/json' },
          body: JSON.stringify(solicitud),
        });
      } catch {
        return { tipo: 'tecnico', codigo: 'TEC-001', motivo: 'El servicio no respondió a tiempo' };
      }
      if (respuesta.status === 200) {
        try {
          return { tipo: 'ok', resultado: await respuesta.json() };
        } catch {
          return { tipo: 'tecnico', codigo: 'TEC-002', motivo: 'Respuesta no válida del servicio' };
        }
      }
      const p = await leerProblema(respuesta);
      if (respuesta.status === 422 || respuesta.status === 400) {
        return { tipo: 'rechazo', codigo: p.codigo, motivo: p.motivo };
      }
      return { tipo: 'tecnico', codigo: p.codigo, motivo: p.motivo };
    },

    async plantilla() {
      const r = await llamar('/archivos/plantilla');
      return { status: r.status, tipo: r.headers.get('content-type') || XLSX, cuerpo: Buffer.from(await r.arrayBuffer()) };
    },

    // Reenvía el multipart tal cual llegó; el archivo no se guarda (RNF-04 de la HU-02).
    async lecturas(cuerpo, contentType) {
      const r = await llamar('/archivos/lecturas', { method: 'POST', headers: { 'content-type': contentType }, body: cuerpo });
      return { status: r.status, json: await r.json().catch(() => ({ codigo: 'TEC-002', motivo: 'Respuesta no válida del servicio' })) };
    },

    async generarXlsx(ruta, cuerpoJson) {
      const r = await llamar(`/archivos/${ruta}`, {
        method: 'POST',
        headers: { 'content-type': 'application/json' },
        body: JSON.stringify(cuerpoJson),
      });
      if (r.status === 200) {
        return { status: 200, tipo: XLSX, disposicion: r.headers.get('content-disposition'), cuerpo: Buffer.from(await r.arrayBuffer()) };
      }
      return { status: r.status, ...(await leerProblema(r)) };
    },
  };
}
