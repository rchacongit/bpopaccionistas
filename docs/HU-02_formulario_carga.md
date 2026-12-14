# HU-02 Demo v0.4 – Cargar el archivo de accionistas y solicitar el cálculo de retención

Módulo Accionistas, Banco Popular · Demo v0.4 · 2026-12-14 · Analista de Negocios

Versión para Kora y la Fábrica Smart: cifras sintéticas y sin nombres de personas. Los valores del Excel de ejemplo de Contabilidad están anonimizados en el slot `hu_01_excel_ejemplo_dividendos` de Kora, no en este documento.

Alcance de la demo: esta HU agrega al servicio de la HU-01 un formulario para cargar varios accionistas desde un archivo y solicitar su cálculo. No cambia el contrato del servicio. Lo que aún no está definido se deja como supuesto, declarado en la sección 14; en un desarrollo real, todos esos temas deben definirse antes de iniciar cualquier desarrollo.

Cambios frente a la v0.3, con las respuestas del 14 de diciembre de 2026: la retención se descuenta mes a mes, así que el formulario ya no pregunta el momento del descuento (cambian R29, SD-03, el diccionario de datos y un hallazgo); por ahora no se despliega en el banco (cambian PRQ-06, RNF-07, RNF-09 y PA-07); y la demo no tiene autenticación (se retiran PRE-01 y AL-12; cambian el flujo, CA-12, RNF-03 y la salida, que ya no lleva el campo usuaria).

Cambios de la v0.3 frente a la v0.2: la demo se despliega y se ejecuta en una MacBook Pro, sin WebLogic ni LDAP, según la arquitectura ARQ-01 (slot `arquitectura_solucion` del nodo Architecture). Cambian PRE-01, PRQ-06, RNF-03, RNF-07, PA-07 y SD-04. Se precisa que el nombre del accionista no va al cálculo, pero pasa en memoria por la lectura del archivo y la exportación (diccionario de datos, CA-22, POST-07, RNF-04 y SD-08). PA-04 queda respondida por el borrador 0.1.0 del contrato OpenAPI.

Cambios de la v0.2 frente a la v0.1: catálogo de acciones de la usuaria (sección 5), diccionario de datos y plantilla alineada con el Excel de ejemplo de Contabilidad (sección 7), criterios CA-16 a CA-22, caso de referencia con el Excel (sección 11), hallazgos y preguntas del Excel (sección 12) y supuestos SD-09 y SD-10.

## 1. Historia de usuario

Esta HU cubre la entrada de datos de la demo: cargar el archivo de accionistas de una distribución, registrar sus parámetros y pedir el cálculo al servicio de la HU-01.

**Como** usuaria funcional del área de Accionistas de Banco Popular,

**quiero** cargar en un formulario el archivo con los accionistas de una distribución, registrar los parámetros de esa distribución y solicitar el cálculo al servicio de retención,

**para** obtener en un solo paso la retención en la fuente, la retención trasladable y el neto a pagar de todos los accionistas del archivo, sin buscar uno por uno en el Excel de Contabilidad ni restar a mano.

| Campo | Valor |
|---|---|
| ID | HU-02 (depende de la HU-01; adelanta a la demo la carga de varios accionistas, sin cambiar el contrato del servicio) |
| Versión | Demo v0.4, para revisión del Analista de Negocios antes de compartir con Delivery y la Fábrica Smart |
| Fuentes | HU-01 (slot `hu_01_calculo_retencion`), inventario de reglas (slot `reglas_retencion`), alcance del MVP (slot `alcance_mvp_y_backlog`), Excel de ejemplo de Contabilidad (slot `hu_01_excel_ejemplo_dividendos`, revisado el 10 dic), decisiones de diseño del 10 dic, arquitectura ARQ-01 y borrador 0.1.0 del contrato OpenAPI (11 dic) |
| Estado de las reglas | Reutiliza las reglas de la HU-01 con su estado. Las reglas propias del formulario (RF-01 a RF-06) son Hipótesis; ver sección 4 |
| Aprobación | Pendiente: Delivery (alcance: mueve la carga del archivo del backlog a la demo), usuaria funcional (flujo, acciones y plantilla), Contabilidad y Tributaria (columnas, valores permitidos y marca de trasladable) |

## 2. Alcance

El formulario es la entrada de la demo: no calcula, valida el archivo y llama al servicio de la HU-01 una vez por accionista.

**Incluye**

- Formulario con dos partes: parámetros de la distribución y carga del archivo de accionistas.

- Descarga de la plantilla del archivo, con sus columnas y sus listas de valores, alineada con el vocabulario del Excel de Contabilidad.

- Validación de los parámetros y de la estructura del archivo antes de llamar al servicio, con el motivo de cada fila rechazada.

- Vista previa de la carga y descarga de sus errores, para devolverlos a Contabilidad.

- Llamada al servicio de la HU-01 una vez por cada accionista válido, con los mismos parámetros de la distribución (SD-01).

- Indicador de avance, cancelación de la corrida y reintento de filas con error técnico o pendientes.

- Resumen de la corrida y entrega del resultado a la visualización (HU-03).

- Datos sintéticos declarados como tales mientras el banco no entregue acceso a datos.

**No incluye (Backlog propuesto o fuera de alcance)**

- Lectura directa del Excel de Contabilidad con su formato actual (parámetros en las filas 1 y 2, fórmulas y filas de totales); se usa una plantilla propia a la que Contabilidad copia sus columnas (SD-02).

- Asignación del tipo de contribuyente y del concepto: los asigna Contabilidad (R20).

- Endpoint de lista en el servicio (Backlog propuesto, ítem 1) y corrida masiva de más de 8.000 accionistas (ítem 4).

- Guardar el archivo, la corrida o el historial (Backlog propuesto, ítem 3; SD-07 de la HU-01).

- Registrar en datos del banco la marca de trasladable aplicada (PA-06 de la HU-01; SD-06 de esta HU).

- Visualización detallada del resultado y exportación: los cubre la HU-03.

## 3. Precondiciones y prerrequisitos

Las precondiciones deben cumplirse en cada carga; los prerrequisitos deben estar resueltos antes de que la Fábrica Smart cierre el desarrollo.

**Precondiciones (en cada carga)**

| ID | Precondición | Si no se cumple |
|---|---|---|
| PRE-01 | Retirada en la v0.4: la demo no tiene autenticación; la aplicación web atiende solo conexiones de la propia máquina (SG-01 de la ARQ-01) | — |
| PRE-02 | Todos los parámetros de la distribución están diligenciados y son válidos | No permite solicitar el cálculo, ver AL-01 |
| PRE-03 | El archivo es un .xlsx con la plantilla vigente | Rechazo del archivo completo, ver AL-02 y AL-03 |
| PRE-04 | El archivo trae al menos un accionista y no supera el máximo de filas por carga | Rechazo del archivo completo, ver AL-04 |
| PRE-05 | El servicio de la HU-01 está disponible | La corrida no inicia o se detiene, ver AL-14 |

