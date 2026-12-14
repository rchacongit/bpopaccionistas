// W-06: formato colombiano (punto de miles, coma decimal) a partir de Decimal, nunca de Number.
// Sin dependencias de Node: lo usan el servidor y el navegador (con importmap).
import Decimal from 'decimal.js';

Decimal.set({ precision: 40, rounding: Decimal.ROUND_HALF_UP, toExpNeg: -40, toExpPos: 40 });

export function formatoPesos(valor, decimales = 2) {
  const d = new Decimal(valor);
  const fijo = d.abs().toFixed(decimales, Decimal.ROUND_HALF_UP);
  const [entero, fraccion] = fijo.split('.');
  const miles = entero.replace(/\B(?=(\d{3})+(?!\d))/g, '.');
  const signo = d.isNegative() && !new Decimal(fijo).isZero() ? '-' : '';
  return `${signo}${miles}${fraccion ? ',' + fraccion : ''}`;
}

export function formatoPorcentaje(valor) {
  return `${formatoPesos(valor, 6)} %`;
}

export function formatoEntero(valor) {
  return formatoPesos(valor, 0);
}

// AL-09: un valor con fracción de centavo se muestra con dos decimales y la nota de redondeo.
export function tieneFraccionDeCentavo(valor) {
  const d = new Decimal(valor);
  return !d.toDecimalPlaces(2, Decimal.ROUND_DOWN).eq(d);
}

export function compararDecimales(a, b) {
  return new Decimal(a).cmp(new Decimal(b));
}

// dd/mm/aaaa hh:mm a partir de una fecha ISO (hora local de la máquina).
export function formatoFechaHora(iso) {
  const f = new Date(iso);
  const dos = (n) => String(n).padStart(2, '0');
  return `${dos(f.getDate())}/${dos(f.getMonth() + 1)}/${f.getFullYear()} ${dos(f.getHours())}:${dos(f.getMinutes())}`;
}
