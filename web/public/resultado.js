// Pantalla de resultado (HU-03): acciones V-01 a V-10. Solo muestra lo que respondió el servicio (RV-01);
// la búsqueda, los filtros y el orden no hacen aritmética con montos.
import { llamar, el, ETIQUETA_ESTADO, ETIQUETA_TIPO, ETIQUETA_CONCEPTO } from '/api.js';
import { formatoPesos, formatoPorcentaje, formatoEntero, formatoFechaHora, tieneFraccionDeCentavo, compararDecimales } from '/static/formato.js';

const $ = (id) => document.getElementById(id);
const idCorrida = new URLSearchParams(location.search).get('corrida');
let datos = null;
const vista = { buscar: '', estado: '', tipo: '', concepto: '', orden: { columna: 'fila', asc: true }, detalle: null };

const normalizar = (t) => String(t ?? '').normalize('NFD').replace(/\p{Diacritic}/gu, '').toLowerCase().trim();

const COLUMNAS = [
  { id: 'fila', titulo: 'Fila', valor: (f) => f.fila, tipo: 'entero' },
  { id: 'identificacion', titulo: 'Identificación', valor: (f) => f.identificacion ?? '', tipo: 'texto' },
  { id: 'nombre', titulo: 'Nombre', valor: (f) => f.nombre ?? '', tipo: 'texto', solo: 'nombre' },
  { id: 'tipo', titulo: 'Tipo de contribuyente', valor: (f) => ETIQUETA_TIPO[f.tipo_contribuyente] ?? '', tipo: 'texto' },
  { id: 'concepto', titulo: 'Concepto', valor: (f) => ETIQUETA_CONCEPTO[f.concepto_retencion] ?? '', tipo: 'texto' },
  { id: 'participacion', titulo: 'Participación', valor: (f) => f.resultado?.participacion_porcentaje, tipo: 'decimal', fmt: formatoPorcentaje },
  { id: 'dividendos', titulo: 'Dividendos del año', valor: (f) => f.resultado?.anual.dividendos, tipo: 'decimal', fmt: formatoPesos },
  { id: 'retencion', titulo: 'Retención del año', valor: (f) => f.resultado?.anual.retencion, tipo: 'decimal', fmt: formatoPesos },
  { id: 'trasladable', titulo: 'Trasladable', valor: (f) => f.resultado?.anual.trasladable, tipo: 'decimal', fmt: formatoPesos },
  { id: 'neto', titulo: 'Neto del año', valor: (f) => f.resultado?.anual.neto, tipo: 'decimal', fmt: formatoPesos },
  { id: 'estado', titulo: 'Estado y señales', valor: (f) => ETIQUETA_ESTADO[f.estado], tipo: 'texto' },
];

async function cargar() {
  const r = idCorrida ? await llamar(`/corridas/${encodeURIComponent(idCorrida)}`) : await llamar('/corridas/actual');
  if (!r.ok) { $('sin_resultados').hidden = false; return; } // AL-01
  datos = r.datos;
  $('contenido').hidden = false;
  pintarEncabezado();
  pintarTabla();
  pintarRechazos();
  if (datos.estado === 'EN_CURSO') setTimeout(cargar, 1000);
}

function tabla(nodo, filas) {
  nodo.replaceChildren(...filas.map(([k, v, cls]) => el('tr', { class: cls }, el('th', { scope: 'row' }, k), el('td', { class: 'num' }, v))));
}

