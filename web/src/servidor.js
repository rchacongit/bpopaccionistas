// W-01: servidor Express. Pantallas estáticas, sesión anónima (cookie HttpOnly, SameSite=Strict), protección
// contra envíos falsificados y rutas internas /web/api/... (sección 6 de la ARQ-01). Sin autenticación (SG-02).
import { randomUUID, randomBytes, timingSafeEqual } from 'node:crypto';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import express from 'express';
import { leerConfig } from './config.js';
import { crearCliente } from './cliente-servicio.js';
import { Corrida, ServicioNoDisponible } from './corridas.js';
import { CONCEPTOS, validarParametros } from './validacion-parametros.js';

const aqui = path.dirname(fileURLToPath(import.meta.url));
const publico = path.join(aqui, '..', 'public');
const decimalMjs = path.join(aqui, '..', 'node_modules', 'decimal.js', 'decimal.mjs');

const problema = (res, status, codigo, motivo) =>
  res.status(status).type('application/problem+json').json({ type: `urn:retencion-fuente:problema:${codigo}`, title: motivo, status, codigo, motivo });

function leerCookie(req, nombre) {
  const c = req.headers.cookie || '';
  for (const parte of c.split(';')) {
    const [k, ...v] = parte.trim().split('=');
    if (k === nombre) return v.join('=');
  }
  return null;
}

function igualesSeguro(a, b) {
  const x = Buffer.from(String(a ?? ''));
  const y = Buffer.from(String(b ?? ''));
  return x.length === y.length && timingSafeEqual(x, y);
}

