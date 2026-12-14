import test from 'node:test';
import assert from 'node:assert/strict';
import { validarParametros, dividendosDeLaDistribucion } from '../src/validacion-parametros.js';
import { FORMULARIO_DEMO, PARAMETROS_DEMO } from './servicio-simulado.js';

const ok = (extra = {}, opciones = { anioActual: 2026 }) => validarParametros({ ...FORMULARIO_DEMO, ...extra }, opciones);

test('A-02: los parámetros de la demo producen el cuerpo del contrato', () => {
  const { errores, parametros } = ok();
  assert.deepEqual(errores, {});
  assert.deepEqual(parametros, PARAMETROS_DEMO);
});

test('CA-02 / AL-01: falta la UVT, no hay valor por defecto', () => {
  const { errores, parametros } = ok({ uvt: '' });
  assert.equal(errores.uvt, 'Ingrese el valor de la UVT de la distribución');
  assert.equal(parametros, null);
});

test('AL-01: valores inválidos y sus mensajes', () => {
  const { errores } = ok({
    ejercicio: '2027', total_acciones: '0', numero_cuotas: '13', trasladable_total: '-1',
    tarifas: { ...FORMULARIO_DEMO.tarifas, concepto_10: '101' }, fecha_corte: '31/02/2026', forma_dividendo: '',
  });
  assert.equal(errores.ejercicio, 'Ingrese un año válido');
  assert.equal(errores.total_acciones, 'El total de acciones debe ser un entero mayor que cero');
  assert.equal(errores.numero_cuotas, 'Ingrese un número de cuotas entre 1 y 12');
  assert.equal(errores.trasladable_total, 'Ingrese la retención trasladable total; cero si no hubo');
  assert.equal(errores['tarifas.concepto_10'], 'Ingrese la tarifa del concepto 10% entre 0 y 100');
  assert.equal(errores.fecha_corte, 'Ingrese una fecha válida');
  assert.equal(errores.forma_dividendo, 'Seleccione cómo informa el dividendo');
});

test('Dividendo por acción mensual: hasta 4 decimales y año = valor × acciones × 12', () => {
  const { parametros, errores } = ok({ forma_dividendo: 'DIVIDENDO_ACCION_MENSUAL', dividendo_accion_mensual: '1,0000' });
  assert.deepEqual(errores, {});
  assert.deepEqual(parametros.dividendo, { forma: 'DIVIDENDO_ACCION_MENSUAL', valor: '1.0000' });
  assert.equal(dividendosDeLaDistribucion(parametros).toString(), '96000000000');
  assert.ok(ok({ forma_dividendo: 'DIVIDENDO_ACCION_MENSUAL', dividendo_accion_mensual: '1.00001' }).errores.dividendo_accion_mensual);
});

test('AL-10 / CA-11: con Grupo Aval se exigen las cuotas de su trasladable (12 o 6)', () => {
  assert.equal(ok({}, { anioActual: 2026, requiereAval: true }).errores.cuotas_trasladable_aval, 'Seleccione las cuotas de la trasladable de Grupo Aval');
  const bien = ok({ cuotas_trasladable_aval: '12' }, { anioActual: 2026, requiereAval: true });
  assert.equal(bien.parametros.cuotas_trasladable_aval, 12);
  assert.ok(ok({ cuotas_trasladable_aval: '12', numero_cuotas: '6' }, { anioActual: 2026, requiereAval: true }).errores.cuotas_trasladable_aval);
  assert.equal(ok().parametros.cuotas_trasladable_aval, undefined);
});

test('Los separadores de miles no se aceptan como decimales', () => {
  assert.ok(ok({ dividendos_anio: '96.000.000.000,00' }).errores.dividendos_anio);
});