**Prerrequisitos (antes de cerrar el desarrollo)**

| ID | Prerrequisito | Responsable | Estado | Bloquea |
|---|---|---|---|---|
| PRQ-01 | Contrato OpenAPI de la HU-01 aprobado (PRQ-01 de la HU-01) | El Analista de Negocios con la Fábrica Smart | Pendiente | Todo el desarrollo |
| PRQ-02 | Delivery aprueba llevar la carga del archivo a la demo | Delivery | Pendiente | Todo el desarrollo |
| PRQ-03 | Plantilla del archivo aprobada: columnas, nombres y valores permitidos de tipo y concepto | Usuaria funcional con Contabilidad y Tributaria | Pendiente; en la demo, supuesto SD-02 con el vocabulario del Excel de Contabilidad | CA-01, CA-04, CA-20 |
| PRQ-04 | Identificador de corrida incluido en el contrato OpenAPI, para agrupar las trazas de una carga | El Analista de Negocios con la Fábrica Smart | Pendiente | CA-05, POST-04 |
| PRQ-05 | Máximo de filas por carga y tiempo aceptable de una corrida | Usuaria funcional y Delivery | Pendiente; en la demo, supuesto SD-04 | CA-14, RNF-02 |
| PRQ-06 | Tecnología del formulario, dónde se publica y navegador corporativo | Líder técnico del banco | Resuelto para la demo: aplicación web Node.js con Express en la MacBook Pro (ARQ-01). Por ahora no se despliega en el banco (14 dic); el navegador corporativo se retoma si el banco decide continuar (PRQ-09 de la HU-01) | Ninguno en la demo |
| PRQ-07 | Quién registra la marca de trasladable aplicada (PA-06 de la HU-01) | Usuaria funcional y desarrollo | Pendiente; en la demo, supuesto SD-06 | POST-05 |
| PRQ-08 | Contabilidad agrega a su archivo la marca de trasladable ya aplicada, que el Excel de ejemplo no tiene | Contabilidad y Tributaria con la usuaria funcional | Pendiente (PA-09) | CA-20 |

En la demo, los prerrequisitos PRQ-03, PRQ-05 y PRQ-07 se cubren con los supuestos de la sección 14. En un desarrollo real, todos deben quedar cerrados antes de iniciar.

## 4. Reglas de negocio aplicables

El formulario no aplica tarifas ni calcula: respeta las reglas de la HU-01 en los datos que recibe y envía. Las reglas RF son propias de esta HU, en estado Hipótesis hasta que las valide la usuaria funcional.

| Regla | Qué aplica la HU | Estado |
|---|---|---|
| R1, R15 | Una carga corresponde a una distribución de un ejercicio; todos los accionistas del archivo usan los mismos parámetros | Confirmada |
| R19, R20 | Tipo de contribuyente y concepto llegan en el archivo, asignados por Contabilidad y con sus mismos textos; el formulario no los deduce ni los completa; el concepto vacío se rechaza | Confirmada |
| R21, R22 | La UVT se digita como parámetro de la distribución; el formulario no trae un valor por defecto | Confirmada |
| R11 | Las tarifas se digitan como parámetros, una por concepto; la tarifa nunca se toma del archivo | Dicha (vigencia del 7,5 % por confirmar) |
| R26 | La marca de trasladable ya aplicada llega en el archivo por accionista; el formulario no la infiere | Confirmada |
| R29 | La retención se descuenta mes a mes; el formulario no pregunta el momento del descuento | Confirmada el 14 dic (R29 de la HU-01) |
| R30 | Si el archivo trae un accionista con concepto Grupo Aval, el formulario pide el número de cuotas de su trasladable (12 o 6) | Confirmada (el acuerdo vigente llega como parámetro, PRQ-07 de la HU-01) |
| R34 | Hoy la usuaria consulta por cédula, filtra el Excel de Contabilidad y resta a mano: es el proceso que esta HU reemplaza | Confirmada |
| RF-01 | El formulario no calcula valores monetarios: todo resultado viene del servicio de la HU-01; solo suma resultados para el resumen | Hipótesis (decisión de diseño del 10 dic) |
| RF-02 | Una llamada al servicio por accionista válido, con los mismos parámetros de la distribución y el mismo identificador de corrida | Hipótesis (SD-01) |
| RF-03 | El formulario valida la estructura del archivo (columnas, tipos, vacíos, duplicados, valores de lista); las reglas de negocio (combinaciones válidas de tipo y concepto, persona natural no domiciliada) las valida el servicio, para no duplicarlas | Hipótesis (SD-07) |
| RF-04 | Una fila inválida no detiene la carga: se rechaza con motivo y las demás siguen (comportamiento de AL-11 de la HU-01 llevado al formulario) | Hipótesis |
| RF-05 | Si una identificación aparece repetida en el archivo, se rechazan todas sus filas; el formulario no adivina cuál vale | Hipótesis |
| RF-06 | El formulario normaliza los valores sin cambiar su significado: ignora mayúsculas, tildes y espacios sobrantes, lee como texto las identificaciones numéricas y lee los conceptos que el Excel de Contabilidad guarda como número (0,075 y 0,1) como «7,5%» y «10%» | Hipótesis (SD-10; hallazgos del Excel de ejemplo) |

## 5. Flujo principal

Camino exitoso para una distribución y un archivo con varios accionistas.

1. La usuaria abre el formulario; la demo no tiene autenticación (SG-01 de la ARQ-01).

2. Descarga la plantilla (opcional) y la diligencia. Si parte del Excel de Contabilidad, copia sus columnas «No. IDENTIF.», «NOMBRE DEL ACCIONISTA», «No. ACCIONES», «TIPO DE CONTRIBUYENTE» y «CONCEPTO RTE FUENTE», y agrega la marca de trasladable ya aplicada.

3. Diligencia los parámetros de la distribución (sección 7).

4. Selecciona el archivo.

5. El formulario valida los parámetros y la estructura del archivo, y muestra la vista previa: filas válidas, filas rechazadas y el motivo de cada una.

6. Si el archivo trae un accionista con concepto Grupo Aval, pide el número de cuotas de su trasladable.

7. La usuaria confirma y solicita el cálculo.

8. El formulario genera un identificador de corrida y llama al servicio de la HU-01 una vez por cada accionista válido, con los parámetros de la distribución; muestra el avance (n de N).

9. Recibe cada respuesta: calculado, o rechazado por el servicio con su código y motivo.

10. Al terminar, muestra el resumen de la corrida (calculados, rechazados por el formulario, rechazados por el servicio, errores técnicos y pendientes) y la usuaria abre la visualización de la HU-03.

El servicio deja la traza de cada solicitud (POST-02 de la HU-01). El formulario no guarda el archivo ni la corrida (SD-05).

**Acciones de la usuaria**

Cada acción indica dónde está, cuándo se habilita, qué hace y qué ve la usuaria. Una acción deshabilitada se muestra en gris con el motivo al pasar el cursor.

