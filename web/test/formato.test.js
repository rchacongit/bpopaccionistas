import test from 'node:test';
import assert from 'node:assert/strict';
import { formatoPesos, formatoPorcentaje, tieneFraccionDeCentavo, compararDecimales } from '../src/formato.js';

test('RNF-01 HU-03: formato colombiano con punto de miles y coma decimal', () => {
  assert.equal(formatoPesos('2021998800.00'), '2.021.998.800,00');
  assert.equal(formatoPesos('-93978001200'), '-93.978.001.200,00');
  assert.equal(formatoPesos('0'), '0,00');
  assert.equal(formatoPesos('40000', 0), '40.000');
});

test('Participación con seis decimales (CA-01, CA-07 de la HU-03)', () => {
  assert.equal(formatoPorcentaje('0.1875'), '0,187500 %');
  assert.equal(formatoPorcentaje('0.01249875'), '0,012499 %');
  assert.equal(formatoPorcentaje('2.10624875'), '2,106249 %');
});

test('AL-09 HU-03: fracción de centavo (trasladable de Grupo Aval en 12 cuotas)', () => {
  const cuota = '166666.666666666666666666666666666667';
  assert.equal(tieneFraccionDeCentavo(cuota), true);
  assert.equal(formatoPesos(cuota), '166.666,67');
  assert.equal(tieneFraccionDeCentavo('15000000.00'), false);
});

test('RNF-03 HU-03: la suma decimal no usa coma flotante binaria', () => {
  assert.equal(formatoPesos('0.1') , '0,10');
  assert.equal(compararDecimales('0.30', '0.3'), 0);
  assert.equal(compararDecimales('1e3', '999.99'), 1);
});
