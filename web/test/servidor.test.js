import test from 'node:test';
import assert from 'node:assert/strict';
import { crearApp } from '../src/servidor.js';
import { leerConfig } from '../src/config.js';
import { FORMULARIO_DEMO, iniciarServicioSimulado } from './servicio-simulado.js';

async function levantar(opciones = {}) {
  const servicio = await iniciarServicioSimulado(opciones.servicio);
  const logs = [];
  const config = { ...leerConfig({ RETENCION_API_URL: servicio.url }), concurrencia: 2, ...opciones.config };
  const app = crearApp({ config, registrar: (e, d) => logs.push(JSON.stringify({ e, d })) });
  const web = await new Promise((ok) => { const s = app.listen(0, '127.0.0.1', () => ok(s)); });
  const base = `http://127.0.0.1:${web.address().port}`;
  let cookie = '';
  let csrf = '';
  const pedir = async (ruta, init = {}) => {
    const r = await fetch(base + ruta, { ...init, headers: { cookie, ...(init.headers || {}) }, redirect: 'manual' });
    const sc = r.headers.get('set-cookie');
    if (sc) cookie = sc.split(';')[0];
    return r;
  };
  const sesion = await (await pedir('/web/api/sesion')).json();
  csrf = sesion.csrf;
  const post = (ruta, cuerpo, tokenCsrf = csrf) => pedir(ruta, { method: 'POST', headers: { 'content-type': 'application/json', 'x-csrf-token': tokenCsrf }, body: JSON.stringify(cuerpo) });
  const cerrar = async () => { web.closeAllConnections(); web.close(); await servicio.cerrar(); };
  return { base, pedir, post, servicio, logs, cerrar, app, csrf: () => csrf };
}

async function subirArchivo(t) {
  const datos = new FormData();
  datos.append('archivo', new Blob([Buffer.from('contenido xlsx simulado')]), 'accionistas.xlsx');
  const r = await t.pedir('/web/api/lecturas', { method: 'POST', headers: { 'x-csrf-token': t.csrf() }, body: datos });
  return { r, json: await r.json() };
}

async function esperarFin(t, id) {
  for (let i = 0; i < 100; i += 1) {
    const s = await (await t.pedir(`/web/api/corridas/${id}`)).json();
    if (s.estado !== 'EN_CURSO') return s;
    await new Promise((ok) => setTimeout(ok, 20));
  }
  throw new Error('La corrida no terminó');
}

test('Seguridad SG-04: cookie HttpOnly SameSite=Strict y rechazo de envíos sin token', async () => {
  const t = await levantar();
  try {
    const r = await fetch(`${t.base}/web/api/sesion`);
    assert.match(r.headers.get('set-cookie'), /HttpOnly; SameSite=Strict/);
    const sinToken = await t.pedir('/web/api/corridas', { method: 'POST', headers: { 'content-type': 'application/json' }, body: '{}' });
    assert.equal(sinToken.status, 403);
    assert.equal((await sinToken.json()).codigo, 'WEB-403');
  } finally { await t.cerrar(); }
});

test('CA-01 HU-02 / A-01: la plantilla se descarga del servicio', async () => {
  const t = await levantar();
  try {
    const r = await t.pedir('/web/api/plantilla');
    assert.equal(r.status, 200);
    assert.match(r.headers.get('content-disposition'), /plantilla_accionistas_v1\.xlsx/);
  } finally { await t.cerrar(); }
});

test('CA-04 HU-02: la lectura reenvía el archivo y devuelve la vista previa (7 válidas, 1 rechazada)', async () => {
  const t = await levantar();
  try {
    const { r, json } = await subirArchivo(t);
    assert.equal(r.status, 200);
    assert.equal(json.filas_validas.length, 7);
    assert.equal(json.filas_rechazadas[0].identificacion, 'ID-0007');
    const reenviado = t.servicio.peticiones.find((p) => p.ruta.endsWith('/archivos/lecturas'));
    assert.match(reenviado.tipo, /^multipart\/form-data/);
    assert.ok(reenviado.cuerpo.includes('contenido xlsx simulado'));
  } finally { await t.cerrar(); }
});

test('CA-14 HU-02: un archivo mayor al máximo se rechaza completo sin llamar al servicio', async () => {
  const t = await levantar({ config: { tamanoMaximoBytes: 10 } });
  try {
    const datos = new FormData();
    datos.append('archivo', new Blob([Buffer.alloc(200 * 1024)]), 'grande.xlsx');
    const r = await t.pedir('/web/api/lecturas', { method: 'POST', headers: { 'x-csrf-token': t.csrf() }, body: datos });
    assert.equal(r.status, 413);
    assert.equal((await r.json()).codigo, 'ARC-003');
    assert.equal(t.servicio.peticiones.filter((p) => p.ruta.includes('lecturas')).length, 0);
  } finally { await t.cerrar(); }
});