function pintarEncabezado() {
  const parcial = datos.estado === 'EN_CURSO';
  $('encabezado').textContent = `Corrida ${datos.id_corrida} · distribución ${datos.parametros.id_distribucion} · ejercicio ${datos.parametros.ejercicio} · ${formatoFechaHora(datos.fecha_hora_corrida)}`;
  $('mensaje').textContent = parcial ? `Corrida en curso: ${datos.avance.procesadas} de ${datos.avance.total}. Totales y cobertura parciales.` : '';
  $('v08').disabled = parcial;
  $('v08').title = parcial ? 'La corrida sigue en curso' : '';
  $('v10').disabled = parcial;
  $('alertas').replaceChildren(...datos.alertas.map((a) => el('p', { class: 'alerta', role: 'alert' }, a.texto)));
  const f = datos.resumen.filas_por_estado;
  const t = datos.resumen.totales;
  $('resumen').replaceChildren(...[
    ['Filas', f.total], ['Calculadas', f.calculadas], ['Rechazadas por el formulario', f.rechazadas_formulario],
    ['Rechazadas por el servicio', f.rechazadas_servicio], ['Errores técnicos', f.error_tecnico], ['Pendientes', f.pendientes],
    [`Dividendos${parcial ? ' (parcial)' : ''}`, formatoPesos(t.dividendos)], ['Retención en la fuente', formatoPesos(t.retencion)],
    ['Trasladable', formatoPesos(t.trasladable)], ['Neto a pagar', formatoPesos(t.neto)],
  ].map(([k, v]) => el('div', { class: 'tarjeta' }, k, el('b', {}, String(v)))));
  const c = datos.cobertura;
  tabla($('cobertura'), [
    ['Acciones de la corrida', formatoEntero(c.acciones_corrida)],
    ['Participación de la corrida', formatoPorcentaje(c.participacion_corrida_porcentaje)],
    ['Dividendos: corrida', formatoPesos(c.dividendos.corrida)], ['Dividendos: distribución', formatoPesos(c.dividendos.distribucion)],
    ['Dividendos: diferencia', formatoPesos(c.dividendos.diferencia)],
    ['Trasladable: corrida', formatoPesos(c.trasladable.corrida)], ['Trasladable: total', formatoPesos(c.trasladable.distribucion)],
    ['Trasladable: diferencia', formatoPesos(c.trasladable.diferencia)],
  ]);
  const p = datos.parametros;
  tabla($('parametros'), [
    ['UVT', formatoPesos(p.uvt, 0)], ['Umbral en UVT', formatoEntero(p.umbral_uvt)],
    ['Umbral en pesos', formatoPesos(BigInt(p.uvt) * BigInt(p.umbral_uvt))],
    ['Total de acciones', formatoEntero(p.total_acciones)], ['Cuotas', String(p.numero_cuotas)],
    ['Trasladable total', formatoPesos(p.trasladable_total)],
    ...Object.entries(p.tarifas).map(([k, v]) => [`Tarifa ${k}`, `${formatoPesos(v)} %`]),
  ]);
  // Opciones de filtro (V-02)
  llenar($('f_estado'), [...new Set(datos.filas.map((x) => x.estado))].map((v) => [v, ETIQUETA_ESTADO[v]]), 'estado');
  llenar($('f_tipo'), [...new Set(datos.filas.map((x) => x.tipo_contribuyente).filter(Boolean))].map((v) => [v, ETIQUETA_TIPO[v]]), 'tipo');
  llenar($('f_concepto'), [...new Set(datos.filas.map((x) => x.concepto_retencion).filter(Boolean))].map((v) => [v, ETIQUETA_CONCEPTO[v]]), 'concepto');
}

function llenar(select, pares, clave) {
  select.replaceChildren(el('option', { value: '' }, 'Todos'), ...pares.map(([v, t]) => el('option', { value: v }, t)));
  select.value = vista[clave];
}

function filasVisibles() {
  const q = normalizar(vista.buscar);
  let filas = datos.filas.filter((f) => {
    if (vista.estado && f.estado !== vista.estado) return false;
    if (vista.tipo && f.tipo_contribuyente !== vista.tipo) return false;
    if (vista.concepto && f.concepto_retencion !== vista.concepto) return false;
    if (q && !normalizar(f.identificacion).includes(q) && !(datos.incluye_nombre && normalizar(f.nombre).includes(q))) return false;
    return true;
  });
  const col = COLUMNAS.find((c) => c.id === vista.orden.columna);
  const signo = vista.orden.asc ? 1 : -1;
  filas = [...filas].sort((a, b) => {
    const x = col.valor(a); const y = col.valor(b);
    if (x === undefined || x === '') return 1;
    if (y === undefined || y === '') return -1;
    const c = col.tipo === 'decimal' ? compararDecimales(x, y) : col.tipo === 'entero' ? x - y : String(x).localeCompare(String(y), 'es');
    return signo * c;
  });
  return filas;
}

function senales(f) {
  const s = [];
  if (f.reglas_no_confirmadas?.length) s.push(el('span', { class: 'senal', title: f.reglas_no_confirmadas.map((r) => `${r.regla} ${r.estado}`).join(', ') }, ' ⚠ reglas no confirmadas'));
  if (f.inconsistencias?.length) s.push(el('span', { class: 'senal', role: 'alert' }, ' ✖ inconsistente'));
  return s;
}

