// Pantalla de carga (HU-02): acciones A-01 a A-10.
import { llamar, sesion, el } from '/api.js';
import { validarParametros, CONCEPTOS } from '/static/validacion-parametros.js';
import { formatoPesos } from '/static/formato.js';

const $ = (id) => document.getElementById(id);
const formulario = $('formulario');
let lectura = null;     // respuesta de /web/api/lecturas (con id_lectura)
let corrida = null;     // última instantánea
let idCorrida = null;
let temporizador = null;

// ---- Parámetros ----
for (const { clave, nombre } of CONCEPTOS) {
  $('tarifas').append(el('label', {}, `Tarifa «${nombre}»`,
    el('input', { name: `tarifas.${clave}`, inputmode: 'decimal' }),
    el('span', { class: 'error', 'data-error': `tarifas.${clave}` })));
}

function leerFormulario() {
  const datos = { tarifas: {} };
  for (const campo of formulario.elements) {
    if (!campo.name) continue;
    if (campo.name.startsWith('tarifas.')) datos.tarifas[campo.name.slice(8)] = campo.value;
    else datos[campo.name] = campo.value;
  }
  return datos;
}

function mostrarErrores(errores) {
  for (const span of formulario.querySelectorAll('[data-error]')) {
    const msg = errores[span.dataset.error] || '';
    span.textContent = msg;
    const campo = formulario.elements[span.dataset.error];
    if (campo) campo.setAttribute('aria-invalid', msg ? 'true' : 'false');
  }
}

function actualizarFormaDividendo() {
  const forma = formulario.elements.forma_dividendo.value;
  for (const l of formulario.querySelectorAll('[data-solo]')) l.hidden = l.dataset.solo !== forma;
}

function actualizarUmbral() {
  const { uvt, umbral_uvt: u } = leerFormulario();
  const ok = /^[1-9]\d*$/.test(uvt || '') && /^[1-9]\d*$/.test(u || '');
  $('umbral_pesos').textContent = ok ? `Umbral en pesos: ${formatoPesos((BigInt(uvt) * BigInt(u)).toString())} (informativo)` : '';
}

const enCurso = () => corrida?.estado === 'EN_CURSO';

function evaluarEstado() {
  const requiereAval = Boolean(lectura?.requiere_cuotas_aval);
  $('cuotas_aval').hidden = !requiereAval;
  const { errores } = validarParametros(leerFormulario(), { requiereAval });
  const hayFilas = (lectura?.filas_validas?.length || 0) > 0;
  const bloqueado = enCurso();
  let motivo = '';
  if (bloqueado) motivo = 'Hay una corrida en curso';
  else if (!lectura) motivo = 'Cargue el archivo de accionistas';
  else if (!hayFilas) motivo = 'El archivo no tiene filas válidas';
  else if (Object.keys(errores).length) motivo = 'Corrija los parámetros marcados';
  $('a06').disabled = Boolean(motivo);
  $('a06').title = motivo;
  $('motivo_a06').textContent = motivo;
  for (const c of formulario.elements) c.disabled = bloqueado;
  $('a04').disabled = !lectura || bloqueado;
  $('a04').title = !lectura ? 'No hay un archivo cargado' : '';
  return errores;
}

// A-02: valida cada campo al salir de él (AL-16: cambiar un parámetro invalida la vista previa).
formulario.addEventListener('focusout', (e) => {
  if (!e.target.name) return;
  const { errores } = validarParametros(leerFormulario(), { requiereAval: Boolean(lectura?.requiere_cuotas_aval) });
  const claves = [e.target.name];
  const visibles = {};
  for (const k of claves) if (errores[k]) visibles[k] = errores[k];
  for (const span of formulario.querySelectorAll('[data-error]')) {
    if (span.dataset.error === e.target.name) span.textContent = visibles[e.target.name] || '';
  }
  e.target.setAttribute('aria-invalid', visibles[e.target.name] ? 'true' : 'false');
});
formulario.addEventListener('input', () => {
  actualizarFormaDividendo(); actualizarUmbral(); evaluarEstado();
  sessionStorage.setItem('parametros_distribucion', JSON.stringify(leerFormulario())); // Nueva carga conserva los parámetros
});
formulario.addEventListener('submit', (e) => e.preventDefault());

// ---- Archivo ----
function mostrarPrevia() {
  const rech = lectura.filas_rechazadas;
  $('vista_previa').hidden = false;
  $('resumen_previa').textContent = `${lectura.filas_validas.length} filas válidas y ${new Set(rech.map((r) => r.fila)).size} rechazadas de ${lectura.total_filas}.`;
  const cuerpo = $('tabla_rechazos_previa').tBodies[0];
  cuerpo.replaceChildren(...rech.map((r) => el('tr', {}, el('td', {}, String(r.fila)), el('td', {}, r.identificacion ?? ''),
    el('td', {}, r.columna), el('td', {}, r.codigo), el('td', {}, r.motivo))));
  $('tabla_rechazos_previa').hidden = rech.length === 0;
  $('a05').disabled = rech.length === 0;
  $('a05').title = rech.length === 0 ? 'No hay filas rechazadas' : '';
}

$('entrada_archivo').addEventListener('change', async (e) => {
  const archivo = e.target.files[0];
  if (!archivo) return;
  quitarArchivo(false);
  const datos = new FormData();
  datos.append('archivo', archivo, archivo.name);
  const r = await llamar('/lecturas', { metodo: 'POST', formData: datos });
  if (!r.ok) {
    $('rechazo_archivo').hidden = false;
    $('rechazo_archivo').textContent = `${r.datos?.codigo ?? ''} ${r.datos?.motivo ?? 'No se pudo leer el archivo'}`.trim();
    return evaluarEstado();
  }
  lectura = r.datos;
  mostrarPrevia();
  evaluarEstado();
});

