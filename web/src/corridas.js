// W-04: orquestador de corridas. Una llamada al servicio por accionista válido (ADR-09, RF-02 de la HU-02),
// con concurrencia limitada, avance, cancelación y reintento (A-06 a A-08). La corrida vive en memoria.
import { randomUUID } from 'node:crypto';
import { construirResumen, explicaciones, reglasNoConfirmadas, verificarResultado } from './resumen.js';

export class ServicioNoDisponible extends Error {}

const MAX_FALLOS_SEGUIDOS = 3; // AL-14 de la HU-02

function generarIdCorrida(ahora) {
  const f = ahora.toISOString().slice(0, 10).replaceAll('-', '');
  return `CORRIDA-${f}-${randomUUID().slice(0, 8).toUpperCase()}`;
}

const sinIndefinidos = (o) => Object.fromEntries(Object.entries(o).filter(([, v]) => v !== undefined));

export class Corrida {
  // lectura: respuesta de POST /archivos/lecturas (filas_validas y filas_rechazadas).
  constructor({ parametros, lectura, cliente, concurrencia = 4, reloj = () => new Date(), registrar = () => {} }) {
    this.cliente = cliente;
    this.concurrencia = concurrencia;
    this.registrar = registrar;
    this.parametros = parametros;
    this.fechaHora = reloj();
    this.id = generarIdCorrida(this.fechaHora);
    this.estado = 'EN_CURSO';
    this.cancelada = false;
    this.detenida = false;
    this.fallosSeguidos = 0;
    this.activa = null;
    this.rechazosLectura = lectura.filas_rechazadas || [];

    const filas = new Map();
    for (const r of this.rechazosLectura) {
      if (!filas.has(r.fila)) {
        filas.set(r.fila, sinIndefinidos({
          fila: r.fila, identificacion: r.identificacion, estado: 'RECHAZADO_FORMULARIO',
          columna: r.columna, codigo: r.codigo, motivo: r.motivo,
        }));
      }
    }
    for (const v of lectura.filas_validas || []) {
      filas.set(v.fila, { ...v, estado: 'PENDIENTE' });
    }
    this.filas = [...filas.values()].sort((a, b) => a.fila - b.fila);
  }

  get porProcesar() {
    return this.filas.filter((f) => f.estado === 'PENDIENTE' || f.estado === 'ERROR_TECNICO');
  }

  // A-06: comprueba el servicio (PRE-05 / AL-14) y arranca. La ejecución sigue en segundo plano; `activa` es su promesa (para pruebas).
  async iniciar() {
    if (!(await this.cliente.salud())) throw new ServicioNoDisponible('El servicio de retención no está disponible');
    this.#ejecutar(this.filas.filter((f) => f.estado === 'PENDIENTE'));
  }

  // A-08: solo filas con error técnico o pendientes, con los mismos parámetros e identificador de corrida.
  async reintentar() {
    if (this.estado === 'EN_CURSO') throw new Error('La corrida sigue en curso');
    if (!(await this.cliente.salud())) throw new ServicioNoDisponible('El servicio de retención no está disponible');
    this.cancelada = false;
    this.#ejecutar(this.porProcesar);
  }

  // A-07: no se envían más solicitudes; las respuestas recibidas se conservan.
  cancelar() {
    if (this.estado !== 'EN_CURSO') return;
    this.cancelada = true;
  }