test('Corrida completa: A-06, resumen CA-07, exportación V-08 y rechazos V-09', async () => {
  const t = await levantar();
  try {
    const { json: lectura } = await subirArchivo(t);
    const inicio = await t.post('/web/api/corridas', { id_lectura: lectura.id_lectura, parametros: FORMULARIO_DEMO });
    assert.equal(inicio.status, 202);
    const { id_corrida } = await inicio.json();
    const s = await esperarFin(t, id_corrida);
    assert.equal(s.estado, 'TERMINADA');
    assert.deepEqual(s.resumen.filas_por_estado, { total: 8, calculadas: 6, rechazadas_formulario: 1, rechazadas_servicio: 1, error_tecnico: 0, pendientes: 0 });
    assert.equal(s.resumen.totales.neto, '1969473805');
    assert.equal(s.datos_sinteticos, true);
    assert.equal(t.servicio.peticiones.filter((p) => p.ruta === '/api/v1/calculos').length, 7);

    const actual = await (await t.pedir('/web/api/corridas/actual')).json();
    assert.equal(actual.id_corrida, id_corrida);

    const exp = await t.pedir(`/web/api/corridas/${id_corrida}/exportacion`);
    assert.equal(exp.status, 200);
    assert.match(exp.headers.get('content-disposition'), new RegExp(`resultado_corrida_${id_corrida}\\.xlsx`));
    const cuerpoExp = JSON.parse(t.servicio.peticiones.find((p) => p.ruta.endsWith('/exportaciones')).cuerpo);
    assert.equal(cuerpoExp.filas.length, 8);
    assert.equal(cuerpoExp.datos_sinteticos, true);

    const rech = await t.pedir(`/web/api/corridas/${id_corrida}/rechazos`);
    assert.equal(rech.status, 200);
    const cuerpoRech = JSON.parse(t.servicio.peticiones.find((p) => p.ruta.endsWith('/archivos/rechazos')).cuerpo);
    assert.equal(cuerpoRech.rechazos.length, 2);

    const err = await t.post('/web/api/errores-carga', { id_lectura: lectura.id_lectura });
    assert.equal(err.status, 200);
  } finally { await t.cerrar(); }
});

test('CA-12 HU-02: los logs de la corrida no traen identificaciones ni valores', async () => {
  const t = await levantar();
  try {
    const { json: lectura } = await subirArchivo(t);
    const { id_corrida } = await (await t.post('/web/api/corridas', { id_lectura: lectura.id_lectura, parametros: FORMULARIO_DEMO })).json();
    await esperarFin(t, id_corrida);
    const texto = t.logs.join('\n');
    assert.ok(t.logs.length > 0);
    assert.ok(!/ID-000\d/.test(texto) && !/\d{6,}/.test(texto.replaceAll(id_corrida, '')));
  } finally { await t.cerrar(); }
});

test('AL-01 HU-02: parámetros inválidos no inician la corrida y se devuelven por campo', async () => {
  const t = await levantar();
  try {
    const { json: lectura } = await subirArchivo(t);
    const r = await t.post('/web/api/corridas', { id_lectura: lectura.id_lectura, parametros: { ...FORMULARIO_DEMO, uvt: '' } });
    assert.equal(r.status, 422);
    assert.equal((await r.json()).errores.uvt, 'Ingrese el valor de la UVT de la distribución');
    assert.equal(t.servicio.peticiones.filter((p) => p.ruta === '/api/v1/calculos').length, 0);
  } finally { await t.cerrar(); }
});

test('AL-01 HU-03: sin corrida en la sesión no hay resultados', async () => {
  const t = await levantar();
  try {
    const r = await t.pedir('/web/api/corridas/actual');
    assert.equal(r.status, 404);
    assert.equal((await r.json()).motivo, 'No hay resultados para mostrar');
  } finally { await t.cerrar(); }
});

test('PRE-05 HU-02: con el servicio caído la corrida no inicia (503)', async () => {
  const t = await levantar();
  try {
    const { json: lectura } = await subirArchivo(t);
    await t.servicio.cerrar();
    const r = await t.post('/web/api/corridas', { id_lectura: lectura.id_lectura, parametros: FORMULARIO_DEMO });
    assert.equal(r.status, 503);
  } finally { await t.cerrar(); }
});

test('V-10 / A-10: nueva carga descarta la corrida de la sesión', async () => {
  const t = await levantar();
  try {
    const { json: lectura } = await subirArchivo(t);
    const { id_corrida } = await (await t.post('/web/api/corridas', { id_lectura: lectura.id_lectura, parametros: FORMULARIO_DEMO })).json();
    await esperarFin(t, id_corrida);
    const r = await t.pedir(`/web/api/corridas/${id_corrida}`, { method: 'DELETE', headers: { 'x-csrf-token': t.csrf() } });
    assert.equal(r.status, 204);
    assert.equal((await t.pedir(`/web/api/corridas/${id_corrida}`)).status, 404);
  } finally { await t.cerrar(); }
});

test('Las pantallas estáticas y los módulos compartidos se sirven', async () => {
  const t = await levantar();
  try {
    for (const ruta of ['/carga.html', '/resultado.html', '/static/formato.js', '/static/validacion-parametros.js', '/vendor/decimal.mjs', '/api.js']) {
      assert.equal((await t.pedir(ruta)).status, 200, ruta);
    }
    assert.equal((await t.pedir('/')).status, 302);
  } finally { await t.cerrar(); }
});
