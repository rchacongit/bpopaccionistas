// W-05: resumen, cobertura y verificación aritmética con decimal.js (RV-01, RV-02, RV-03, RV-05).
import Decimal from 'decimal.js';
import { dividendosDeLaDistribucion } from './validacion-parametros.js';

Decimal.set({ precision: 40, toExpNeg: -40, toExpPos: 40 });

const CERO = new Decimal(0);

// RV-02 / CA-09 de la HU-01: neto = dividendos − retención − trasladable y suma de cuotas = año.
export function verificarResultado(resultado) {
  const problemas = [];
  const campos = ['dividendos', 'retencion', 'trasladable', 'neto'];
  try {
    const a = resultado.anual;
    const netoEsperado = new Decimal(a.dividendos).minus(a.retencion).minus(a.trasladable);
    if (!netoEsperado.eq(a.neto)) {
      problemas.push({ campo: 'neto del año', diferencia: new Decimal(a.neto).minus(netoEsperado).toString() });
    }
    for (const campo of campos) {
      const suma = resultado.cuotas.reduce((acc, c) => acc.plus(c[campo]), CERO);
      if (!suma.eq(a[campo])) {
        problemas.push({ campo: `suma de cuotas: ${campo}`, diferencia: suma.minus(a[campo]).toString() });
      }
    }
    for (const c of resultado.cuotas) {
      if (!new Decimal(c.dividendos).minus(c.retencion).minus(c.trasladable).eq(c.neto)) {
        problemas.push({ campo: `neto de la cuota ${c.numero}`, diferencia: '0' });
      }
    }
  } catch {
    problemas.push({ campo: 'respuesta incompleta', diferencia: null });
  }
  return problemas;
}

// RV-03: reglas Dicha, Hipótesis, Desconocida o con supuesto de la demo.
export function reglasNoConfirmadas(resultado) {
  return (resultado.reglas_aplicadas || [])
    .filter((r) => r.estado !== 'CONFIRMADA' || r.supuesto)
    .map((r) => ({ regla: r.regla, estado: r.estado, supuesto: r.supuesto || null, descripcion: r.descripcion }));
}

// AL-06 y AL-07 de la HU-03: explicaciones en lenguaje de negocio.
export function explicaciones(fila) {
  const salida = [];
  const r = fila.resultado;
  if (!r) return salida;
  if (fila.concepto_retencion === 'MAYOR_300_UVT_10' && r.desglose.umbral_pesos && new Decimal(r.anual.retencion).isZero()) {
    const falta = new Decimal(r.desglose.umbral_pesos).minus(r.anual.dividendos);
    salida.push({ codigo: 'AL-06', texto: 'No supera el umbral por %v', valor: falta.toString() });
  }
  if (fila.trasladable_ya_aplicada === true && new Decimal(r.anual.trasladable).isZero()) {
    salida.push({ codigo: 'AL-07', texto: 'Ya descontada en un pago anterior' });
  }
  return salida;
}

export function construirResumen(filas, parametros, { enCurso = false } = {}) {
  const porEstado = { total: filas.length, calculadas: 0, rechazadas_formulario: 0, rechazadas_servicio: 0, error_tecnico: 0, pendientes: 0 };
  const totales = { dividendos: CERO, retencion: CERO, trasladable: CERO, neto: CERO };
  let acciones = new Decimal(0);
  let participacion = CERO;
  let trasladableAplicadaEn = 0;

  for (const f of filas) {
    switch (f.estado) {
      case 'CALCULADO': {
        porEstado.calculadas += 1;
        const a = f.resultado.anual;
        totales.dividendos = totales.dividendos.plus(a.dividendos);
        totales.retencion = totales.retencion.plus(a.retencion);
        totales.trasladable = totales.trasladable.plus(a.trasladable);
        totales.neto = totales.neto.plus(a.neto);
        acciones = acciones.plus(f.numero_acciones);
        participacion = participacion.plus(f.resultado.participacion_porcentaje);
        if (f.resultado.trasladable_aplicada_en_esta_respuesta) trasladableAplicadaEn += 1;
        break;
      }
      case 'RECHAZADO_FORMULARIO': porEstado.rechazadas_formulario += 1; break;
      case 'RECHAZADO_SERVICIO': porEstado.rechazadas_servicio += 1; break;
      case 'ERROR_TECNICO': porEstado.error_tecnico += 1; break;
      default: porEstado.pendientes += 1;
    }
  }

  const textos = Object.fromEntries(Object.entries(totales).map(([k, v]) => [k, v.toString()]));
  const consistente = totales.neto.eq(totales.dividendos.minus(totales.retencion).minus(totales.trasladable));

  const dividendosDistribucion = dividendosDeLaDistribucion(parametros);
  const trasladableTotal = new Decimal(parametros.trasladable_total);
  const cobertura = {
    acciones_corrida: acciones.toNumber(),
    participacion_corrida_porcentaje: participacion.toString(),
    dividendos: {
      corrida: totales.dividendos.toString(),
      distribucion: dividendosDistribucion.toString(),
      diferencia: totales.dividendos.minus(dividendosDistribucion).toString(),
    },
    trasladable: {
      corrida: totales.trasladable.toString(),
      distribucion: trasladableTotal.toString(),
      diferencia: totales.trasladable.minus(trasladableTotal).toString(),
    },
  };

  const alertas = [];
  if (participacion.gt(100)) {
    // AL-13 de la HU-03: se muestra la alerta, los valores no se corrigen.
    alertas.push({
      codigo: 'AL-13',
      texto: 'Las acciones del archivo superan el total de acciones de la distribución; revise el parámetro total de acciones',
    });
  }

  return {
    resumen: { filas_por_estado: porEstado, totales: textos, consistente, trasladable_aplicada_en: trasladableAplicadaEn, parcial: enCurso },
    cobertura,
    alertas,
  };
}