| ID | Acción | Dónde | Habilitada cuando | Qué hace | Qué ve la usuaria | Criterio |
|---|---|---|---|---|---|---|
| A-01 | Descargar plantilla | Encabezado de la carga | Siempre | Descarga la plantilla .xlsx vigente | El archivo «plantilla_accionistas_v1.xlsx» | CA-01 |
| A-02 | Diligenciar parámetros | Parte «Parámetros de la distribución» | No hay una corrida en curso | Valida cada campo al salir de él | El mensaje de error junto al campo, si aplica | CA-02 |
| A-03 | Seleccionar archivo | Parte «Archivo de accionistas» (botón o arrastrar y soltar) | No hay una corrida en curso | Lee y valida el archivo | La vista previa con filas válidas y rechazadas, o el rechazo del archivo completo | CA-03, CA-04 |
| A-04 | Quitar o cambiar archivo | Junto al nombre del archivo cargado | Hay un archivo cargado y no hay corrida en curso | Descarta el archivo y su vista previa; conserva los parámetros | La parte de archivo vacía, lista para otro | CA-16 |
| A-05 | Descargar errores de la vista previa | Vista previa | Hay al menos una fila rechazada por el formulario | Descarga un .xlsx con fila, identificación, columna y motivo; sin valores monetarios ni nombres | El archivo «errores_carga.xlsx» | CA-17 |
| A-06 | Solicitar cálculo | Parte inferior del formulario | Los parámetros son válidos, hay al menos una fila válida, las cuotas de Grupo Aval están diligenciadas si aplican y no hay corrida en curso | Inicia la corrida: una llamada por fila válida | El avance «n de N»; los campos y el archivo quedan bloqueados | CA-05 |
| A-07 | Cancelar corrida | Junto al avance | Hay una corrida en curso | Deja de enviar solicitudes; conserva las respuestas recibidas; las filas no enviadas quedan pendientes | El resumen con las filas pendientes | CA-18 |
| A-08 | Reintentar filas | Resumen de la corrida | Hay filas con error técnico o pendientes, y no hay corrida en curso | Llama al servicio solo para esas filas, con los mismos parámetros e identificador de corrida | El avance y el resumen actualizado | CA-09 |
| A-09 | Ver resultado | Resumen de la corrida | La corrida terminó o fue cancelada | Abre la visualización de la HU-03 | La pantalla de resultados | CA-07 |
| A-10 | Nueva carga | Resumen de la corrida | No hay corrida en curso | Descarta archivo, vista previa y corrida, previa confirmación; conserva los parámetros | La advertencia «la corrida actual se perderá si no la exportó» y luego el formulario listo para otro archivo | CA-19 |

## 6. Caminos alternativos y de excepción

Cada camino indica la condición, el comportamiento esperado y qué regla o decisión lo sustenta.

| ID | Condición | Comportamiento esperado | Sustento |
|---|---|---|---|
| AL-01 | Falta un parámetro o tiene un valor inválido (negativo, tarifa mayor a 100 %, cuotas fuera de rango, total de acciones en cero) | No permite solicitar el cálculo; marca el campo con su mensaje; nunca completa un valor por defecto | PRE-02; AL-04 de la HU-01 |
| AL-02 | El archivo no es .xlsx, está dañado, protegido con contraseña, trae macros o supera el tamaño máximo | Rechaza el archivo completo con motivo; no llama al servicio | PRE-03, RNF-06 |
| AL-03 | Falta una columna obligatoria, falta la hoja «Control» o la versión de la plantilla no coincide | Rechaza el archivo completo e indica las columnas faltantes o la versión esperada | PRE-03 |
| AL-04 | El archivo no trae accionistas o supera el máximo de filas por carga | Rechaza el archivo completo con motivo | PRE-04, SD-04 |
| AL-05 | Fila con identificación vacía, o con número de acciones vacío, menor o igual a cero o no entero | Rechaza la fila con su mensaje; las demás siguen | RF-04; AL-02 de la HU-01 |
| AL-06 | Fila con concepto vacío | Rechaza la fila e indica que Contabilidad debe completarlo con RUT o carta; no adivina un valor | R19; AL-03 de la HU-01 |
| AL-07 | Fila con tipo o concepto fuera de la lista, después de normalizar (RF-06) | Rechaza la fila e indica los valores permitidos | RF-03, RF-06 |
| AL-08 | Fila sin la marca de trasladable ya aplicada, o con un valor distinto de sí o no | Rechaza la fila; no asume que no se ha descontado | R26; AL-05 de la HU-01 |
| AL-09 | Identificación repetida en el archivo | Rechaza todas las filas con esa identificación, con motivo | RF-05 |
| AL-10 | Accionista con concepto Grupo Aval y sin el parámetro de cuotas de su trasladable | Pide el parámetro antes de permitir solicitar el cálculo | R30 |
| AL-11 | El servicio rechaza un accionista (combinación de tipo y concepto inválida, persona natural no domiciliada u otra causa de la HU-01) | Marca la fila como rechazada por el servicio, con el código y el motivo que devuelve; sigue con las demás | RF-03; AL-01 a AL-05 y AL-09 de la HU-01 |
| AL-12 | Retirado en la v0.4: la demo no tiene autenticación | — | — |
| AL-13 | Una llamada falla por causa técnica (tiempo de espera, error del servidor) | Marca la fila como error técnico, sin valores parciales; sigue con las demás; permite reintentarla (A-08) | POST-07 de la HU-01 (repetir no duplica efectos) |
| AL-14 | El servicio no responde al iniciar o falla en varias llamadas seguidas | No inicia la corrida o la detiene; las filas no procesadas quedan pendientes y se pueden reintentar | PRE-05; AL-14 de la HU-01 |
| AL-15 | La usuaria cierra o recarga la página durante la corrida | El formulario advierte antes de salir; si sale, la corrida se pierde (SD-05); las llamadas ya hechas no dejan efectos que duplicar | SD-05; POST-05 y POST-07 de la HU-01 |
| AL-16 | La usuaria cambia un parámetro después de la vista previa | La vista previa se invalida y se vuelve a validar antes de solicitar el cálculo | PRE-02 |
| AL-17 | La celda de concepto trae un número distinto de 0,075 o 0,1 | Rechaza la fila con el mensaje «concepto no válido»; nunca toma ese número como tarifa | RF-06, R11 |
| AL-18 | La usuaria cancela la corrida (A-07) | Las respuestas ya recibidas se conservan; las filas no enviadas quedan pendientes; el resumen lo indica | A-07 |

## 7. Datos de entrada y de salida

Contrato propuesto (Hipótesis): los nombres de campo son provisionales y se fijan con la plantilla (PRQ-03) y el OpenAPI de la HU-01 (PRQ-01). Formato de números en pantalla: punto de miles y coma decimal.

**Diccionario de datos: parámetros de la distribución (se digitan en el formulario)**

En el Excel de Contabilidad, estos datos están en las filas 1 y 2 o dentro de las fórmulas; en la demo se digitan siempre y ninguno trae un valor por defecto.

