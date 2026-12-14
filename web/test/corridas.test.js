import test from 'node:test';
import assert from 'node:assert/strict';
import { Corrida, ServicioNoDisponible } from '../src/corridas.js';
import { clienteSimulado, LECTURA_PRUEBA, PARAMETROS_DEMO } from './servicio-simulado.js';

const crear = (cliente, extra = {}) => new Corrida({ parametros: PARAMETROS_DEMO, lectura: structuredClone(LECTURA_PRUEBA), cliente, concurrencia: 1, ...extra });

test('CA-05 HU-02: una llamada por fila válida, con los mismos parámetros e id de corrida', async () => {
  const cliente = clienteSimulado();
  const c = crear(cliente);
  await c.iniciar(); await c.activa;
  assert.equal(cliente.llamadas.length, 7);
  assert.ok(cliente.llamadas.every((l) => l.id_corrida === c.id && l.distribucion.id_distribucion === 'DIV-2026-DEMO'));
  assert.equal(new Set(cliente.llamadas.map((l) => JSON.stringify(l.distribucion))).size, 1);
});

test('CA-07 HU-02 / CA-01 HU-03: resumen y totales de la corrida de prueba', async () => {
  const c = crear(clienteSimulado());
  await c.iniciar(); await c.activa;
  const s = c.instantanea();
  assert.equal(s.estado, 'TERMINADA');
  assert.deepEqual(s.resumen.filas_por_estado, { total: 8, calculadas: 6, rechazadas_formulario: 1, rechazadas_servicio: 1, error_tecnico: 0, pendientes: 0 });
  assert.deepEqual(s.resumen.totales, { dividendos: '2021998800', retencion: '44100000', trasladable: '8424995', neto: '1969473805' });
  assert.equal(s.resumen.consistente, true);
});

test('CA-06 HU-02: la fila de persona natural no domiciliada queda rechazada por el servicio con su motivo', async () => {
  const c = crear(clienteSimulado());
  await c.iniciar(); await c.activa;
  const f = c.filas.find((x) => x.identificacion === 'ID-0008');
  assert.equal(f.estado, 'RECHAZADO_SERVICIO');
  assert.equal(f.codigo, 'RET-007');
  assert.match(f.motivo, /Sin regla definida/);
  assert.equal(f.resultado, undefined);
});

test('CA-08 HU-02: el resultado es idéntico a la respuesta del servicio (RF-01)', async () => {
  const c = crear(clienteSimulado());
  await c.iniciar(); await c.activa;
  const f = c.filas.find((x) => x.identificacion === 'ID-0001');
  assert.deepEqual([f.resultado.anual.retencion, f.resultado.anual.trasladable, f.resultado.anual.neto], ['13500000.00', '750000.00', '165750000.00']);
  assert.equal(c.instantanea().filas.find((x) => x.fila === 2).resultado, f.resultado);
});

test('CA-09 HU-02: error técnico en una fila y reintento solo de esa fila', async () => {
  let falla = true;
  const cliente = clienteSimulado({ fallar: (s) => falla && s.accionista.identificacion === 'ID-0003' });
  const c = crear(cliente);
  await c.iniciar(); await c.activa;
  assert.equal(c.filas.find((f) => f.identificacion === 'ID-0003').estado, 'ERROR_TECNICO');
  assert.equal(c.instantanea().resumen.filas_por_estado.calculadas, 5);
  falla = false;
  const antes = cliente.llamadas.length;
  await c.reintentar(); await c.activa;
  assert.equal(cliente.llamadas.length - antes, 1);
  assert.equal(cliente.llamadas.at(-1).accionista.identificacion, 'ID-0003');
  assert.deepEqual(c.instantanea().resumen.totales.neto, '1969473805');
});

test('CA-18 HU-02: cancelar conserva las respuestas y deja las demás pendientes; A-08 las completa', async () => {
  let c;
  const cliente = clienteSimulado({ alLlamar: () => { if (c && cliente.llamadas.length === 3) c.cancelar(); } });
  c = crear(cliente);
  await c.iniciar(); await c.activa;
  const s = c.instantanea();
  assert.equal(s.estado, 'CANCELADA');
  assert.equal(s.resumen.filas_por_estado.calculadas, 3);
  assert.equal(s.resumen.filas_por_estado.pendientes, 4);
  await c.reintentar(); await c.activa;
  assert.equal(c.instantanea().resumen.filas_por_estado.pendientes, 0);
  assert.equal(c.estado, 'TERMINADA');
});