  #solicitud(fila) {
    return {
      id_corrida: this.id,
      distribucion: { ...this.parametros },
      // El nombre nunca va al cálculo (SG-06 de la ARQ-01).
      accionista: {
        identificacion: fila.identificacion,
        numero_acciones: fila.numero_acciones,
        tipo_contribuyente: fila.tipo_contribuyente,
        concepto_retencion: fila.concepto_retencion,
        trasladable_ya_aplicada: fila.trasladable_ya_aplicada,
      },
    };
  }

  #ejecutar(objetivo) {
    this.estado = 'EN_CURSO';
    this.fallosSeguidos = 0;
    this.detenida = false;
    const cola = [...objetivo];
    for (const f of cola) {
      f.estado = 'PENDIENTE';
      delete f.codigo; delete f.motivo; delete f.resultado;
    }
    const trabajador = async () => {
      while (!this.cancelada && !this.detenida && cola.length > 0) {
        const fila = cola.shift();
        const r = await this.cliente.calcular(this.#solicitud(fila));
        if (r.tipo === 'ok') {
          this.fallosSeguidos = 0;
          fila.estado = 'CALCULADO';
          fila.resultado = r.resultado;
        } else if (r.tipo === 'rechazo') {
          this.fallosSeguidos = 0;
          fila.estado = 'RECHAZADO_SERVICIO';
          fila.codigo = r.codigo;
          fila.motivo = r.motivo;
        } else {
          fila.estado = 'ERROR_TECNICO';
          fila.codigo = r.codigo;
          fila.motivo = r.motivo;
          this.fallosSeguidos += 1;
          if (this.fallosSeguidos >= MAX_FALLOS_SEGUIDOS) this.detenida = true; // AL-14
        }
        // Sin identificaciones, nombres ni valores en los logs (CA-12, RNF-11).
        this.registrar('solicitud_procesada', { id_corrida: this.id, estado: fila.estado, codigo: fila.codigo });
      }
    };
    const n = Math.min(this.concurrencia, Math.max(cola.length, 1));
    this.activa = Promise.all(Array.from({ length: n }, trabajador)).then(() => {
      this.estado = this.cancelada ? 'CANCELADA' : this.detenida ? 'DETENIDA' : 'TERMINADA';
      this.registrar('corrida_finalizada', { id_corrida: this.id, estado: this.estado });
    });
    return this.activa;
  }

  // Estado completo para la pantalla (HU-02 resumen y HU-03 visualización). Montos como texto.
  instantanea() {
    const enCurso = this.estado === 'EN_CURSO';
    const { resumen, cobertura, alertas } = construirResumen(this.filas, this.parametros, { enCurso });
    const filas = this.filas.map((f) => {
      if (f.estado !== 'CALCULADO') return { ...f };
      return {
        ...f,
        reglas_no_confirmadas: reglasNoConfirmadas(f.resultado),
        inconsistencias: verificarResultado(f.resultado),
        explicaciones: explicaciones(f),
      };
    });
    const procesadas = this.filas.filter((f) => f.estado !== 'PENDIENTE').length;
    return {
      id_corrida: this.id,
      fecha_hora_corrida: this.fechaHora.toISOString(),
      estado: this.estado,
      datos_sinteticos: true,
      avance: { procesadas, total: this.filas.length },
      parametros: this.parametros,
      incluye_nombre: this.filas.some((f) => f.nombre !== undefined),
      filas,
      resumen,
      cobertura,
      alertas,
      rechazos: this.rechazos(),
    };
  }

  // Rechazos y errores (V-07, V-09): sin valores monetarios ni nombres.
  rechazos() {
    const lista = this.rechazosLectura.map((r) => sinIndefinidos({
      fila: r.fila, identificacion: r.identificacion, origen: 'FORMULARIO', columna: r.columna, codigo: r.codigo, motivo: r.motivo,
    }));
    for (const f of this.filas) {
      if (f.estado === 'RECHAZADO_SERVICIO') lista.push({ fila: f.fila, identificacion: f.identificacion, origen: 'SERVICIO', codigo: f.codigo, motivo: f.motivo });
      if (f.estado === 'ERROR_TECNICO') lista.push({ fila: f.fila, identificacion: f.identificacion, origen: 'TECNICO', codigo: f.codigo, motivo: f.motivo });
    }
    return lista.sort((a, b) => a.fila - b.fila).map(sinIndefinidos);
  }

  // Cuerpo de POST /archivos/exportaciones (esquema Corrida del contrato).
  paraExportar() {
    const s = this.instantanea();
    const filas = this.filas.map((f) => sinIndefinidos({
      fila: f.fila, identificacion: f.identificacion, nombre: f.nombre, numero_acciones: f.numero_acciones,
      tipo_contribuyente: f.tipo_contribuyente, concepto_retencion: f.concepto_retencion, estado: f.estado,
      columna: f.columna, codigo: f.codigo, motivo: f.motivo, resultado: f.resultado,
    }));
    return {
      id_corrida: this.id,
      fecha_hora_corrida: this.fechaHora.toISOString(),
      datos_sinteticos: true,
      parametros: this.parametros,
      filas,
      resumen: { filas_por_estado: s.resumen.filas_por_estado, totales: s.resumen.totales },
      cobertura: s.cobertura,
    };
  }

  paraRechazos() {
    return { id_corrida: this.id, datos_sinteticos: true, rechazos: this.rechazos() };
  }
}