| Campo | Tipo y formato | Obligatorio | Valores o rango | Validación y mensaje | Equivalente en el Excel de Contabilidad | Destino |
|---|---|---|---|---|---|---|
| id_distribucion | Texto, hasta 30 caracteres (letras, números y guiones) | Sí | — | «Ingrese el identificador de la distribución» | No existe | Servicio (traza) |
| ejercicio | Año de 4 dígitos | Sí | No mayor al año actual | «Ingrese un año válido» | No existe | Servicio (traza) |
| fecha_corte | Fecha dd/mm/aaaa | Sí | — | «Ingrese una fecha válida» | No existe | Servicio (SD-08 de la HU-01) |
| forma_dividendo | Selección | Sí | «Dividendos del año» o «Dividendo por acción mensual», sin opción preseleccionada | «Seleccione cómo informa el dividendo» | — | Formulario (define el campo que se envía) |
| dividendos_anio | Pesos, hasta 2 decimales | Sí, si forma_dividendo = «Dividendos del año» | Mayor que cero | «Ingrese un valor mayor que cero» | Celda de dividendos del año (fila 2, escrita a mano) | Servicio |
| dividendo_accion_mensual | Pesos, hasta 4 decimales | Sí, si forma_dividendo = «Dividendo por acción mensual» | Mayor que cero | «Ingrese un valor mayor que cero» | Celda «Dividendo por Acción» (fila 2; es mensual) | Servicio, según el contrato (PA-06) |
| total_acciones | Entero | Sí | Mayor que cero | «El total de acciones debe ser un entero mayor que cero» | Celda «Total Acciones» (fila 1) | Servicio |
| numero_cuotas | Entero | Sí | 1 a 12 | «Ingrese un número de cuotas entre 1 y 12» | No existe (implícito: el Excel divide entre 12) | Servicio |
| uvt | Pesos, entero | Sí | Mayor que cero | «Ingrese el valor de la UVT de la distribución» | Celda sin etiqueta en la fila 1 | Servicio |
| umbral_uvt | Entero (número de UVT) | Sí | Mayor que cero | «Ingrese el umbral en UVT» | Fórmula de la fila 2 (UVT × 300) | Servicio; el formulario muestra además el umbral en pesos (umbral_uvt × uvt), solo informativo |
| tarifa por concepto | Porcentaje con hasta 2 decimales; un campo por cada concepto: «Exento por norma», «Grupo Empresarial», «7,5%», «10%», «>300 UVT - 10%» y «Grupo Aval» | Sí, los seis | 0 a 100 | «Ingrese la tarifa del concepto [concepto] entre 0 y 100» | Dentro de las fórmulas de retención | Servicio |
| trasladable_total | Pesos, hasta 2 decimales | Sí | Mayor o igual a cero | «Ingrese la retención trasladable total; cero si no hubo» | Celda de trasladable (fila 2, escrita a mano) | Servicio |
| cuotas_trasladable_aval | Selección | Solo si el archivo trae un accionista con concepto «Grupo Aval» | 12 o 6 | «Seleccione las cuotas de la trasladable de Grupo Aval» | No existe | Servicio |

**Diccionario de datos: plantilla del archivo (supuesto SD-02)**

Archivo .xlsx con una hoja «Accionistas» (encabezado en la fila 1, un accionista por fila, desde la fila 2) y una hoja «Control» con el texto «version_plantilla» en A1 y el número de versión en B1. Los valores de lista usan los mismos textos del Excel de Contabilidad.

| Columna | Tipo y formato | Obligatoria | Valores permitidos | Validación y mensaje | Equivalente en el Excel de Contabilidad | Destino |
|---|---|---|---|---|---|---|
| identificacion | Texto o número, hasta 20 caracteres (dígitos, letras y guion) | Sí | Única en el archivo | Vacía: «Falta la identificación». Repetida: «Identificación repetida en las filas [n] y [m]» | «No. IDENTIF.» | Servicio |
| nombre | Texto, hasta 120 caracteres | No | — | Se eliminan los espacios sobrantes | «NOMBRE DEL ACCIONISTA» | Solo la visualización (HU-03); no va al cálculo, ni a la traza, ni a los logs; solo pasa en memoria por la lectura del archivo y la exportación |
| numero_acciones | Entero (celda numérica) | Sí | Mayor que cero | «El número de acciones debe ser un entero mayor que cero» | «No. ACCIONES» | Servicio |
| tipo_contribuyente | Texto de lista | Sí | «Juridica Domiciliado», «Juridica No Domiciliado», «Natural Domiciliado», «Natural No Domiciliado» | Ignora mayúsculas, tildes y espacios sobrantes. Otro valor: «Tipo no válido; use un valor de la lista» | «TIPO DE CONTRIBUYENTE» (el Excel no tiene «Natural No Domiciliado») | Servicio |
| concepto_retencion | Texto de lista, o número en los casos de la nota | Sí, nunca vacío | «Exento por norma», «Grupo Empresarial», «7,5%», «10%», «>300 UVT - 10%», «Grupo Aval» | Vacío: «Contabilidad debe completarlo con RUT o carta». Otro valor: «Concepto no válido; use un valor de la lista». Si la celda trae 0,075 o 0,1, como en el Excel de Contabilidad, se lee como «7,5%» o «10%» | «CONCEPTO RTE FUENTE» (el Excel no tiene «Grupo Aval») | Servicio |
| trasladable_ya_aplicada | Texto de lista | Sí | «Sí» o «No» | Ignora mayúsculas y tildes. Vacío u otro valor: «Indique si la trasladable ya se aplicó (Sí o No)» | No existe: Contabilidad debe agregarla (PRQ-08) | Servicio |

Columnas del Excel de Contabilidad que la plantilla no usa: «No.» (el formulario usa el número de fila), «% PARTICIPACION» y las columnas de dividendos, retención, trasladable y total a pagar (las calcula el servicio), y las filas de totales y de control (las calcula la HU-03).

La combinación de tipo y concepto no la valida el formulario: la valida el servicio con la tabla de la sección 7 de la HU-01 (RF-03).

**Salida (hacia la HU-03)**

| Campo | Tipo y formato | Contenido |
|---|---|---|
| id_corrida | Texto | Identificador generado por el formulario, común a todas las solicitudes de la carga |
| fecha_hora_corrida | Fecha y hora dd/mm/aaaa hh:mm | Inicio de la corrida |
| parametros | Conjunto | Los parámetros enviados al servicio, tal como se digitaron |
| filas | Lista | Por fila del archivo: número de fila (el de la hoja de Excel, para que la usuaria la ubique; la primera fila de datos es la 2), identificación, nombre (si vino), número de acciones, tipo, concepto, estado, código y motivo si no se calculó, y la respuesta completa del servicio si se calculó |
| estado de la fila | Texto de lista | «Calculado», «Rechazado por el formulario», «Rechazado por el servicio», «Error técnico» o «Pendiente» |
| resumen | Conjunto | Cantidad de filas por estado; totales de dividendos, retención, trasladable y neto de los calculados (pesos, 2 decimales) |

