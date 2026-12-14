// Utilidades del navegador: sesión anónima, token contra envíos falsificados y llamadas a /web/api.
let datosSesion = null;

export async function sesion() {
  datosSesion ??= await (await fetch('/web/api/sesion')).json();
  return datosSesion;
}

export async function llamar(ruta, { metodo = 'GET', cuerpo, formData } = {}) {
  const s = await sesion();
  const opciones = { method: metodo, headers: { 'x-csrf-token': s.csrf } };
  if (cuerpo !== undefined) {
    opciones.headers['content-type'] = 'application/json';
    opciones.body = JSON.stringify(cuerpo);
  }
  if (formData) opciones.body = formData;
  const r = await fetch(`/web/api${ruta}`, opciones);
  const tipo = r.headers.get('content-type') || '';
  const datos = tipo.includes('json') ? await r.json() : null;
  return { ok: r.ok, status: r.status, datos };
}

export function el(etiqueta, atributos = {}, ...hijos) {
  const nodo = document.createElement(etiqueta);
  for (const [k, v] of Object.entries(atributos)) {
    if (k === 'class') nodo.className = v;
    else if (k.startsWith('on')) nodo.addEventListener(k.slice(2), v);
    else if (v !== false && v !== undefined) nodo.setAttribute(k, v === true ? '' : v);
  }
  for (const h of hijos.flat()) if (h !== null && h !== undefined) nodo.append(h);
  return nodo;
}

export const ETIQUETA_ESTADO = {
  CALCULADO: 'Calculado', RECHAZADO_FORMULARIO: 'Rechazado por el formulario', RECHAZADO_SERVICIO: 'Rechazado por el servicio',
  ERROR_TECNICO: 'Error técnico', PENDIENTE: 'Pendiente',
};
export const ETIQUETA_TIPO = {
  JURIDICA_DOMICILIADA: 'Juridica Domiciliado', JURIDICA_NO_DOMICILIADA: 'Juridica No Domiciliado',
  NATURAL_DOMICILIADA: 'Natural Domiciliado', NATURAL_NO_DOMICILIADA: 'Natural No Domiciliado',
};
export const ETIQUETA_CONCEPTO = {
  EXENTO_POR_NORMA: 'Exento por norma', GRUPO_EMPRESARIAL: 'Grupo Empresarial', CONCEPTO_7_5: '7,5%',
  CONCEPTO_10: '10%', MAYOR_300_UVT_10: '>300 UVT - 10%', GRUPO_AVAL: 'Grupo Aval',
};