function pintarTabla() {
  const cols = COLUMNAS.filter((c) => !c.solo || datos.incluye_nombre);
  $('tabla').tHead.replaceChildren(el('tr', {}, ...cols.map((c) => {
    const activa = vista.orden.columna === c.id;
    return el('th', { class: c.tipo === 'texto' ? '' : 'num', 'aria-sort': activa ? (vista.orden.asc ? 'ascending' : 'descending') : 'none' },
      el('button', { type: 'button', class: 'orden', onclick: () => ordenar(c.id) }, c.titulo + (activa ? (vista.orden.asc ? ' ▲' : ' ▼') : '')));
  })));
  const visibles = filasVisibles();
  $('tabla').tBodies[0].replaceChildren(...visibles.map((f) => el('tr', {}, ...cols.map((c) => {
    if (c.id === 'estado') return el('td', {}, el('span', { class: `estado ${f.estado}` }, ETIQUETA_ESTADO[f.estado]), ...senales(f));
    const v = c.valor(f);
    if (c.id === 'identificacion' && f.estado === 'CALCULADO') {
      return el('td', {}, el('button', { type: 'button', class: 'secundario', onclick: () => abrirDetalle(f.fila) }, String(v))); // V-05
    }
    const texto = v === undefined || v === '' ? '' : c.fmt ? c.fmt(v) : String(v);
    return el('td', { class: c.tipo === 'texto' ? '' : 'num' }, texto);
  }))));
  const calculadas = datos.filas.length;
  $('contador').textContent = `${visibles.length} de ${calculadas}`;
  $('sin_filas').hidden = visibles.length > 0;
  const activo = Boolean(vista.buscar || vista.estado || vista.tipo || vista.concepto);
  $('v03').disabled = !activo;
  $('v03').title = activo ? '' : 'No hay búsqueda ni filtros activos';
}

function ordenar(id) { // V-04
  vista.orden = { columna: id, asc: vista.orden.columna === id ? !vista.orden.asc : true };
  pintarTabla();
}

$('v01').addEventListener('input', (e) => { vista.buscar = e.target.value; pintarTabla(); });
for (const [id, clave] of [['f_estado', 'estado'], ['f_tipo', 'tipo'], ['f_concepto', 'concepto']]) {
  $(id).addEventListener('change', (e) => { vista[clave] = e.target.value; pintarTabla(); });
}
$('v03').addEventListener('click', () => { // V-03
  Object.assign(vista, { buscar: '', estado: '', tipo: '', concepto: '' });
  $('v01').value = ''; $('f_estado').value = ''; $('f_tipo').value = ''; $('f_concepto').value = '';
  pintarTabla();
});

// ---- Detalle (V-05, V-06) ----
function fila(k, v) { return el('tr', {}, el('th', { scope: 'row' }, k), el('td', { class: 'num' }, v)); }
function pesos(v) {
  const t = formatoPesos(v);
  return tieneFraccionDeCentavo(v) ? `${t} (valor redondeado para presentación)` : t; // AL-09
}