## 8. Criterios de aceptación

Las cifras son sintéticas y salen de los mismos parámetros y casos de la HU-01 (UVT 40.000, umbral 12.000.000, dividendos anuales 96.000.000.000, trasladable total 400.000.000,00, total de acciones 8.000.000.000, 12 cuotas, mes a mes). El archivo de prueba y el caso de referencia están en la sección 11.

| ID y escenario | Dado | Cuando | Entonces | Estado |
|---|---|---|---|---|
| CA-01 Plantilla | La usuaria en el formulario | Descarga la plantilla (A-01) | El archivo trae la hoja «Accionistas» con las seis columnas de la sección 7 en ese orden, listas de valores en tipo, concepto y marca con los textos del Excel de Contabilidad, y la hoja «Control» con la versión | Supuesto SD-02 (PRQ-03) |
| CA-02 Parámetros obligatorios | Todos los parámetros diligenciados menos la UVT | La usuaria intenta solicitar el cálculo | La acción A-06 sigue deshabilitada; el campo UVT muestra «Ingrese el valor de la UVT de la distribución»; no hay ningún valor por defecto | Aplica siempre (CA-14 de la HU-01) |
| CA-03 Archivo rechazado completo | Un archivo .csv, y otro .xlsx sin la columna concepto_retencion | Se cargan | Ambos se rechazan completos con su motivo; el servicio recibe 0 llamadas | Aplica siempre |
| CA-04 Vista previa | El archivo de prueba de 8 filas | Se carga | Vista previa con 7 filas válidas y 1 rechazada: la fila 8 (ID-0007), por concepto vacío, con «Contabilidad debe completarlo con RUT o carta» | Confirmada (R19) |
| CA-05 Una llamada por accionista | La vista previa de CA-04 | La usuaria solicita el cálculo (A-06) | El servicio recibe exactamente 7 solicitudes, una por fila válida, todas con los mismos parámetros y el mismo identificador de corrida | Hipótesis (SD-01; PRQ-04) |
| CA-06 Rechazo del servicio | La fila 9 (ID-0008), «Natural No Domiciliado» con concepto «10%» | El servicio responde | La fila queda rechazada por el servicio, con el código y el motivo «sin regla definida», y sin valores | Desconocida (R35; SD-06 de la HU-01) |
| CA-07 Resumen de la corrida | La corrida de CA-05 terminada | Se muestra el resumen | 8 filas: 6 calculadas, 1 rechazada por el formulario, 1 rechazada por el servicio, 0 errores técnicos, 0 pendientes; totales de las calculadas: dividendos 2.021.998.800,00; retención 44.100.000,00; trasladable 8.424.995,00; neto 1.969.473.805,00; neto = dividendos − retención − trasladable; A-09 queda habilitada | Confirmada (R27); cifras sujetas a SD-01 y SD-02 de la HU-01 |
| CA-08 El formulario no recalcula | La fila 2 (ID-0001), «Juridica Domiciliado» con concepto «7,5%» | Se recibe su respuesta | El resultado que entrega el formulario es idéntico a la respuesta del servicio: retención 13.500.000,00; trasladable 750.000,00; neto 165.750.000,00 (CA-02 de la HU-01) | Hipótesis (RF-01) |
| CA-09 Error técnico y reintento | El servicio falla por tiempo de espera en la fila 4 (ID-0003) | Termina la corrida y la usuaria reintenta (A-08) | La fila 4 queda como error técnico, sin valores, y las demás se calculan; el reintento llama solo a la fila 4; el resumen final es igual al de CA-07 | Aplica siempre (POST-07 de la HU-01) |
| CA-10 Identificación repetida | Un archivo con dos filas con la identificación ID-0001 | Se carga | Ambas filas se rechazan con «Identificación repetida en las filas 2 y 3»; no se envía ninguna de las dos | Hipótesis (RF-05) |
| CA-11 Grupo Aval | Un archivo con un accionista de concepto «Grupo Aval» y sin el parámetro de cuotas de su trasladable | La usuaria intenta solicitar el cálculo | A-06 sigue deshabilitada y el formulario pide el parámetro (12 o 6); con el parámetro diligenciado, envía al accionista | Confirmada (R30); acuerdo vigente en PRQ-07 de la HU-01 |
| CA-12 Privacidad en logs | Una corrida con el archivo de prueba | Se revisan los logs técnicos | No aparecen identificaciones, nombres ni valores por persona | Aplica siempre (CA-17 de la HU-01) |
| CA-13 Salida durante la corrida | Una corrida en curso | La usuaria intenta cerrar o recargar la página | El formulario advierte que la corrida se perderá | Supuesto SD-05 |
| CA-14 Máximo de filas | Un archivo con una fila más que el máximo por carga | Se carga | Se rechaza completo con el motivo y el máximo permitido | Supuesto SD-04 (PRQ-05) |
| CA-15 Datos sintéticos | Un entorno de demostración | Se abre el formulario | El formulario declara que trabaja con datos sintéticos | Aplica en el MVP (CA-18 de la HU-01) |
| CA-16 Quitar archivo | El archivo de prueba cargado, con parámetros diligenciados | La usuaria quita el archivo (A-04) | La vista previa desaparece, los parámetros se conservan y A-06 queda deshabilitada hasta cargar otro archivo | Hipótesis |
| CA-17 Descargar errores | La vista previa de CA-04 | La usuaria descarga los errores (A-05) | Un .xlsx con un registro: fila 8, ID-0007, columna concepto_retencion, motivo «Contabilidad debe completarlo con RUT o carta»; sin valores monetarios ni nombres | Hipótesis |
| CA-18 Cancelar corrida | Una corrida en curso con 3 de 7 solicitudes respondidas | La usuaria cancela (A-07) | No se envían más solicitudes; las 3 respuestas se conservan; las 4 filas restantes quedan «Pendiente»; A-08 permite completarlas | Hipótesis |
| CA-19 Nueva carga | Una corrida terminada | La usuaria elige nueva carga (A-10) | El formulario advierte que la corrida se perderá si no la exportó; al confirmar, descarta archivo y corrida y conserva los parámetros | Hipótesis (SD-05) |
| CA-20 Caso de referencia: Excel de Contabilidad | El Excel de ejemplo pasado a la plantilla (columnas copiadas y marca de trasladable en «No» para todas) y sus parámetros | Se carga y se calcula | 18 filas, 0 rechazadas; los valores de cada accionista coinciden a dos decimales con las columnas del año del Excel y, en la cuota 1, con sus columnas del mes | Confirmada (verificación del 10 dic: las reglas de la HU-01 reproducen las 18 filas con diferencia 0); valores esperados en el slot `hu_01_excel_ejemplo_dividendos` |
| CA-21 Normalización | Filas con «juridica domiciliado » (minúsculas y espacio final), con el concepto como número 0,075, con la identificación como número y con un nombre con espacios al final | Se carga | Se aceptan como «Juridica Domiciliado» y «7,5%», con la identificación como texto y el nombre sin espacios sobrantes; una fila con el concepto 0,08 se rechaza con «concepto no válido» | Hipótesis (RF-06; AL-17) |
| CA-22 Nombre opcional | Un archivo con la columna nombre y otro sin ella | Se cargan y se calculan | Ambos se aceptan; el nombre llega a la HU-03 cuando viene; ninguna solicitud de cálculo, ni la traza, ni ningún log técnico contiene el nombre | Hipótesis (SD-08) |

