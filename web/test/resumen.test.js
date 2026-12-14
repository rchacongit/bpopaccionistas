import test from 'node:test';
import assert from 'node:assert/strict';
import { construirResumen, verificarResultado, explicaciones, reglasNoConfirmadas } from '../src/resumen.js';
import { Corrida } from '../src/corridas.js';
import { clienteSimulado, LECTURA_PRUEBA, PARAMETROS_DEMO, calcularSimulado } from './servicio-simulado.js';

async function corridaPrueba(parametros = PARAMETROS_DEMO, lectura = LECTURA_PRUEBA) {
  const c = new Corrida({ parametros, lectura: structuredClone(lectura), cliente: clienteSimulado(), concurrencia: 1 });
  await c.iniciar(); await c.activa;
  return c;
}

test('CA-22 HU-03: control de cobertura de la corrida de prueba', async () => {
  const { cobertura } = (await corridaPrueba()).instantanea();
  assert.equal(cobertura.acciones_corrida, 168499900);
  assert.equal(cobertura.participacion_corrida_porcentaje, '2.10624875');
  assert.deepEqual(cobertura.dividendos, { corrida: '2021998800', distribucion: '96000000000', diferencia: '-93978001200' });
  assert.deepEqual(cobertura.trasladable, { corrida: '8424995', distribucion: '400000000', diferencia: '-391575005' });
});

test('CA-23 HU-03 / AL-13: participación mayor al 100 % muestra la alerta sin corregir valores', async () => {
  const c = await corridaPrueba({ ...PARAMETROS_DEMO, total_acciones: 100000000 });
  const { alertas, cobertura } = c.instantanea();
  assert.equal(alertas[0].codigo, 'AL-13');
  assert.match(alertas[0].texto, /superan el total de acciones/);
  assert.ok(Number(cobertura.participacion_corrida_porcentaje) > 100);
});

test('CA-05 HU-03: cuotas mes a mes de ID-0001 (cuota 1 con trasladable; 2 a 12 sin ella)', async () => {
  const r = (await corridaPrueba()).filas.find((f) => f.identificacion === 'ID-0001').resultado;
  assert.deepEqual(r.cuotas[0], { numero: 1, dividendos: '15000000.00', retencion: '1125000.00', trasladable: '750000.00', neto: '13125000.00' });
  assert.equal(r.cuotas[1].neto, '13875000.00');
  assert.equal(r.cuotas[11].trasladable, '0.00');
});

test('CA-07 HU-03: persona natural bajo el umbral explica por qué la retención es 0', async () => {
  const s = (await corridaPrueba()).instantanea();
  const f = s.filas.find((x) => x.identificacion === 'ID-0006');
  assert.equal(f.resultado.anual.retencion, '0.00');
  assert.equal(f.explicaciones[0].valor, '1200');
  assert.match(f.explicaciones[0].texto, /No supera el umbral por/);
});

test('CA-08 HU-03: trasladable ya aplicada explica el cero', () => {
  const sol = { id_corrida: 'C-1', distribucion: PARAMETROS_DEMO, accionista: { identificacion: 'ID-0009', numero_acciones: 15000000, tipo_contribuyente: 'JURIDICA_DOMICILIADA', concepto_retencion: 'CONCEPTO_7_5', trasladable_ya_aplicada: true } };
  const resultado = calcularSimulado(sol).body;
  assert.equal(resultado.anual.trasladable, '0.00');
  assert.equal(resultado.anual.neto, '166500000.00');
  assert.equal(resultado.trasladable_aplicada_en_esta_respuesta, false);
  assert.equal(explicaciones({ resultado, concepto_retencion: 'CONCEPTO_7_5', trasladable_ya_aplicada: true })[0].texto, 'Ya descontada en un pago anterior');
});

test('CA-10 HU-03 / RV-03: R11 se señala; R29 Confirmada no se señala', async () => {
  const s = (await corridaPrueba()).instantanea();
  const marcadas = (id) => s.filas.find((x) => x.identificacion === id).reglas_no_confirmadas.map((r) => r.regla);
  assert.deepEqual(marcadas('ID-0001'), ['R11']);
  assert.deepEqual(marcadas('ID-0003'), []);
});

test('CA-11 HU-03 / AL-04 / RV-02: una suma de cuotas distinta del año marca al accionista como inconsistente', async () => {
  const c = await corridaPrueba();
  const copia = structuredClone(c.filas.find((f) => f.identificacion === 'ID-0001').resultado);
  copia.cuotas[11].retencion = '1125000.01';
  const problemas = verificarResultado(copia);
  assert.ok(problemas.some((p) => p.campo === 'suma de cuotas: retencion' && p.diferencia === '0.01'));
  assert.deepEqual(verificarResultado(c.filas.find((f) => f.identificacion === 'ID-0001').resultado), []);
});

test('CA-09 HU-01 / POST-02 HU-03: neto total = dividendos − retención − trasladable', async () => {
  const { resumen } = (await corridaPrueba()).instantanea();
  assert.equal(resumen.consistente, true);
});

test('AL-02 HU-03: con la corrida en curso, los totales se marcan como parciales', () => {
  const { resumen } = construirResumen([{ estado: 'PENDIENTE' }], PARAMETROS_DEMO, { enCurso: true });
  assert.equal(resumen.parcial, true);
  assert.equal(resumen.filas_por_estado.pendientes, 1);
});

test('AL-03 HU-03: sin calculados, los totales y la cobertura quedan en cero', () => {
  const { resumen, cobertura } = construirResumen([{ estado: 'RECHAZADO_FORMULARIO' }], PARAMETROS_DEMO);
  assert.deepEqual(resumen.totales, { dividendos: '0', retencion: '0', trasladable: '0', neto: '0' });
  assert.equal(cobertura.acciones_corrida, 0);
});

test('CA-04 HU-03: reglasNoConfirmadas devuelve el supuesto asociado', () => {
  assert.deepEqual(reglasNoConfirmadas({ reglas_aplicadas: [{ regla: 'R11', estado: 'DICHA', supuesto: 'SD-01', descripcion: 'x' }] }).map((r) => r.supuesto), ['SD-01']);
});