test('AL-14 HU-02: varias fallas seguidas detienen la corrida y dejan las filas pendientes', async () => {
  const c = crear(clienteSimulado({ fallar: () => true }));
  await c.iniciar(); await c.activa;
  assert.equal(c.estado, 'DETENIDA');
  const f = c.instantanea().resumen.filas_por_estado;
  assert.equal(f.error_tecnico, 3);
  assert.equal(f.pendientes, 4);
});

test('PRE-05 / AL-14 HU-02: sin servicio, la corrida no inicia', async () => {
  const c = crear(clienteSimulado({ salud: false }));
  await assert.rejects(() => c.iniciar(), ServicioNoDisponible);
});

test('CA-22 HU-02 / POST-07: el nombre nunca va en la solicitud de cálculo; llega a la visualización', async () => {
  const lectura = structuredClone(LECTURA_PRUEBA);
  lectura.incluye_nombre = true;
  lectura.filas_validas[0].nombre = 'Accionista Sintético Uno';
  const cliente = clienteSimulado();
  const c = new Corrida({ parametros: PARAMETROS_DEMO, lectura, cliente, concurrencia: 1 });
  await c.iniciar(); await c.activa;
  assert.ok(!JSON.stringify(cliente.llamadas).includes('Sintético'));
  assert.equal(c.instantanea().filas[0].nombre, 'Accionista Sintético Uno');
  assert.equal(c.instantanea().incluye_nombre, true);
  assert.ok(!JSON.stringify(c.rechazos()).includes('Sintético'));
});

test('CA-12 HU-02: los logs técnicos no traen identificaciones, nombres ni valores', async () => {
  const logs = [];
  const c = crear(clienteSimulado(), { registrar: (e, d) => logs.push(JSON.stringify({ e, d })) });
  await c.iniciar(); await c.activa;
  const texto = logs.join('\n');
  assert.ok(logs.length > 0);
  assert.ok(!/ID-000\d/.test(texto));
  assert.ok(!/180000000|13500000/.test(texto));
  assert.ok(texto.includes(c.id));
});

test('POST-01 HU-02: cada fila queda en un solo estado y la suma es el total', async () => {
  const c = crear(clienteSimulado());
  await c.iniciar(); await c.activa;
  const f = c.instantanea().resumen.filas_por_estado;
  assert.equal(f.calculadas + f.rechazadas_formulario + f.rechazadas_servicio + f.error_tecnico + f.pendientes, f.total);
});

test('CA-09 HU-03: rechazos con fila, origen, código y motivo, sin valores monetarios ni nombres', async () => {
  const c = crear(clienteSimulado());
  await c.iniciar(); await c.activa;
  const r = c.rechazos();
  assert.deepEqual(r.map((x) => [x.fila, x.identificacion, x.origen, x.codigo]), [[8, 'ID-0007', 'FORMULARIO', 'FIL-006'], [9, 'ID-0008', 'SERVICIO', 'RET-007']]);
  assert.equal(r[0].columna, 'concepto_retencion');
  assert.ok(!('nombre' in r[0]) && !JSON.stringify(r).includes('000000'));
});

test('V-08: el cuerpo de exportación respeta el esquema Corrida (sin campos adicionales)', async () => {
  const c = crear(clienteSimulado());
  await c.iniciar(); await c.activa;
  const e = c.paraExportar();
  assert.deepEqual(Object.keys(e).sort(), ['cobertura', 'datos_sinteticos', 'fecha_hora_corrida', 'filas', 'id_corrida', 'parametros', 'resumen']);
  assert.deepEqual(Object.keys(e.resumen).sort(), ['filas_por_estado', 'totales']);
  assert.equal(e.filas.length, 8);
  assert.ok(e.filas.every((f) => !('reglas_no_confirmadas' in f)));
});
