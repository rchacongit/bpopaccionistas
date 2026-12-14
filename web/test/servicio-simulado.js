// Servicio de retención SIMULADO para las pruebas de la aplicación web (no es el servicio .NET).
// Implementa las reglas del contrato 0.2.0 con decimal.js para poder comprobar las cifras de las HU.
import http from 'node:http';
import { randomUUID } from 'node:crypto';
import Decimal from 'decimal.js';

Decimal.set({ precision: 40, toExpNeg: -40, toExpPos: 40 });
const f2 = (d) => (d.decimalPlaces() <= 2 ? d.toFixed(2) : d.toString());

export const PARAMETROS_DEMO = {
  id_distribucion: 'DIV-2026-DEMO', ejercicio: 2026, fecha_corte: '2026-12-01',
  dividendo: { forma: 'DIVIDENDOS_ANIO', valor: '96000000000.00' }, total_acciones: 8000000000, numero_cuotas: 12,
  uvt: '40000', umbral_uvt: 300,
  tarifas: { exento_por_norma: '0', grupo_empresarial: '0', concepto_7_5: '7.5', concepto_10: '10', mayor_300_uvt_10: '10', grupo_aval: '0' },
  trasladable_total: '400000000.00',
};

export const FORMULARIO_DEMO = {
  id_distribucion: 'DIV-2026-DEMO', ejercicio: '2026', fecha_corte: '01/12/2026', forma_dividendo: 'DIVIDENDOS_ANIO',
  dividendos_anio: '96000000000.00', total_acciones: '8000000000', numero_cuotas: '12', uvt: '40000', umbral_uvt: '300',
  tarifas: { exento_por_norma: '0', grupo_empresarial: '0', concepto_7_5: '7,5', concepto_10: '10', mayor_300_uvt_10: '10', grupo_aval: '0' },
  trasladable_total: '400000000,00',
};

// Lectura del archivo de prueba de 8 filas de la HU-02 (sección 11), como la devuelve POST /archivos/lecturas.
export const LECTURA_PRUEBA = {
  version_plantilla: '1', incluye_nombre: false, total_filas: 8, requiere_cuotas_aval: false,
  filas_validas: [
    { fila: 2, identificacion: 'ID-0001', numero_acciones: 15000000, tipo_contribuyente: 'JURIDICA_DOMICILIADA', concepto_retencion: 'CONCEPTO_7_5', trasladable_ya_aplicada: false },
    { fila: 3, identificacion: 'ID-0002', numero_acciones: 24000000, tipo_contribuyente: 'JURIDICA_NO_DOMICILIADA', concepto_retencion: 'CONCEPTO_10', trasladable_ya_aplicada: false },
    { fila: 4, identificacion: 'ID-0003', numero_acciones: 90000000, tipo_contribuyente: 'JURIDICA_DOMICILIADA', concepto_retencion: 'EXENTO_POR_NORMA', trasladable_ya_aplicada: false },
    { fila: 5, identificacion: 'ID-0004', numero_acciones: 36000000, tipo_contribuyente: 'JURIDICA_DOMICILIADA', concepto_retencion: 'GRUPO_EMPRESARIAL', trasladable_ya_aplicada: false },
    { fila: 6, identificacion: 'ID-0005', numero_acciones: 2500000, tipo_contribuyente: 'NATURAL_DOMICILIADA', concepto_retencion: 'MAYOR_300_UVT_10', trasladable_ya_aplicada: false },
    { fila: 7, identificacion: 'ID-0006', numero_acciones: 999900, tipo_contribuyente: 'NATURAL_DOMICILIADA', concepto_retencion: 'MAYOR_300_UVT_10', trasladable_ya_aplicada: false },
    { fila: 9, identificacion: 'ID-0008', numero_acciones: 5000000, tipo_contribuyente: 'NATURAL_NO_DOMICILIADA', concepto_retencion: 'CONCEPTO_10', trasladable_ya_aplicada: false },
  ],
  filas_rechazadas: [
    { fila: 8, identificacion: 'ID-0007', columna: 'concepto_retencion', codigo: 'FIL-006', motivo: 'Contabilidad debe completarlo con RUT o carta' },
  ],
};

const COMBINACIONES = {
  JURIDICA_DOMICILIADA: ['EXENTO_POR_NORMA', 'GRUPO_EMPRESARIAL', 'CONCEPTO_7_5', 'GRUPO_AVAL'],
  JURIDICA_NO_DOMICILIADA: ['CONCEPTO_10'],
  NATURAL_DOMICILIADA: ['MAYOR_300_UVT_10'],
};
const TARIFA = {
  EXENTO_POR_NORMA: 'exento_por_norma', GRUPO_EMPRESARIAL: 'grupo_empresarial', CONCEPTO_7_5: 'concepto_7_5',
  CONCEPTO_10: 'concepto_10', MAYOR_300_UVT_10: 'mayor_300_uvt_10', GRUPO_AVAL: 'grupo_aval',
};