## 9. Postcondiciones

Lo que debe ser cierto cuando termina la carga, en éxito y en fallo.

| ID | Postcondición | Caso |
|---|---|---|
| POST-01 | Cada fila del archivo queda en un solo estado: calculado, rechazado por el formulario, rechazado por el servicio, error técnico o pendiente; la suma de los estados es igual al número de filas | Éxito y parcial |
| POST-02 | Los valores de cada accionista calculado son exactamente los de la respuesta del servicio | Éxito |
| POST-03 | El formulario no guarda el archivo ni la corrida en el servidor (SD-05) | Éxito y fallo |
| POST-04 | Cada solicitud tiene su traza en el servicio, con el identificador de corrida común (PRQ-04) | Éxito y parcial |
| POST-05 | No se modifica el Excel de Contabilidad, el aplicativo del banco ni la marca de trasladable en datos del banco (SD-06) | Éxito y fallo |
| POST-06 | Si se rechaza el archivo completo, el servicio no recibió ninguna llamada | Fallo |
| POST-07 | El nombre del accionista no va en las solicitudes de cálculo, ni en la traza, ni en los logs técnicos; solo pasa en memoria por la lectura del archivo y la exportación | Éxito y fallo |

## 10. Requisitos no funcionales

Son propuestas de GFT, a validar con Delivery y con el banco. Donde el banco no ha dado un dato, no se fija un número: queda como pregunta abierta.

| ID | Categoría | Requisito | Medida o verificación | Estado |
|---|---|---|---|---|
| RNF-01 | Usabilidad | Mensajes en español, con número de fila y columna en cada rechazo; acciones deshabilitadas con su motivo visible | Revisión con la usuaria funcional | Propuesta |
| RNF-02 | Rendimiento | Una corrida del tamaño de las reales (unos 134 accionistas) sin que la usuaria perciba espera excesiva, con indicador de avance | Meta de tiempo por acordar con Delivery y la usuaria; sin número acordado | Por definir (PRQ-05) |
| RNF-03 | Seguridad | La demo no tiene autenticación: sin usuarios, contraseñas ni roles; la aplicación web escucha solo en 127.0.0.1 y no queda expuesta a la red. Se conservan la cookie de sesión anónima, que liga la corrida a la página, y la protección contra envíos falsificados. Si el banco decide continuar, la autenticación se conecta mediante un adaptador | Revisión de que la aplicación web solo escucha en la propia máquina | Respondido el 14 dic: sin autenticación en la demo (PA-ARQ-02 de la ARQ-01) |
| RNF-04 | Privacidad | Identificaciones, nombres y valores por persona fuera de los logs técnicos; el nombre no va en las solicitudes de cálculo ni en la traza, y solo pasa en memoria por la lectura del archivo y la exportación; el archivo no se almacena | Revisión de logs y de solicitudes en pruebas (CA-22) | Propuesta |
| RNF-05 | Exactitud | Aritmética decimal exacta en los totales; sin redondeo de valores del servicio | Diferencia 0 frente a la suma de las respuestas | Propuesta; redondeo por confirmar (R14) |
| RNF-06 | Seguridad del archivo | Solo .xlsx sin macros; tamaño máximo; se leen valores, no se ejecutan fórmulas ni macros | Pruebas con archivos inválidos (AL-02) | Propuesta; tamaño máximo por definir |
| RNF-07 | Portabilidad | Aplicación Node.js 26 con Express en 127.0.0.1:3000, en la misma MacBook Pro que el servicio, sin servidor de aplicaciones (ARQ-01) | Ejecución de la demo en la MacBook Pro | Por ahora no se despliega en el banco (PRQ-06) |
| RNF-08 | Accesibilidad | Navegable con teclado; cada campo con su etiqueta; mensajes asociados al campo | Revisión de accesibilidad | Propuesta |
| RNF-09 | Compatibilidad | Funciona en el navegador corporativo del banco | Prueba en ese navegador | Fuera de la demo; se retoma si el banco decide continuar (PRQ-06) |
| RNF-10 | Calidad de pruebas | Cada criterio de aceptación y cada acción con al menos una prueba automatizada trazable | Matriz de trazabilidad entre acción, CA, regla y prueba | Propuesta |
| RNF-11 | Observabilidad | Logs técnicos con el identificador de corrida y los errores controlados, sin datos personales | Revisión en pruebas | Propuesta |

## 11. Datos de prueba

**Archivo de prueba sintético (8 filas)**, con los parámetros de la HU-01 (sección 8). La columna «Fila» es el número de fila en la hoja (la fila 1 es el encabezado). Las filas 2 a 7 reproducen los accionistas de los criterios CA-01 a CA-07 de la HU-01; las filas 8 y 9 prueban los rechazos. El archivo no trae la columna nombre.

| Fila | identificacion | numero_acciones | tipo_contribuyente | concepto_retencion | trasladable_ya_aplicada | Resultado esperado |
|---|---|---|---|---|---|---|
| 2 | ID-0001 | 15.000.000 | Juridica Domiciliado | 7,5% | No | Calculado: dividendos 180.000.000,00; retención 13.500.000,00; trasladable 750.000,00; neto 165.750.000,00 |
| 3 | ID-0002 | 24.000.000 | Juridica No Domiciliado | 10% | No | Calculado: dividendos 288.000.000,00; retención 28.800.000,00; trasladable 1.200.000,00; neto 258.000.000,00 |
| 4 | ID-0003 | 90.000.000 | Juridica Domiciliado | Exento por norma | No | Calculado: dividendos 1.080.000.000,00; retención 0,00; trasladable 4.500.000,00; neto 1.075.500.000,00 |
| 5 | ID-0004 | 36.000.000 | Juridica Domiciliado | Grupo Empresarial | No | Calculado: dividendos 432.000.000,00; retención 0,00; trasladable 1.800.000,00; neto 430.200.000,00 |
| 6 | ID-0005 | 2.500.000 | Natural Domiciliado | >300 UVT - 10% | No | Calculado: dividendos 30.000.000,00; retención 1.800.000,00; trasladable 125.000,00; neto 28.075.000,00 |
| 7 | ID-0006 | 999.900 | Natural Domiciliado | >300 UVT - 10% | No | Calculado: dividendos 11.998.800,00; retención 0,00; trasladable 49.995,00; neto 11.948.805,00 |
| 8 | ID-0007 | 10.000.000 | Juridica Domiciliado | (vacío) | No | Rechazado por el formulario: concepto vacío |
| 9 | ID-0008 | 5.000.000 | Natural No Domiciliado | 10% | No | Rechazado por el servicio: sin regla definida |