function quitarArchivo(limpiar = true) {
  lectura = null;
  $('rechazo_archivo').hidden = true;
  $('vista_previa').hidden = true;
  if (limpiar) $('entrada_archivo').value = '';
}
$('a04').addEventListener('click', () => { quitarArchivo(); evaluarEstado(); }); // A-04: conserva los parámetros
$('a05').addEventListener('click', () => { descargar('/web/api/errores-carga', { id_lectura: lectura.id_lectura }, 'errores_carga.xlsx'); });

async function descargar(ruta, cuerpo, nombre) {
  const s = await sesion();
  const r = await fetch(ruta, { method: 'POST', headers: { 'content-type': 'application/json', 'x-csrf-token': s.csrf }, body: JSON.stringify(cuerpo) });
  if (!r.ok) return;
  const url = URL.createObjectURL(await r.blob());
  const a = el('a', { href: url, download: nombre });
  document.body.append(a); a.click(); a.remove(); URL.revokeObjectURL(url);
}

// ---- Corrida ----
$('a06').addEventListener('click', async () => {
  const errores = evaluarEstado();
  mostrarErrores(errores);
  if (Object.keys(errores).length) return;
  const r = await llamar('/corridas', { metodo: 'POST', cuerpo: { id_lectura: lectura.id_lectura, parametros: leerFormulario() } });
  if (!r.ok) {
    if (r.datos?.errores) mostrarErrores(r.datos.errores);
    $('mensaje_corrida').textContent = r.datos?.motivo ?? 'No se pudo iniciar la corrida';
    $('corrida').hidden = false;
    return;
  }
  idCorrida = r.datos.id_corrida;
  $('corrida').hidden = false;
  consultar();
});

async function consultar() {
  const r = await llamar(`/corridas/${idCorrida}`);
  if (!r.ok) return;
  corrida = r.datos;
  pintarCorrida();
  clearTimeout(temporizador);
  if (corrida.estado === 'EN_CURSO') temporizador = setTimeout(consultar, 1000);
}

function pintarCorrida() {
  const { avance, resumen, estado } = corrida;
  $('id_corrida').textContent = corrida.id_corrida;
  $('avance').max = Math.max(avance.total, 1);
  $('avance').value = avance.procesadas;
  $('texto_avance').textContent = `${avance.procesadas} de ${avance.total}`;
  const f = resumen.filas_por_estado;
  $('resumen_corrida').replaceChildren(...[
    ['Filas', f.total], ['Calculadas', f.calculadas], ['Rechazadas por el formulario', f.rechazadas_formulario],
    ['Rechazadas por el servicio', f.rechazadas_servicio], ['Errores técnicos', f.error_tecnico], ['Pendientes', f.pendientes],
    ['Dividendos', formatoPesos(resumen.totales.dividendos)], ['Retención en la fuente', formatoPesos(resumen.totales.retencion)],
    ['Trasladable', formatoPesos(resumen.totales.trasladable)], ['Neto a pagar', formatoPesos(resumen.totales.neto)],
  ].map(([t, v]) => el('div', { class: 'tarjeta' }, t, el('b', {}, String(v)))));
  const activa = estado === 'EN_CURSO';
  $('a07').disabled = !activa;
  $('a08').disabled = activa || (f.error_tecnico + f.pendientes === 0);
  $('a09').disabled = activa;
  $('a10').disabled = activa;
  $('mensaje_corrida').textContent = estado === 'DETENIDA'
    ? 'El servicio falló en varias llamadas seguidas: las filas no procesadas quedan pendientes y se pueden reintentar.'
    : estado === 'CANCELADA' ? 'Corrida cancelada: las respuestas recibidas se conservan.' : '';
  evaluarEstado();
}

$('a07').addEventListener('click', async () => { await llamar(`/corridas/${idCorrida}/cancelacion`, { metodo: 'POST' }); consultar(); });
$('a08').addEventListener('click', async () => {
  const r = await llamar(`/corridas/${idCorrida}/reintento`, { metodo: 'POST' });
  if (!r.ok) $('mensaje_corrida').textContent = r.datos?.motivo ?? 'No se pudo reintentar';
  consultar();
});
$('a09').addEventListener('click', () => { window.location.href = `/resultado.html?corrida=${encodeURIComponent(idCorrida)}`; });
$('a10').addEventListener('click', async () => {
  if (!window.confirm('La corrida actual se perderá si no la exportó. ¿Continuar?')) return;
  await llamar(`/corridas/${idCorrida}`, { metodo: 'DELETE' });
  corrida = null; idCorrida = null; $('corrida').hidden = true; quitarArchivo(); evaluarEstado(); // conserva los parámetros
});

// AL-15: advertencia al salir durante la corrida.
window.addEventListener('beforeunload', (e) => { if (enCurso()) { e.preventDefault(); e.returnValue = ''; } });

function restaurarParametros() {
  const guardado = sessionStorage.getItem('parametros_distribucion');
  if (!guardado) return;
  const datos = JSON.parse(guardado);
  for (const campo of formulario.elements) {
    if (!campo.name) continue;
    const v = campo.name.startsWith('tarifas.') ? datos.tarifas?.[campo.name.slice(8)] : datos[campo.name];
    if (v !== undefined) campo.value = v;
  }
}
restaurarParametros();
actualizarFormaDividendo();
actualizarUmbral();
evaluarEstado();