export function calcularSimulado({ id_corrida, distribucion: p, accionista: a }) {
  if (a.tipo_contribuyente === 'NATURAL_NO_DOMICILIADA') return { status: 422, body: { codigo: 'RET-007', motivo: 'Sin regla definida: persona natural no domiciliada (SD-06 de la HU-01)' } };
  if (!COMBINACIONES[a.tipo_contribuyente]?.includes(a.concepto_retencion)) return { status: 422, body: { codigo: 'RET-006', motivo: 'Combinación no válida' } };
  const part = new Decimal(a.numero_acciones).div(p.total_acciones);
  const anio = p.dividendo.forma === 'DIVIDENDOS_ANIO' ? new Decimal(p.dividendo.valor).times(part) : new Decimal(p.dividendo.valor).times(a.numero_acciones).times(12);
  const tarifa = new Decimal(p.tarifas[TARIFA[a.concepto_retencion]]);
  let base = anio; let umbral; let exceso;
  let ret;
  if (a.concepto_retencion === 'MAYOR_300_UVT_10') {
    umbral = new Decimal(p.umbral_uvt).times(p.uvt);
    exceso = Decimal.max(0, anio.minus(umbral));
    base = exceso; ret = exceso.times(tarifa).div(100);
  } else ret = anio.times(tarifa).div(100);
  const tras = a.trasladable_ya_aplicada ? new Decimal(0) : new Decimal(p.trasladable_total).times(part);
  const n = p.numero_cuotas;
  const parte = (v) => { const u = v.div(n); const l = []; let s = new Decimal(0); for (let i = 1; i < n; i += 1) { l.push(u); s = s.plus(u); } l.push(v.minus(s)); return l; };
  const dv = parte(anio); const rt = parte(ret);
  const k = a.concepto_retencion === 'GRUPO_AVAL' ? p.cuotas_trasladable_aval : 1;
  const tr = Array.from({ length: n }, (_, i) => (i < k ? tras.div(k) : new Decimal(0)));
  const cuotas = dv.map((d, i) => ({ numero: i + 1, dividendos: f2(d), retencion: f2(rt[i]), trasladable: f2(tr[i]), neto: f2(d.minus(rt[i]).minus(tr[i])) }));
  const desglose = { base_retencion: f2(base), tarifa_aplicada_porcentaje: tarifa.toString() };
  if (umbral) Object.assign(desglose, { umbral_pesos: f2(umbral), exceso_umbral: f2(exceso) });
  return {
    status: 200,
    body: {
      id_solicitud: randomUUID(), id_corrida, fecha_hora: new Date().toISOString(), estado: 'CALCULADO', datos_sinteticos: true, version_calculo: '0.2.0',
      identificacion: a.identificacion, participacion_porcentaje: part.times(100).toString(),
      anual: { dividendos: f2(anio), retencion: f2(ret), trasladable: f2(tras), neto: f2(anio.minus(ret).minus(tras)) },
      desglose, cuotas, trasladable_aplicada_en_esta_respuesta: !a.trasladable_ya_aplicada && new Decimal(p.trasladable_total).gt(0),
      parametros_usados: p,
      reglas_aplicadas: [
        { regla: 'R17', descripcion: 'Participación = acciones ÷ total de acciones', estado: 'CONFIRMADA' },
        ...(['CONCEPTO_7_5', 'CONCEPTO_10', 'MAYOR_300_UVT_10'].includes(a.concepto_retencion) ? [{ regla: 'R11', descripcion: 'Tarifa del concepto', estado: 'DICHA', supuesto: 'SD-01' }] : []),
        { regla: 'R27', descripcion: 'Neto = dividendos − retención − trasladable', estado: 'CONFIRMADA' },
        { regla: 'R29', descripcion: 'Retención descontada mes a mes', estado: 'CONFIRMADA' },
      ],
    },
  };
}

// Cliente en proceso (sin red) con ganchos para simular fallas.
export function clienteSimulado({ fallar = () => false, salud = true, alLlamar = () => {} } = {}) {
  const llamadas = [];
  return {
    llamadas,
    async salud() { return salud; },
    async calcular(solicitud) {
      llamadas.push(solicitud);
      alLlamar(solicitud);
      if (fallar(solicitud, llamadas.length)) return { tipo: 'tecnico', codigo: 'TEC-001', motivo: 'El servicio no respondió a tiempo' };
      const r = calcularSimulado(solicitud);
      return r.status === 200 ? { tipo: 'ok', resultado: r.body } : { tipo: 'rechazo', codigo: r.body.codigo, motivo: r.body.motivo };
    },
  };
}

// Servicio HTTP simulado (para probar el servidor y el cliente reales de punta a punta).
export async function iniciarServicioSimulado({ lectura = LECTURA_PRUEBA } = {}) {
  const peticiones = [];
  const servidor = http.createServer((req, res) => {
    const trozos = [];
    req.on('data', (t) => trozos.push(t));
    req.on('end', () => {
      const cuerpo = Buffer.concat(trozos);
      peticiones.push({ metodo: req.method, ruta: req.url, tipo: req.headers['content-type'], cuerpo });
      const json = (status, o) => { res.writeHead(status, { 'content-type': 'application/json' }); res.end(JSON.stringify(o)); };
      const xlsx = (nombre) => { res.writeHead(200, { 'content-type': 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet', 'content-disposition': `attachment; filename="${nombre}"` }); res.end(Buffer.from('PK-simulado')); };
      if (req.url === '/api/v1/salud') return json(200, { estado: 'OK', version: '0.2.0', datos_sinteticos: true });
      if (req.url === '/api/v1/calculos') { const r = calcularSimulado(JSON.parse(cuerpo)); return json(r.status, r.body); }
      if (req.url === '/api/v1/archivos/plantilla') return xlsx('plantilla_accionistas_v1.xlsx');
      if (req.url === '/api/v1/archivos/lecturas') return json(200, lectura);
      if (req.url.startsWith('/api/v1/archivos/')) return xlsx('salida.xlsx');
      return json(404, { codigo: 'TEC-002', motivo: 'No existe' });
    });
  });
  await new Promise((ok) => servidor.listen(0, '127.0.0.1', ok));
  return { url: `http://127.0.0.1:${servidor.address().port}`, peticiones, cerrar: () => new Promise((ok) => { servidor.closeAllConnections(); servidor.close(() => ok()); }) };
}