**Caso de referencia: Excel de ejemplo de Contabilidad (18 filas).** Se pasa a la plantilla copiando sus columnas y agregando la marca de trasladable en «No» para todas; los parámetros se toman de sus filas 1 y 2, con dividendos del año (SD-09), tarifas 7,5 %, 10 %, 10 % sobre el exceso y 0 %, mes a mes y 12 cuotas. Los valores esperados son los de sus columnas del año y del mes; están en el slot `hu_01_excel_ejemplo_dividendos` y no se copian aquí (CA-20).

Archivos adicionales para los caminos alternativos: un .csv (AL-02), un .xlsx sin la columna concepto_retencion y otro sin la hoja «Control» (AL-03), uno vacío y uno con una fila más que el máximo (AL-04), uno con la identificación ID-0001 repetida (AL-09), uno con un accionista de concepto «Grupo Aval» (AL-10; sin cifras esperadas hasta que se cierre PRQ-07 de la HU-01), uno con valores por normalizar y un concepto 0,08 (CA-21, AL-17) y uno con la columna nombre (CA-22).

| Caso | Cubierto por los datos de prueba | Criterio |
|---|---|---|
| Carga exitosa con rechazos parciales | Sí, archivo de 8 filas | CA-04 a CA-08 |
| Reproducción del Excel de Contabilidad | Sí, caso de referencia de 18 filas | CA-20 |
| Archivo inválido completo | Sí, archivos adicionales | CA-03, CA-14 |
| Identificación repetida | Sí, archivo adicional | CA-10 |
| Normalización de valores y nombre opcional | Sí, archivos adicionales | CA-21, CA-22 |
| Grupo Aval | Solo la petición del parámetro; sin cifras | CA-11 |
| Error técnico, cancelación y reintento | Con un servicio simulado | CA-09, CA-18 |
| Lote de unos 134 accionistas | No; se arma como dato sintético | RNF-02 |

## 12. Hallazgos, preguntas abiertas y riesgos

La HU no se puede cerrar mientras haya preguntas abiertas que bloqueen un criterio de aceptación; la tabla indica cuál.

**Hallazgos**

- La HU-01 deja fuera del MVP la carga del Excel de Contabilidad y procesa un accionista por solicitud (SD-12 de la HU-01). Esta HU lleva la carga a un formulario que llama al servicio una vez por accionista, sin cambiar su contrato. Delivery debe aprobar ese cambio de alcance (PRQ-02).

- Las reglas de la HU-01 reproducen exactamente las 18 filas del Excel de ejemplo: la diferencia es 0 en participación, dividendos, retención, trasladable y total a pagar, del año y del mes (verificación del 10 dic).

- El Excel de Contabilidad usa textos distintos a los de la v0.1 de esta HU y a los de la sección 7 de la HU-01: tipo «Juridica Domiciliado», «Juridica No Domiciliado» y «Natural Domiciliado»; concepto «Exento por norma», «Grupo Empresarial» y «>300 UVT - 10%». Con los textos de la v0.1, el formulario habría rechazado todas sus filas. Esta versión adopta los textos de Contabilidad, porque Contabilidad los asigna (R20).

- En las jurídicas con tarifa, el concepto del Excel es la tarifa misma: la celda guarda 0,075 o 0,1 y se ve como «7,5%» o «10%». Como la tarifa es un parámetro (R11), si cambia, el nombre del concepto quedaría desactualizado (PA-08).

- El Excel no trae la marca de trasladable ya aplicada (PRQ-08) y sí trae el nombre del accionista, que en esta versión es una columna opcional, solo para mostrar.

- Los parámetros del Excel están en las filas 1 y 2: el total de acciones, el dividendo por acción (mensual), los dividendos del año y la trasladable total escritos a mano, y la UVT en una celda sin etiqueta. Los dividendos del año difieren en centavos del producto total de acciones × dividendo por acción × 12; por accionista la diferencia no cambia ningún valor a dos decimales. La demo usa los dividendos del año, como las fórmulas del Excel (SD-09).

- El Excel no tiene identificador de la distribución, ejercicio, fecha de corte ni número de cuotas: la usuaria los digitará por primera vez en el formulario. El momento del descuento ya no se digita: es mes a mes (R29).

- La UVT del Excel corresponde a 2021: el ejemplo es de una distribución anterior, como advierte la HU-01.

- Algunos nombres traen espacios al final y las identificaciones son números sin tipo de documento (RF-06).

- El formulario es «quien llama» en la POST-03 de la HU-01: recibe la indicación de trasladable aplicada, pero la decisión de quién la registra sigue abierta (PA-06 de la HU-01).

- Para agrupar las trazas de una carga, el contrato de la HU-01 necesita un identificador de corrida que hoy no tiene (PRQ-04).

**Preguntas abiertas**

| ID | Pregunta | A quién | Bloquea |
|---|---|---|---|
| PA-01 | ¿Se aprueba llevar la carga del archivo a la demo, con una llamada por accionista? | Delivery | Todo el desarrollo |
| PA-02 | ¿Las columnas y los valores de la plantilla son los correctos? ¿Se mantiene el nombre como columna opcional? | Usuaria funcional con Contabilidad y Tributaria | CA-01, CA-04, CA-22 |
| PA-03 | ¿Cuál es el máximo de filas por carga y el tiempo aceptable de una corrida? | Usuaria funcional y Delivery | CA-14, RNF-02 |
| PA-04 | ¿El contrato OpenAPI admite un identificador de corrida? Respondida en el borrador 0.1.0: campo opcional `id_corrida`, pendiente de aprobar el contrato | El Analista de Negocios con la Fábrica Smart | CA-05, POST-04 |
| PA-05 | ¿Quién registra la marca de trasladable aplicada? (PA-06 de la HU-01) | Usuaria funcional y desarrollo | POST-05 |
| PA-06 | ¿El API recibe dividendos del año o dividendo por acción mensual? (PA-05 de la HU-01). En la demo: dividendos del año (SD-09) | Usuaria funcional y desarrollo | Campo forma_dividendo |
| PA-07 | ¿Dónde se publica el formulario fuera de la demo y cuál es el navegador corporativo? Respondida en parte el 14 de diciembre: por ahora no se despliega en el banco; el navegador se retoma si el banco decide continuar | Líder técnico del banco | Ninguno en la demo |
| PA-08 | ¿Contabilidad puede nombrar los conceptos «7,5%» y «10%» por lo que son, y no por su tarifa? | Contabilidad y Tributaria | Listas de la plantilla |
| PA-09 | ¿Quién diligencia la marca de trasladable ya aplicada en el archivo y con qué fuente? | Contabilidad y Tributaria con la usuaria funcional | CA-20 (PRQ-08) |
| PA-10 | ¿La HU-01 adopta en su tabla de combinaciones los textos de tipo y concepto del Excel de Contabilidad? | El Analista de Negocios (dueño de la HU-01) | Coherencia con el servicio (RF-03) |