function abrirDetalle(numeroFila) {
  const f = datos.filas.find((x) => x.fila === numeroFila);
  const r = f.resultado;
  vista.detalle = numeroFila;
  const d = r.desglose;
  const anual = el('table', {}, el('tbody', {},
    fila('Participación', formatoPorcentaje(r.participacion_porcentaje)),
    fila('Dividendos del año', pesos(r.anual.dividendos)),
    fila('Base de la retención', pesos(d.base_retencion)),
    ...(d.umbral_pesos ? [fila('Umbral en pesos', pesos(d.umbral_pesos))] : []),
    ...(d.exceso_umbral ? [fila('Exceso sobre el umbral', pesos(d.exceso_umbral))] : []),
    fila('Tarifa aplicada', `${formatoPesos(d.tarifa_aplicada_porcentaje)} %`),
    fila('Retención del año', pesos(r.anual.retencion)),
    fila('Trasladable', pesos(r.anual.trasladable)),
    fila('Neto del año', pesos(r.anual.neto)),
    fila('Trasladable aplicada en esta respuesta', r.trasladable_aplicada_en_esta_respuesta ? 'Sí' : 'No')));
  const explic = f.explicaciones.map((x) => el('p', { class: 'nota' }, x.valor ? x.texto.replace('%v', formatoPesos(x.valor)) : x.texto));
  const totales = ['dividendos', 'retencion', 'trasladable', 'neto'].map((k) => r.anual[k]);
  const cuotas = el('table', {},
    el('thead', {}, el('tr', {}, ...['Cuota', 'Dividendos', 'Retención', 'Trasladable', 'Neto'].map((t) => el('th', { class: 'num' }, t)))),
    el('tbody', {}, ...r.cuotas.map((c) => el('tr', {}, el('td', { class: 'num' }, String(c.numero)),
      ...['dividendos', 'retencion', 'trasladable', 'neto'].map((k) => el('td', { class: 'num' }, pesos(c[k])))))),
    el('tfoot', {}, el('tr', { class: 'total' }, el('td', { class: 'num' }, 'Totales'), ...totales.map((v) => el('td', { class: 'num' }, pesos(v))))));
  const reglas = el('table', {}, el('thead', {}, el('tr', {}, el('th', {}, 'Regla'), el('th', {}, 'Descripción'), el('th', {}, 'Estado'), el('th', {}, 'Supuesto'))),
    el('tbody', {}, ...r.reglas_aplicadas.map((g) => el('tr', {}, el('td', {}, g.regla), el('td', {}, g.descripcion),
      el('td', {}, g.estado !== 'CONFIRMADA' || g.supuesto ? el('span', { class: 'senal' }, `⚠ ${g.estado}`) : g.estado), el('td', {}, g.supuesto ?? '')))));
  const incons = f.inconsistencias.length
    ? el('p', { class: 'alerta', role: 'alert' }, `Inconsistente: ${f.inconsistencias.map((i) => `${i.campo}${i.diferencia ? ` (diferencia ${formatoPesos(i.diferencia)})` : ''}`).join('; ')}. Los valores no se corrigen.`) : null;
  $('detalle').replaceChildren(
    el('h3', {}, `Accionista ${f.identificacion}${f.nombre ? ' · ' + f.nombre : ''} (fila ${f.fila})`),
    ...[incons, anual, ...explic, el('h4', {}, 'Cuotas'), cuotas, el('h4', {}, 'Reglas aplicadas'), reglas].filter(Boolean));
  $('vista_tabla').hidden = true; $('seccion_rechazos').hidden = true; $('vista_detalle').hidden = false;
}

$('v06').addEventListener('click', () => { // V-06: la tabla conserva búsqueda, filtros y orden
  vista.detalle = null;
  $('vista_detalle').hidden = true; $('vista_tabla').hidden = false; $('seccion_rechazos').hidden = false;
});

// ---- Rechazos (V-07, V-09) y exportación (V-08) ----
function pintarRechazos() {
  const lista = datos.rechazos;
  $('seccion_rechazos').hidden = lista.length === 0 || vista.detalle !== null;
  $('tabla_rechazos').tBodies[0].replaceChildren(...lista.map((r) => el('tr', {}, el('td', {}, String(r.fila)), el('td', {}, r.identificacion ?? ''),
    el('td', {}, { FORMULARIO: 'Formulario', SERVICIO: 'Servicio', TECNICO: 'Técnico' }[r.origen]), el('td', {}, r.columna ?? ''), el('td', {}, r.codigo), el('td', {}, r.motivo))));
}

async function bajar(ruta) {
  const r = await fetch(`/web/api/corridas/${encodeURIComponent(datos.id_corrida)}/${ruta}`);
  if (!r.ok) { $('mensaje').textContent = 'No se pudo generar el archivo; la corrida se conserva, puede reintentar'; return; } // AL-10
  const nombre = /filename="([^"]+)"/.exec(r.headers.get('content-disposition') || '')?.[1] ?? `${ruta}.xlsx`;
  const url = URL.createObjectURL(await r.blob());
  const a = el('a', { href: url, download: nombre });
  document.body.append(a); a.click(); a.remove(); URL.revokeObjectURL(url);
}
$('v08').addEventListener('click', () => bajar('exportacion'));
$('v09').addEventListener('click', () => bajar('rechazos'));
$('v10').addEventListener('click', async () => {
  if (!window.confirm('La corrida actual se perderá si no la exportó. ¿Continuar?')) return;
  await llamar(`/corridas/${encodeURIComponent(datos.id_corrida)}`, { metodo: 'DELETE' });
  location.href = '/carga.html';
});

cargar();
