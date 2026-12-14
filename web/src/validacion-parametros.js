// Validación de los parámetros de la distribución (A-02, AL-01, AL-10 de la HU-02).
// Ningún campo tiene valor por defecto: lo que falta se rechaza, nunca se completa.
import Decimal from 'decimal.js';

export const CONCEPTOS = [
  { clave: 'exento_por_norma', nombre: 'Exento por norma' },
  { clave: 'grupo_empresarial', nombre: 'Grupo Empresarial' },
  { clave: 'concepto_7_5', nombre: '7,5%' },
  { clave: 'concepto_10', nombre: '10%' },
  { clave: 'mayor_300_uvt_10', nombre: '>300 UVT - 10%' },
  { clave: 'grupo_aval', nombre: 'Grupo Aval' },
];

// Acepta punto o coma como separador decimal; rechaza separadores de miles y signos.
function leerDecimal(texto, maxDecimales) {
  if (texto === undefined || texto === null) return null;
  let t = String(texto).trim().replace(/\s/g, '');
  if (t === '') return null;
  if (!t.includes('.') && (t.match(/,/g) || []).length === 1) t = t.replace(',', '.');
  if (!/^\d+(\.\d+)?$/.test(t)) return null;
  const decimales = (t.split('.')[1] || '').length;
  if (decimales > maxDecimales) return null;
  return new Decimal(t);
}

function leerEntero(texto) {
  const t = String(texto ?? '').trim();
  return /^[1-9]\d*$|^0$/.test(t) ? new Decimal(t) : null;
}

function fechaIso(texto) {
  const m = /^(\d{2})\/(\d{2})\/(\d{4})$/.exec(String(texto ?? '').trim());
  if (!m) return null;
  const [, d, mes, a] = m;
  const f = new Date(Date.UTC(+a, +mes - 1, +d));
  if (f.getUTCFullYear() !== +a || f.getUTCMonth() !== +mes - 1 || f.getUTCDate() !== +d) return null;
  return `${a}-${mes}-${d}`;
}

export function validarParametros(entrada, { anioActual = new Date().getFullYear(), requiereAval = false } = {}) {
  const errores = {};
  const p = {};
  const e = entrada || {};

  const id = String(e.id_distribucion ?? '').trim();
  if (!/^[A-Za-z0-9-]{1,30}$/.test(id)) errores.id_distribucion = 'Ingrese el identificador de la distribución';
  else p.id_distribucion = id;

  const ejercicio = leerEntero(e.ejercicio);
  if (!ejercicio || !/^\d{4}$/.test(String(e.ejercicio).trim()) || ejercicio.gt(anioActual)) errores.ejercicio = 'Ingrese un año válido';
  else p.ejercicio = ejercicio.toNumber();

  const fecha = fechaIso(e.fecha_corte);
  if (!fecha) errores.fecha_corte = 'Ingrese una fecha válida';
  else p.fecha_corte = fecha;

  if (e.forma_dividendo === 'DIVIDENDOS_ANIO') {
    const v = leerDecimal(e.dividendos_anio, 2);
    if (!v || v.lte(0)) errores.dividendos_anio = 'Ingrese un valor mayor que cero';
    else p.dividendo = { forma: 'DIVIDENDOS_ANIO', valor: v.toFixed(2) };
  } else if (e.forma_dividendo === 'DIVIDENDO_ACCION_MENSUAL') {
    const v = leerDecimal(e.dividendo_accion_mensual, 4);
    if (!v || v.lte(0)) errores.dividendo_accion_mensual = 'Ingrese un valor mayor que cero';
    else p.dividendo = { forma: 'DIVIDENDO_ACCION_MENSUAL', valor: v.toFixed(4) };
  } else {
    errores.forma_dividendo = 'Seleccione cómo informa el dividendo';
  }

  const total = leerEntero(e.total_acciones);
  if (!total || total.lte(0)) errores.total_acciones = 'El total de acciones debe ser un entero mayor que cero';
  else p.total_acciones = total.toNumber();

  const cuotas = leerEntero(e.numero_cuotas);
  if (!cuotas || cuotas.lt(1) || cuotas.gt(12)) errores.numero_cuotas = 'Ingrese un número de cuotas entre 1 y 12';
  else p.numero_cuotas = cuotas.toNumber();

  const uvt = leerEntero(e.uvt);
  if (!uvt || uvt.lte(0)) errores.uvt = 'Ingrese el valor de la UVT de la distribución';
  else p.uvt = uvt.toFixed(0);

  const umbral = leerEntero(e.umbral_uvt);
  if (!umbral || umbral.lte(0)) errores.umbral_uvt = 'Ingrese el umbral en UVT';
  else p.umbral_uvt = umbral.toNumber();

  p.tarifas = {};
  for (const { clave, nombre } of CONCEPTOS) {
    const t = leerDecimal(e.tarifas?.[clave], 2);
    if (!t || t.gt(100)) errores[`tarifas.${clave}`] = `Ingrese la tarifa del concepto ${nombre} entre 0 y 100`;
    else p.tarifas[clave] = t.toString();
  }

  const trasladable = leerDecimal(e.trasladable_total, 2);
  if (!trasladable) errores.trasladable_total = 'Ingrese la retención trasladable total; cero si no hubo';
  else p.trasladable_total = trasladable.toFixed(2);

  if (requiereAval) {
    const c = String(e.cuotas_trasladable_aval ?? '').trim();
    if (c !== '12' && c !== '6') errores.cuotas_trasladable_aval = 'Seleccione las cuotas de la trasladable de Grupo Aval';
    else if (p.numero_cuotas && Number(c) > p.numero_cuotas) {
      errores.cuotas_trasladable_aval = 'Las cuotas de la trasladable de Grupo Aval no pueden superar el número de cuotas';
    } else p.cuotas_trasladable_aval = Number(c);
  }

  return { errores, parametros: Object.keys(errores).length === 0 ? p : null };
}

// Dividendos del año de la distribución, para el control de cobertura (HU-03, SD-07).
export function dividendosDeLaDistribucion(parametros) {
  const valor = new Decimal(parametros.dividendo.valor);
  return parametros.dividendo.forma === 'DIVIDENDOS_ANIO'
    ? valor
    : valor.times(parametros.total_acciones).times(12);
}