**Riesgos**

| Riesgo | Efecto | Mitigación |
|---|---|---|
| Las validaciones del formulario y del servicio divergen | Una fila se acepta en un lado y se rechaza en el otro | El formulario solo valida estructura; las reglas de negocio quedan en el servicio (RF-03); mismos textos de lista en ambos (PA-10) |
| Los nombres de concepto dependen de la tarifa | Un concepto «7,5%» con tarifa distinta confunde a la usuaria | La tarifa se toma siempre del parámetro; pregunta PA-08 a Contabilidad |
| Muchas llamadas en lotes grandes | Corridas lentas | Máximo de filas por carga; indicador de avance; cancelación; la lista de 1..n queda en el Backlog propuesto |
| La usuaria cierra la página durante la corrida | Se pierde el resultado | Advertencia antes de salir; reintento de filas; exportación en la HU-03 |
| Archivos maliciosos o dañados | Fallas o ejecución de contenido no deseado | Solo .xlsx sin macros, tamaño máximo, lectura de valores (RNF-06) |
| Datos personales reales en pruebas o en documentos | Incumplimiento de privacidad | Solo datos sintéticos en este documento; los valores del Excel de ejemplo están anonimizados en el slot `hu_01_excel_ejemplo_dividendos` |

## 13. Checklist de verificación antes de entregar la HU

Tolerancia cero a errores: la HU pasa a la Fábrica Smart solo con todos los ítems marcados, o con cada ítem pendiente declarado como pregunta abierta.

- Cada cifra de los criterios de aceptación se recalculó con los parámetros de la HU-01 y coincide con sus criterios CA-01 a CA-07.

- El caso de referencia del Excel de Contabilidad se reprodujo con diferencia 0 (CA-20).

- Cada criterio de aceptación cita la regla o el supuesto que lo sustenta y su estado.

- Cada acción de la usuaria (A-01 a A-10) tiene al menos un criterio de aceptación.

- Cada campo del diccionario de datos tiene tipo, obligatoriedad, valores permitidos, mensaje de validación y equivalente en el Excel de Contabilidad.

- Ninguna regla RF aparece como confirmada sin la validación de la usuaria funcional.

- Las preguntas PA-01 a PA-10 tienen responsable y fecha, y las que bloquean un criterio están marcadas.

- Delivery aprobó el cambio de alcance (PRQ-02).

- La usuaria funcional validó el flujo, las acciones y la plantilla; Contabilidad y Tributaria validó las listas de tipo y concepto y la marca de trasladable.

- Cada precondición tiene su camino alternativo y cada camino alternativo tiene su criterio o su motivo para quedar fuera.

- Los requisitos no funcionales sin número acordado están declarados como por definir, sin inventar metas.

- El formulario es coherente con el contrato OpenAPI de la HU-01.

- El documento no contiene IPs, nombres de servidor, datos personales reales ni cifras monetarias reales del banco.

- La HU quedó cargada en el proyecto de Kora «BP - Modulo Accionistas» tras la aprobación del Analista de Negocios.

## 14. Supuestos de la demo y condiciones para un desarrollo real

La demo se construye con 10 supuestos propios, además de los SD-01 a SD-12 de la HU-01. Sus valores son sintéticos y no afirman vigencia normativa. En un desarrollo real, todos deben cerrarse antes de iniciar cualquier desarrollo.

| ID | Tema (referencia) | Supuesto en la demo | Cierre previo en un desarrollo real | A quién |
|---|---|---|---|---|
| SD-01 | Forma de llamar al servicio (RF-02, PA-01) | Una llamada por accionista válido, con los mismos parámetros y un identificador de corrida | Decidir si se mantiene o se crea un endpoint de lista (Backlog propuesto, ítem 1) | Delivery |
| SD-02 | Plantilla del archivo (PRQ-03, PA-02) | Hoja «Accionistas» con seis columnas y hoja «Control» con la versión, según la sección 7, con los textos de tipo y concepto del Excel de Contabilidad | Aprobar columnas, nombres y listas de valores | Usuaria funcional con Contabilidad y Tributaria |
| SD-03 | Parámetros de la distribución (R11, R21, R22) | Se digitan en el formulario, una tarifa por concepto, sin valores por defecto; los datos de prueba usan los de la HU-01. El momento del descuento no se digita: es mes a mes (R29) | Contabilidad confirma los valores de cada distribución (SD-01, SD-02 y SD-04 de la HU-01) | Contabilidad y Tributaria |
| SD-04 | Tamaño de la carga (PRQ-05, PA-03) | Máximo de 200 filas por carga, como parámetro, para cubrir el lote de unos 134 accionistas; llamadas con concurrencia limitada, 4 a la vez por defecto y configurable (W-04 de la ARQ-01) | Fijar el máximo y la meta de tiempo | Usuaria funcional y Delivery |
| SD-05 | Persistencia (SD-07 de la HU-01) | La corrida existe solo mientras la página esté abierta; ni el archivo ni la corrida se guardan | Decidir si se adelanta el historial (Backlog propuesto, ítem 3) | Delivery |
| SD-06 | Marca de trasladable aplicada (PRQ-07, PA-05) | El formulario no la registra en datos del banco; la entrega a la HU-03 para mostrarla y exportarla | Definir quién la persiste y dónde | Usuaria funcional y desarrollo |
| SD-07 | Validaciones (RF-03) | El formulario valida estructura; el servicio valida las reglas de negocio | Confirmar el reparto con la Fábrica Smart | El Analista de Negocios con la Fábrica Smart |
| SD-08 | Nombre del accionista (PA-02) | Columna opcional, solo para mostrar en la HU-03; no va al cálculo ni a los logs, y solo pasa en memoria por la lectura del archivo y la exportación | Confirmar si la usuaria lo necesita y cómo se protege | Usuaria funcional |
| SD-09 | Forma de informar el dividendo (PA-06) | Dividendos del año, como las fórmulas del Excel de Contabilidad; el formulario ofrece también el dividendo por acción mensual | Definir qué recibe el contrato OpenAPI | Usuaria funcional y desarrollo |
| SD-10 | Normalización de valores (RF-06) | Ignora mayúsculas, tildes y espacios sobrantes; lee 0,075 y 0,1 en el concepto como «7,5%» y «10%» | Confirmar con Contabilidad los textos definitivos (PA-08) | Contabilidad y Tributaria |

Condiciones de entrada para un desarrollo real:

- Los supuestos SD-01 a SD-10 de esta HU y SD-01 a SD-12 de la HU-01 están cerrados con evidencia y validados por el Analista de Negocios.

- Delivery aprobó el alcance (PRQ-02) y el contrato OpenAPI está aprobado (PRQ-01).

- La plantilla del archivo está aprobada (PRQ-03) y Contabilidad entrega la marca de trasladable (PRQ-08).

- Los valores sintéticos de la demo se reemplazaron por parámetros aprobados o datos reales.