export function crearApp({ config = leerConfig(), cliente, registrar = () => {}, reloj = () => new Date() } = {}) {
  cliente ??= crearCliente({ urlBase: config.urlServicio, tiempoEsperaMs: config.tiempoEsperaMs });
  const sesiones = new Map(); // ADR-07: la corrida vive en memoria, ligada a la sesión.
  const app = express();
  app.disable('x-powered-by');

  const limpiarSesiones = () => {
    const limite = Date.now() - config.sesionMinutos * 60_000;
    for (const [id, s] of sesiones) if (s.ultimoUso < limite) sesiones.delete(id);
  };

  // Sesión anónima: solo liga la corrida a la página (SG-04).
  app.use((req, res, next) => {
    limpiarSesiones();
    let id = leerCookie(req, 'sid');
    let sesion = id && sesiones.get(id);
    if (!sesion) {
      id = randomUUID();
      sesion = { csrf: randomBytes(24).toString('hex'), lecturas: new Map(), corridas: new Map(), ultimoUso: Date.now() };
      sesiones.set(id, sesion);
      res.setHeader('Set-Cookie', `sid=${id}; HttpOnly; SameSite=Strict; Path=/`);
    }
    sesion.ultimoUso = Date.now();
    req.sesion = sesion;
    next();
  });

  // Token contra envíos falsificados en las rutas que cambian estado (SG-04).
  app.use('/web/api', (req, res, next) => {
    if (['GET', 'HEAD'].includes(req.method)) return next();
    if (!igualesSeguro(req.headers['x-csrf-token'], req.sesion.csrf)) {
      return problema(res, 403, 'WEB-403', 'Envío no válido: recargue la página e intente de nuevo');
    }
    next();
  });

  app.get('/vendor/decimal.mjs', (req, res) => res.sendFile(decimalMjs));
  for (const archivo of ['formato.js', 'validacion-parametros.js']) {
    app.get(`/static/${archivo}`, (req, res) => res.sendFile(path.join(aqui, archivo)));
  }
  app.use(express.static(publico, { index: false }));
  app.get('/', (req, res) => res.redirect('/carga.html'));

  app.get('/web/api/sesion', (req, res) => {
    res.json({ csrf: req.sesion.csrf, datos_sinteticos: true, conceptos: CONCEPTOS, tamano_maximo_bytes: config.tamanoMaximoBytes });
  });

  // A-01
  app.get('/web/api/plantilla', async (req, res) => {
    try {
      const r = await cliente.plantilla();
      if (r.status !== 200) return problema(res, 502, 'TEC-001', 'No se pudo obtener la plantilla');
      res.setHeader('Content-Disposition', 'attachment; filename="plantilla_accionistas_v1.xlsx"');
      res.type(r.tipo).send(r.cuerpo);
    } catch {
      problema(res, 503, 'TEC-001', 'El servicio de retención no está disponible');
    }
  });

  // A-03: reenvía el archivo al servicio, que lo lee en memoria; el archivo no se guarda.
  app.post('/web/api/lecturas',
    express.raw({ type: () => true, limit: config.tamanoMaximoBytes + 64 * 1024 }),
    async (req, res) => {
      try {
        const r = await cliente.lecturas(req.body, req.headers['content-type']);
        if (r.status === 200) {
          const idLectura = randomUUID();
          req.sesion.lecturas.set(idLectura, r.json);
          return res.json({ id_lectura: idLectura, ...r.json });
        }
        return res.status(r.status).type('application/problem+json').json(r.json);
      } catch {
        problema(res, 503, 'TEC-001', 'El servicio de retención no está disponible');
      }
    });

  // A-05
  app.post('/web/api/errores-carga', express.json(), async (req, res) => {
    const lectura = req.sesion.lecturas.get(req.body?.id_lectura);
    if (!lectura || lectura.filas_rechazadas.length === 0) return problema(res, 422, 'WEB-422', 'No hay errores de carga para descargar');
    await entregarXlsx(res, () => cliente.generarXlsx('errores-carga', { filas_rechazadas: lectura.filas_rechazadas }), 'errores_carga.xlsx');
  });

  // A-06
  app.post('/web/api/corridas', express.json(), async (req, res) => {
    const lectura = req.sesion.lecturas.get(req.body?.id_lectura);
    if (!lectura) return problema(res, 422, 'WEB-422', 'Cargue primero el archivo de accionistas');
    if (lectura.filas_validas.length === 0) return problema(res, 422, 'WEB-422', 'El archivo no tiene filas válidas para calcular');
    const { errores, parametros } = validarParametros(req.body?.parametros, {
      anioActual: reloj().getFullYear(), requiereAval: lectura.requiere_cuotas_aval,
    });
    if (!parametros) return res.status(422).type('application/problem+json').json({
      type: 'urn:retencion-fuente:problema:RET-002', title: 'Parámetros no válidos', status: 422,
      codigo: 'RET-002', motivo: 'Corrija los parámetros de la distribución', errores,
    });
    const corrida = new Corrida({ parametros, lectura, cliente, concurrencia: config.concurrencia, reloj, registrar });
    try {
      await corrida.iniciar();
    } catch (e) {
      if (e instanceof ServicioNoDisponible) return problema(res, 503, 'TEC-001', e.message);
      throw e;
    }
    req.sesion.corridas.set(corrida.id, corrida);
    req.sesion.corridaActual = corrida.id;
    res.status(202).json({ id_corrida: corrida.id });
  });

  const obtener = (req, res) => {
    const c = req.sesion.corridas.get(req.params.id);
    if (!c) problema(res, 404, 'WEB-404', 'No hay resultados para mostrar'); // AL-01 de la HU-03
    return c;
  };

  app.get('/web/api/corridas/actual', (req, res) => {
    const c = req.sesion.corridas.get(req.sesion.corridaActual);
    if (!c) return problema(res, 404, 'WEB-404', 'No hay resultados para mostrar');
    res.json(c.instantanea());
  });
  app.get('/web/api/corridas/:id', (req, res) => {
    const c = obtener(req, res);
    if (c) res.json(c.instantanea());
  });
  app.post('/web/api/corridas/:id/cancelacion', (req, res) => {
    const c = obtener(req, res);
    if (!c) return;
    c.cancelar();
    res.status(202).json({ id_corrida: c.id });
  });
  app.post('/web/api/corridas/:id/reintento', async (req, res) => {
    const c = obtener(req, res);
    if (!c) return;
    if (c.estado === 'EN_CURSO') return problema(res, 409, 'WEB-409', 'La corrida sigue en curso');
    try {
      await c.reintentar();
      res.status(202).json({ id_corrida: c.id });
    } catch (e) {
      if (e instanceof ServicioNoDisponible) return problema(res, 503, 'TEC-001', e.message);
      throw e;
    }
  });
  // A-10 / V-10: descarta la corrida y la lectura; los parámetros los conserva el navegador.
  app.delete('/web/api/corridas/:id', (req, res) => {
    req.sesion.corridas.delete(req.params.id);
    req.sesion.lecturas.clear();
    res.status(204).end();
  });

  // V-08
  app.get('/web/api/corridas/:id/exportacion', async (req, res) => {
    const c = obtener(req, res);
    if (!c) return;
    if (c.estado === 'EN_CURSO') return problema(res, 409, 'WEB-409', 'La corrida sigue en curso');
    await entregarXlsx(res, () => cliente.generarXlsx('exportaciones', c.paraExportar()), `resultado_corrida_${c.id}.xlsx`);
  });
  // V-09
  app.get('/web/api/corridas/:id/rechazos', async (req, res) => {
    const c = obtener(req, res);
    if (!c) return;
    if (c.rechazos().length === 0) return problema(res, 422, 'WEB-422', 'La corrida no tiene rechazos ni errores');
    await entregarXlsx(res, () => cliente.generarXlsx('rechazos', c.paraRechazos()), `rechazos_corrida_${c.id}.xlsx`);
  });

  async function entregarXlsx(res, generar, nombre) {
    try {
      const r = await generar();
      if (r.status !== 200) return res.status(r.status >= 500 ? 502 : r.status).type('application/problem+json').json({
        type: 'urn:retencion-fuente:problema:' + r.codigo, title: r.motivo, status: r.status, codigo: r.codigo, motivo: r.motivo,
      });
      res.setHeader('Content-Disposition', `attachment; filename="${nombre}"`);
      res.type(r.tipo).send(r.cuerpo);
    } catch {
      problema(res, 503, 'TEC-001', 'El servicio de retención no está disponible'); // AL-10 de la HU-03
    }
  }

  // Archivo demasiado grande u otro error de cuerpo.
  app.use((err, req, res, next) => {
    if (res.headersSent) return next(err);
    if (err.type === 'entity.too.large') return problema(res, 413, 'ARC-003', 'El archivo supera el tamaño máximo permitido');
    if (err.type === 'entity.parse.failed') return problema(res, 400, 'SOL-001', 'El cuerpo no es JSON válido');
    registrar('error_interno', { tipo: err.name });
    return problema(res, 500, 'TEC-002', 'Error interno controlado');
  });

  app.sesiones = sesiones;
  return app;
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  const config = leerConfig();
  const registrar = (evento, datos) => console.log(JSON.stringify({ evento, ...datos }));
  crearApp({ config, registrar }).listen(config.puerto, config.host, () => {
    registrar('web_iniciada', { puerto: config.puerto });
  });
}
