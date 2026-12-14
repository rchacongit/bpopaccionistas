# HU-03 Demo v0.4 – Visualizar el resultado del cálculo de retención y neto a pagar

Módulo Accionistas, Banco Popular · Demo v0.4 · 2026-12-14 · Analista de Negocios

Versión para Kora y la Fábrica Smart: cifras sintéticas y sin nombres de personas. Los valores del Excel de ejemplo de Contabilidad están anonimizados en el slot `hu_01_excel_ejemplo_dividendos` de Kora, no en este documento.

Alcance de la demo: esta HU muestra el resultado de la corrida que generó la HU-02 con el servicio de la HU-01. No recalcula ni guarda historial. Lo que aún no está definido se deja como supuesto, declarado en la sección 14; en un desarrollo real, todos esos temas deben definirse antes de iniciar cualquier desarrollo.

Cambios frente a la v0.3, con las respuestas del 14 de diciembre de 2026: la retención se descuenta mes a mes, así que R29 deja de señalarse como supuesto (cambian R29, CA-02, CA-05, CA-10 y la tabla de cobertura); por ahora no se despliega en el banco (cambia RNF-07); y la demo no tiene autenticación (se retiran PRE-01 y AL-12; cambian el alcance, el flujo, CA-15, RNF-04 y el resumen, que ya no muestran la usuaria).

Cambios de la v0.3 frente a la v0.2: la demo se despliega y se ejecuta en una MacBook Pro, sin WebLogic ni LDAP, según la arquitectura ARQ-01 (slot `arquitectura_solucion` del nodo Architecture). Cambian PRE-01, RNF-04 y RNF-07.

Cambios de la v0.2 frente a la v0.1: catálogo de acciones de la usuaria (sección 5), diccionario de datos de pantallas y exportación, nombre opcional y control de cobertura (sección 7), criterios CA-17 a CA-25, caso de referencia con el Excel (sección 11), hallazgos y preguntas del Excel (sección 12) y supuestos SD-07 y SD-08.

## 1. Historia de usuario

Esta HU cubre la salida de la demo: ver, buscar, revisar y exportar el resultado del cálculo de cada accionista de una corrida.

**Como** usuaria funcional del área de Accionistas de Banco Popular,

**quiero** ver en un formulario el resultado del cálculo de cada accionista de la corrida (dividendos, retención en la fuente, retención trasladable y neto a pagar, por año y por cuota), con los parámetros y las reglas que se aplicaron y los rechazos con su motivo,

**para** pagar el valor correcto a cada accionista, sustentar cada descuento y saber qué casos debe corregir Contabilidad.

| Campo | Valor |
|---|---|
| ID | HU-03 (depende de la HU-01 y de la HU-02; no adelanta el historial del Backlog propuesto) |
| Versión | Demo v0.4, para revisión del Analista de Negocios antes de compartir con Delivery y la Fábrica Smart |
| Fuentes | HU-01 (slot `hu_01_calculo_retencion`, secciones 7 y 8), HU-02 (salida de la corrida), inventario de reglas (slot `reglas_retencion`), alcance del MVP (slot `alcance_mvp_y_backlog`), Excel de ejemplo de Contabilidad (slot `hu_01_excel_ejemplo_dividendos`, revisado el 10 dic), decisiones de diseño del 10 dic, arquitectura ARQ-01 (11 dic) |
| Estado de las reglas | Reutiliza las reglas de la HU-01 con su estado. Las reglas propias de la visualización (RV-01 a RV-05) son Hipótesis; ver sección 4 |
| Aprobación | Pendiente: usuaria funcional (pantallas, acciones y columnas), Contabilidad y Tributaria (presentación de valores, control de cobertura y exportación), Delivery (alcance) |

## 2. Alcance

La visualización es la salida de la demo: muestra lo que respondió el servicio, sin recalcular ni modificar nada.

**Incluye**

- Encabezado de la corrida: identificador, distribución y ejercicio, fecha y hora, y aviso de datos sintéticos.

- Resumen: cantidad de filas por estado y totales de dividendos, retención, trasladable y neto de los accionistas calculados.

- Control de cobertura: acciones y participación que suma la corrida, y diferencia de dividendos y trasladable frente al total de la distribución, como la fila de control del Excel de Contabilidad.

- Parámetros de la distribución usados en la corrida.

- Tabla de accionistas, con el nombre si vino en el archivo, búsqueda por identificación o nombre, filtros por estado, tipo de contribuyente y concepto, y orden por columna.

- Detalle por accionista: desglose anual, tabla de cuotas, reglas aplicadas con su estado y si la trasladable se aplicó en esta respuesta.

- Lista de rechazos y errores técnicos, con fila, identificación, origen y motivo, y su descarga para devolverla a Contabilidad.

- Señal visible de reglas no confirmadas (Dicha, Desconocida o supuesto de la demo) y de cualquier inconsistencia aritmética.

- Exportación de la corrida a Excel.

**No incluye (Backlog propuesto o fuera de alcance)**

- Consultar corridas anteriores o el historial por accionista (Backlog propuesto, ítem 3; SD-01).

- Certificado de Retención (Backlog propuesto, ítem 2).

- Editar valores o registrar correcciones manuales (R16 Desconocida; SD-07 de la HU-01).

- Registrar en datos del banco la marca de trasladable aplicada (SD-06 de la HU-02).

- Contabilizar o pagar; reporte de medios magnéticos para la DIAN (Backlog propuesto, ítem 5).

## 3. Precondiciones y prerrequisitos

Las precondiciones deben cumplirse cada vez que se abre la visualización; los prerrequisitos deben estar resueltos antes de que la Fábrica Smart cierre el desarrollo.

**Precondiciones (en cada consulta)**

| ID | Precondición | Si no se cumple |
|---|---|---|
| PRE-01 | Retirada en la v0.4: la demo no tiene autenticación; la aplicación web atiende solo conexiones de la propia máquina (SG-01 de la ARQ-01) | — |
| PRE-02 | Existe una corrida, terminada, cancelada o en curso, en la sesión de la usuaria (HU-02) | Mensaje sin datos, ver AL-01 |
| PRE-03 | Cada accionista calculado trae la salida completa de la sección 7 de la HU-01 | Se marca como inconsistente, ver AL-04 |

**Prerrequisitos (antes de cerrar el desarrollo)**

| ID | Prerrequisito | Responsable | Estado | Bloquea |
|---|---|---|---|---|
| PRQ-01 | Contrato OpenAPI de la HU-01 aprobado, con los campos de salida por año, por cuota y de trazabilidad | El Analista de Negocios con la Fábrica Smart | Pendiente | Todo el desarrollo |
| PRQ-02 | HU-02 aprobada (formato de la corrida que recibe esta HU) | Delivery y usuaria funcional | Pendiente | Todo el desarrollo |
| PRQ-03 | Columnas de la tabla y de la exportación aprobadas | Usuaria funcional | Pendiente; en la demo, supuestos SD-02 y SD-05 | CA-03, CA-12 |
| PRQ-04 | Regla de presentación y redondeo de valores con fracción de centavo (R14) | Contabilidad y Tributaria | Pendiente; en la demo, supuesto SD-03 | AL-09, CA-12 |
| PRQ-05 | Uso de la exportación: solo consulta o soporte del pago | Contabilidad y Tributaria con la usuaria funcional | Pendiente; en la demo, solo consulta (SD-02) | CA-12 |

En la demo, los prerrequisitos PRQ-03, PRQ-04 y PRQ-05 se cubren con los supuestos de la sección 14. En un desarrollo real, todos deben quedar cerrados antes de iniciar.

## 4. Reglas de negocio aplicables

La visualización no calcula: muestra los valores del servicio y explica qué regla los produjo. Las reglas RV son propias de esta HU, en estado Hipótesis hasta que las valide la usuaria funcional.

| Regla | Qué aplica la HU | Estado |
|---|---|---|
| R17, R18 | Muestra la participación (con seis decimales en porcentaje) y el dividendo del accionista | Confirmada |
| R20 | Muestra el tipo de contribuyente y el concepto con los textos de Contabilidad, tal como llegaron en el archivo | Confirmada |
| R11 | Muestra la tarifa aplicada a cada accionista, tomada del parámetro, y la señala como no confirmada | Dicha (vigencia del 7,5 % por confirmar) |
| R23 | En persona natural muestra el dividendo frente al umbral, el exceso y la base del 10 %; si no supera el umbral, explica por qué la retención es 0 | Confirmada |
| R24, R26 | Muestra la trasladable, la cuota en la que se descuenta y si se aplicó en esta respuesta; si la marca de ya aplicada es sí, explica por qué vale 0 | Confirmada |
| R27 | Muestra el neto como dividendos − retención − trasladable, con el desglose | Confirmada |
| R28 | Muestra el detalle de las n cuotas | Confirmada |
| R29 | Muestra la retención repartida mes a mes en las cuotas; ya no se señala como supuesto de la demo | Confirmada el 14 dic (R29 de la HU-01) |
| R30 | En Grupo Aval muestra la trasladable fraccionada en las cuotas del parámetro | Confirmada (acuerdo vigente en PRQ-07 de la HU-01) |
| R14 | Presenta los valores con dos decimales, sin redondear los valores intermedios | Desconocida (SD-08 de la HU-01; SD-03 de esta HU) |
| R34 | Búsqueda por identificación, como hoy consulta la usuaria por cédula | Confirmada |
| RV-01 | La visualización no recalcula ni corrige: muestra los valores de la respuesta del servicio; solo suma para los totales y el control de cobertura | Hipótesis (decisión de diseño del 10 dic) |
| RV-02 | Si la suma de las cuotas no es igual al valor del año, o el neto no cuadra con su fórmula, el accionista se marca como inconsistente y no se oculta | Hipótesis (CA-09 de la HU-01) |
| RV-03 | Cada regla Dicha, Desconocida o con supuesto de la demo que se aplicó a un accionista se señala de forma visible | Hipótesis (riesgo «construir sobre reglas en estado Dicha» de la HU-01) |
| RV-04 | La identificación y el nombre buscados no viajan en la dirección web de la página | Hipótesis (RNF-05 de la HU-01) |
| RV-05 | El control de cobertura compara lo que suma la corrida con el total de la distribución, como la fila de control del Excel de Contabilidad; una diferencia distinta de cero se muestra, no se oculta | Hipótesis (hallazgos del Excel de ejemplo) |

## 5. Flujo principal

Camino exitoso para una corrida terminada.

1. La usuaria elige «Ver resultado» al terminar la corrida de la HU-02 (A-09 de la HU-02).

2. El sistema muestra el encabezado: identificador de la corrida, distribución y ejercicio, fecha y hora, y aviso de datos sintéticos.

3. Muestra el resumen: filas por estado, totales de los calculados y control de cobertura.

4. Muestra los parámetros de la distribución usados.

5. Muestra la tabla de accionistas, ordenada por número de fila del archivo.

6. La usuaria busca por identificación o nombre, filtra por estado, tipo o concepto, u ordena por una columna.

7. Abre el detalle de un accionista: desglose anual, tabla de cuotas con su fila de totales, reglas aplicadas con su estado y si la trasladable se aplicó en esta respuesta; vuelve a la tabla.

8. Revisa la lista de rechazos y errores técnicos, con su origen y motivo, y la descarga si debe devolverla a Contabilidad.

9. Exporta la corrida a Excel.

**Acciones de la usuaria**

Cada acción indica dónde está, cuándo se habilita, qué hace y qué ve la usuaria. Una acción deshabilitada se muestra en gris con el motivo al pasar el cursor.

| ID | Acción | Dónde | Habilitada cuando | Qué hace | Qué ve la usuaria | Criterio |
|---|---|---|---|---|---|---|
| V-01 | Buscar por identificación o nombre | Encima de la tabla de accionistas | Hay al menos un accionista en la corrida; la búsqueda por nombre, solo si el archivo trajo nombres | Filtra la tabla por coincidencia parcial, sin distinguir mayúsculas ni tildes | La tabla con las filas que coinciden, o «sin resultados» | CA-03, CA-24 |
| V-02 | Filtrar | Encima de la tabla de accionistas | Hay al menos un accionista en la corrida | Filtra por estado, tipo de contribuyente o concepto; los filtros se combinan | La tabla filtrada y la cantidad de filas visibles | CA-13 |
| V-03 | Limpiar búsqueda y filtros | Encima de la tabla de accionistas | Hay una búsqueda o un filtro activos | Quita búsqueda y filtros | La tabla completa | CA-17 |
| V-04 | Ordenar | Encabezado de cada columna de la tabla | Siempre que haya filas | Ordena de forma ascendente y, con un segundo clic, descendente | La tabla ordenada y la columna marcada | CA-18 |
| V-05 | Ver detalle | Cada fila calculada de la tabla | La fila está en estado «Calculado» | Abre el detalle del accionista | Desglose anual, cuotas y trazabilidad | CA-04 a CA-08 |
| V-06 | Volver a la tabla | Detalle del accionista | Hay un detalle abierto | Cierra el detalle | La tabla con la misma búsqueda, filtros y orden | CA-19 |
| V-07 | Ver rechazos y errores | Sección «Rechazos y errores» | Hay al menos una fila rechazada o con error técnico | Muestra la lista | Fila, identificación, origen, código y motivo | CA-09 |
| V-08 | Exportar corrida | Encabezado de la visualización | La corrida terminó o fue cancelada | Descarga el .xlsx de cuatro hojas (sección 7) | El archivo «resultado_corrida_[id_corrida].xlsx» | CA-12 |
| V-09 | Descargar rechazos | Sección «Rechazos y errores» | Hay al menos una fila rechazada o con error técnico | Descarga solo los rechazos y errores, sin valores monetarios ni nombres | El archivo «rechazos_corrida_[id_corrida].xlsx» | CA-20 |
| V-10 | Nueva carga | Encabezado de la visualización | No hay corrida en curso | Vuelve a la carga (A-10 de la HU-02), previa confirmación | La advertencia «la corrida actual se perderá si no la exportó» | CA-21 |

## 6. Caminos alternativos y de excepción

Cada camino indica la condición, el comportamiento esperado y qué regla o decisión lo sustenta.

| ID | Condición | Comportamiento esperado | Sustento |
|---|---|---|---|
| AL-01 | No hay corrida en la sesión | Mensaje «No hay resultados para mostrar» y enlace a la carga (HU-02) | PRE-02 |
| AL-02 | La corrida sigue en curso | Muestra los resultados recibidos hasta el momento, con el avance; los totales y el control de cobertura se marcan como parciales; V-08 y V-10 quedan deshabilitadas | HU-02, paso 8 |
| AL-03 | Ningún accionista se calculó (todos rechazados o con error) | Resumen con totales en cero, control de cobertura en cero y la lista de rechazos y errores | POST-01 de la HU-02 |
| AL-04 | Una respuesta no cuadra (suma de cuotas distinta del año, neto distinto de su fórmula) o le falta un campo | Marca al accionista como inconsistente, muestra la diferencia y no corrige los valores; deja el hecho en el log técnico sin datos personales | RV-02 |
| AL-05 | La búsqueda no encuentra coincidencias | Mensaje «Sin resultados» y acción V-03 | R34 |
| AL-06 | Persona natural con dividendo que no supera el umbral | Retención 0 con la explicación «No supera el umbral por [diferencia]» | R23; CA-07 de la HU-01 |
| AL-07 | Accionista con la marca de trasladable ya aplicada en sí | Trasladable 0 con la explicación «Ya descontada en un pago anterior» | R26; CA-08 de la HU-01 |
| AL-08 | Accionista de Grupo Aval | Trasladable repartida en las cuotas del parámetro, con la señal de supuesto SD-04 de la HU-01 | R30 |
| AL-09 | Un valor tiene fracción de centavo (por ejemplo, la trasladable de Grupo Aval dividida en 12 cuotas) | En pantalla se muestra con dos decimales y la nota «valor redondeado para presentación»; el detalle y la exportación conservan el valor exacto | R14; SD-03 |
| AL-10 | Falla la exportación o la descarga de rechazos | Mensaje de error; la visualización conserva la corrida y permite reintentar | RNF-06 |
| AL-11 | La usuaria intenta salir o la sesión está por expirar | Advierte que la corrida se perderá y sugiere exportarla | SD-04; SD-05 de la HU-02 |
| AL-12 | Retirado en la v0.4: la demo no tiene autenticación | — | — |
| AL-13 | La participación que suma la corrida supera el 100 % | Muestra la alerta «Las acciones del archivo superan el total de acciones de la distribución; revise el parámetro total de acciones»; no oculta ni corrige valores | RV-05 |
| AL-14 | El archivo no trajo la columna nombre | La tabla, el detalle y la exportación omiten el nombre; la búsqueda es solo por identificación | SD-05 |

## 7. Datos de entrada y de salida

Contrato propuesto (Hipótesis): los nombres son provisionales y siguen el OpenAPI de la HU-01 (PRQ-01) y la salida de la HU-02. Formato en pantalla: punto de miles y coma decimal; pesos con dos decimales; porcentajes de participación con seis decimales.

**Entrada**

La corrida que entrega la HU-02 (sección 7 de la HU-02, salida): encabezado, parámetros usados, estado de cada fila, nombre si vino y la respuesta completa del servicio para cada accionista calculado.

**Diccionario de datos: resumen**

| Campo | Tipo y formato | Origen | Nota |
|---|---|---|---|
| Identificador de la corrida | Texto | HU-02 (id_corrida) | — |
| Distribución y ejercicio | Texto y año | Parámetros | — |
| Fecha y hora de la corrida | dd/mm/aaaa hh:mm | HU-02 | — |
| Filas por estado | Enteros: total, calculadas, rechazadas por el formulario, rechazadas por el servicio, error técnico, pendientes | HU-02 | La suma es igual al total |
| Totales de calculados | Pesos: dividendos, retención en la fuente, trasladable y neto | Suma de las respuestas | Neto = dividendos − retención − trasladable |
| Parámetros | Los de la sección 7 de la HU-02, con el umbral en UVT y en pesos | Parámetros | Iguales a los enviados |
| Aviso | Texto fijo | — | «Datos sintéticos; reglas en estado Dicha o Desconocida señaladas» |

**Diccionario de datos: control de cobertura (supuesto SD-07)**

| Campo | Tipo y formato | Cálculo | Nota |
|---|---|---|---|
| Acciones de la corrida | Entero | Suma del número de acciones de los accionistas calculados | Equivale al total de acciones de la fila de totales del Excel |
| Participación de la corrida | Porcentaje con seis decimales | Suma de las participaciones de las respuestas | Si supera el 100 %, ver AL-13 |
| Dividendos: corrida, distribución y diferencia | Pesos | Suma de dividendos del año de los calculados; total de la distribución según el parámetro usado; diferencia = corrida − distribución | Equivale a la fila de control del Excel |
| Trasladable: corrida, total y diferencia | Pesos | Suma de la trasladable de los calculados; trasladable total del parámetro; diferencia = corrida − total | Equivale a la fila de control del Excel |
| Leyenda | Texto fijo | — | «Una diferencia negativa indica que la corrida no incluye todas las acciones de la distribución» |

**Diccionario de datos: tabla de accionistas**

Orden por defecto: número de fila del archivo (SD-08).

| Columna | Tipo y formato | Origen | Equivalente en el Excel de Contabilidad |
|---|---|---|---|
| Fila | Entero (fila de la hoja) | HU-02 | «No.» (consecutivo) |
| Identificación | Texto | Archivo | «No. IDENTIF.» |
| Nombre | Texto; solo si vino en el archivo | Archivo | «NOMBRE DEL ACCIONISTA» |
| Tipo de contribuyente | Texto | Archivo | «TIPO DE CONTRIBUYENTE» |
| Concepto | Texto | Archivo | «CONCEPTO RTE FUENTE» |
| Participación | Porcentaje con seis decimales | Servicio | «% PARTICIPACION» (el Excel la muestra con dos decimales) |
| Dividendos del año | Pesos | Servicio | «DIVIDENDOS LIQUIDADOS AÑO» |
| Retención del año | Pesos | Servicio | «RTE FTE AÑO» |
| Trasladable | Pesos | Servicio | «RTE FTE TRASLADABLE» |
| Neto del año | Pesos | Servicio | «TOTAL A PAGAR AÑO» |
| Estado y señales | Texto e indicadores: «Calculado», reglas no confirmadas, inconsistencia | HU-02 y RV-02, RV-03 | No existe |

**Diccionario de datos: detalle por accionista**

| Sección | Campo | Tipo y formato | Origen |
|---|---|---|---|
| Desglose anual | Participación | Porcentaje con seis decimales | Servicio |
| Desglose anual | Dividendos del año | Pesos | Servicio |
| Desglose anual | Base de la retención; en persona natural, umbral en pesos y exceso | Pesos | Servicio |
| Desglose anual | Tarifa aplicada | Porcentaje, del parámetro del concepto | Servicio |
| Desglose anual | Retención del año, trasladable y neto del año | Pesos | Servicio |
| Desglose anual | Trasladable aplicada en esta respuesta | Sí o No | Servicio |
| Desglose anual | Explicación | Texto de AL-06 o AL-07, si aplica | Visualización |
| Cuotas | Cuota | Entero de 1 a n | Servicio |
| Cuotas | Dividendos, retención, trasladable y neto de la cuota | Pesos | Servicio; la cuota 1 equivale a las columnas del mes del Excel |
| Cuotas | Fila de totales | Pesos | Suma de las cuotas; debe ser igual al año (RV-02) |
| Trazabilidad | Parámetros usados | Conjunto | Servicio |
| Trazabilidad | Reglas aplicadas | Por regla: identificador (por ejemplo, R11), descripción corta, estado (Confirmada, Dicha, Hipótesis o Desconocida) y supuesto asociado (por ejemplo, SD-01 de la HU-01) | Servicio |

**Diccionario de datos: rechazos y errores**

| Columna | Tipo y formato | Origen |
|---|---|---|
| Fila | Entero (fila de la hoja) | HU-02 |
| Identificación | Texto (vacía si la fila no la trajo) | Archivo |
| Origen | «Formulario», «Servicio» o «Técnico» | HU-02 |
| Columna | Texto; solo en rechazos del formulario | HU-02 |
| Código | Texto | HU-02 o servicio |
| Motivo | Texto en español | HU-02 o servicio |

**Exportación a Excel (supuesto SD-02)**

Archivo «resultado_corrida_[id_corrida].xlsx», sin macros. Cada hoja declara que los datos son sintéticos. Los valores se exportan como números exactos, con formato de dos decimales, no como texto.

| Hoja | Columnas, en este orden |
|---|---|
| Resumen | Encabezado de la corrida; parámetros; filas por estado; totales de calculados; control de cobertura; aviso |
| Accionistas | Fila, Identificación, Nombre (si vino), Tipo de contribuyente, Concepto, Acciones, Participación, Dividendos del año, Retención del año, Trasladable, Neto del año, Trasladable aplicada en esta respuesta, Reglas no confirmadas, Estado. Una fila por accionista calculado |
| Cuotas | Fila, Identificación, Cuota, Dividendos, Retención, Trasladable, Neto. Una fila por accionista calculado y cuota |
| Rechazos | Fila, Identificación, Origen, Columna, Código, Motivo |

La descarga de rechazos (V-09) es un archivo aparte, «rechazos_corrida_[id_corrida].xlsx», con solo la hoja «Rechazos».

## 8. Criterios de aceptación

Las cifras son sintéticas y salen de la corrida de prueba de la HU-02 (archivo de 8 accionistas, sección 11 de la HU-02) con los parámetros de la HU-01 (UVT 40.000, umbral 12.000.000, dividendos anuales 96.000.000.000, trasladable total 400.000.000,00, total de acciones 8.000.000.000, 12 cuotas, mes a mes).

| ID y escenario | Dado | Cuando | Entonces | Estado |
|---|---|---|---|---|
| CA-01 Resumen | La corrida de prueba terminada | Se abre la visualización | 8 filas: 6 calculadas, 1 rechazada por el formulario, 1 rechazada por el servicio, 0 errores técnicos, 0 pendientes; totales: dividendos 2.021.998.800,00; retención 44.100.000,00; trasladable 8.424.995,00; neto 1.969.473.805,00 | Confirmada (R27); cifras sujetas a SD-01 y SD-02 de la HU-01 |
| CA-02 Parámetros visibles | La misma corrida | Se revisan los parámetros | Muestra UVT 40.000, umbral 300 UVT = 12.000.000,00, las seis tarifas por concepto, 12 cuotas y trasladable total 400.000.000,00, iguales a los enviados | Aplica siempre (CA-15 de la HU-01) |
| CA-03 Búsqueda por identificación | La misma corrida | La usuaria busca «ID-0005» (V-01) | Una fila: «Natural Domiciliado», concepto «>300 UVT - 10%», participación 0,031250 %, dividendos 30.000.000,00, retención 1.800.000,00, trasladable 125.000,00, neto 28.075.000,00; la identificación no aparece en la dirección web | Confirmada (R34); RV-04 Hipótesis |
| CA-04 Detalle jurídica domiciliada 7,5 % | El accionista ID-0001 | Se abre su detalle (V-05) | Participación 0,187500 %; dividendos 180.000.000,00; tarifa 7,5 % señalada como no confirmada; retención 13.500.000,00; trasladable 750.000,00, aplicada en esta respuesta; neto 165.750.000,00 | Dicha (R11; SD-01 de la HU-01) |
| CA-05 Cuotas mes a mes | El detalle de ID-0001 | Se revisa la tabla de cuotas | Cuota 1: dividendos 15.000.000,00; retención 1.125.000,00; trasladable 750.000,00; neto 13.125.000,00. Cuotas 2 a 12: dividendos 15.000.000,00; retención 1.125.000,00; trasladable 0,00; neto 13.875.000,00. Fila de totales: 180.000.000,00; 13.500.000,00; 750.000,00; 165.750.000,00 | Confirmada (R29, 14 dic; CA-11 de la HU-01) |
| CA-06 Persona natural sobre el umbral | El detalle de ID-0005 | Se abre | Dividendos 30.000.000,00; umbral 12.000.000,00; exceso 18.000.000,00; base del 10 % igual al exceso; retención 1.800.000,00 | Confirmada (R23) |
| CA-07 Persona natural bajo el umbral | El detalle de ID-0006 | Se abre | Participación 0,012499 %; dividendos 11.998.800,00; retención 0,00 con la explicación «No supera el umbral por 1.200,00»; trasladable 49.995,00; neto 11.948.805,00 | Confirmada (R23; CA-07 de la HU-01) |
| CA-08 Trasladable ya aplicada | La corrida de prueba 2 con ID-0009 (15.000.000 acciones, «Juridica Domiciliado», concepto «7,5%», marca de ya aplicada en «Sí») | Se abre su detalle | Dividendos 180.000.000,00; retención 13.500.000,00; trasladable 0,00 con la explicación «Ya descontada en un pago anterior»; neto 166.500.000,00; trasladable aplicada en esta respuesta: No | Confirmada (R26; CA-08 de la HU-01) |
| CA-09 Rechazos | La corrida de prueba | Se abre la lista de rechazos (V-07) | Dos registros: fila 8 (ID-0007), origen «Formulario», columna concepto_retencion, motivo «Contabilidad debe completarlo con RUT o carta»; fila 9 (ID-0008), origen «Servicio», con su código y el motivo «sin regla definida» | Confirmada (R19); R35 Desconocida |
| CA-10 Reglas no confirmadas | La corrida de prueba | Se revisan la tabla y los detalles | Los accionistas con concepto «7,5%», «10%» o «>300 UVT - 10%» llevan la señal de R11 (Dicha); ninguno lleva señal por R29, que quedó Confirmada; los de «Exento por norma» y «Grupo Empresarial» no llevan la de R11 | Hipótesis (RV-03) |
| CA-11 Inconsistencia | Una corrida simulada en la que la suma de las cuotas de un accionista no es igual a su valor del año | Se abre la visualización | El accionista aparece como inconsistente, con la diferencia; los valores no se corrigen; los demás se muestran normalmente | Hipótesis (RV-02) |
| CA-12 Exportación | La corrida de prueba | La usuaria exporta (V-08) | Un .xlsx con 4 hojas: «Resumen» con los totales de CA-01 y el control de CA-22; «Accionistas» con 6 filas y las columnas de la sección 7 sin la de nombre (el archivo de prueba no la trae); «Cuotas» con 72 filas (6 × 12); «Rechazos» con 2 filas; valores numéricos exactos y aviso de datos sintéticos en cada hoja | Supuesto SD-02 (PRQ-03, PRQ-05) |
| CA-13 Filtro por concepto | La corrida de prueba | La usuaria filtra por «>300 UVT - 10%» (V-02) | Dos filas: ID-0005 e ID-0006; el indicador muestra «2 de 6» | Hipótesis |
| CA-14 Sin corrida | Una sesión sin corrida | Se abre la visualización | Mensaje «No hay resultados para mostrar» y enlace a la carga | Aplica siempre |
| CA-15 Privacidad en logs | La corrida de prueba | Se abre la visualización, se busca y se exporta, y luego se revisan los logs técnicos | No aparecen identificaciones, nombres ni valores por persona | Aplica siempre (CA-17 de la HU-01) |
| CA-16 Datos sintéticos | Un entorno de demostración | Se abre la visualización o se exporta | La pantalla y el archivo declaran que los datos son sintéticos | Aplica en el MVP (CA-18 de la HU-01) |
| CA-17 Limpiar búsqueda y filtros | El filtro de CA-13 activo | La usuaria limpia (V-03) | La tabla vuelve a mostrar las 6 filas calculadas y V-03 queda deshabilitada | Hipótesis |
| CA-18 Ordenar | La corrida de prueba | La usuaria ordena por «Neto del año» de forma descendente (V-04) | El orden es ID-0003, ID-0004, ID-0002, ID-0001, ID-0005, ID-0006 | Hipótesis |
| CA-19 Volver conserva la vista | El filtro de CA-13 activo y el detalle de ID-0005 abierto | La usuaria vuelve a la tabla (V-06) | La tabla mantiene el filtro, la búsqueda y el orden que tenía | Hipótesis |
| CA-20 Descargar rechazos | La corrida de prueba | La usuaria descarga los rechazos (V-09) | Un .xlsx con los 2 registros de CA-09; sin valores monetarios ni nombres; el nombre del archivo no contiene datos personales | Hipótesis |
| CA-21 Nueva carga | Una corrida terminada | La usuaria elige nueva carga (V-10) | Aparece la advertencia «la corrida actual se perderá si no la exportó»; al confirmar, vuelve a la carga con los parámetros conservados | Hipótesis (SD-04) |
| CA-22 Control de cobertura | La corrida de prueba | Se revisa el resumen | Acciones de la corrida 168.499.900; participación 2,106249 %; dividendos de la corrida 2.021.998.800,00 frente a 96.000.000.000,00 de la distribución, diferencia −93.978.001.200,00; trasladable 8.424.995,00 frente a 400.000.000,00, diferencia −391.575.005,00; con la leyenda de diferencia negativa | Hipótesis (RV-05; SD-07) |
| CA-23 Participación mayor al 100 % | Una corrida simulada cuyo total de acciones del parámetro es menor que la suma de acciones del archivo | Se abre la visualización | Aparece la alerta de AL-13; los valores se muestran sin corregir | Hipótesis (RV-05) |
| CA-24 Nombre del accionista | Una corrida cuyo archivo trajo la columna nombre | Se abre la visualización y se busca por parte de un nombre | La tabla, el detalle y la hoja «Accionistas» muestran el nombre sin espacios sobrantes; la búsqueda por nombre encuentra la fila sin distinguir mayúsculas ni tildes; el nombre no aparece en la dirección web ni en los logs técnicos | Hipótesis (SD-05; RV-04) |
| CA-25 Caso de referencia: Excel de Contabilidad | La corrida del caso de referencia de la HU-02 (CA-20 de la HU-02) | Se abre la visualización y se exporta | Para cada uno de los 18 accionistas, los valores del año coinciden a dos decimales con las columnas del año del Excel, y la cuota 1 con sus columnas del mes; el control de cobertura coincide con la fila de control del Excel | Confirmada (verificación del 10 dic); valores esperados en el slot `hu_01_excel_ejemplo_dividendos` |

## 9. Postcondiciones

Lo que debe ser cierto después de consultar o exportar, en éxito y en fallo.

| ID | Postcondición | Caso |
|---|---|---|
| POST-01 | Los valores mostrados y exportados son exactamente los de la respuesta del servicio, sin recalcular | Éxito |
| POST-02 | Los totales y el control de cobertura son la suma exacta de los accionistas calculados, y el neto total es igual a dividendos − retención − trasladable | Éxito |
| POST-03 | La visualización no modifica la corrida, el aplicativo del banco ni la marca de trasladable | Éxito y fallo |
| POST-04 | Al cerrar la sesión no queda copia de la corrida en el servidor; solo los archivos exportados, si la usuaria los descargó | Éxito y fallo |
| POST-05 | Toda inconsistencia aritmética, diferencia de cobertura o regla no confirmada queda visible en pantalla y en la exportación | Éxito |
| POST-06 | Ninguna búsqueda, filtro u orden cambia los valores; solo cambia qué filas se ven y en qué orden | Éxito |

## 10. Requisitos no funcionales

Son propuestas de GFT, a validar con Delivery y con el banco. Donde el banco no ha dado un dato, no se fija un número: queda como pregunta abierta.

| ID | Categoría | Requisito | Medida o verificación | Estado |
|---|---|---|---|---|
| RNF-01 | Usabilidad | Pantallas en español; valores en formato colombiano (punto de miles y coma decimal); explicación en lenguaje de negocio de cada retención o trasladable en cero; acciones deshabilitadas con su motivo visible | Revisión con la usuaria funcional | Propuesta |
| RNF-02 | Rendimiento | La tabla de una corrida real (unos 134 accionistas) se muestra, busca, filtra y ordena sin espera perceptible | Meta de tiempo por acordar con Delivery y la usuaria; sin número acordado | Por definir |
| RNF-03 | Exactitud | Sumas con aritmética decimal exacta; dos decimales solo en la presentación; exportación con el valor exacto | Diferencia 0 frente a la suma de las respuestas | Propuesta; redondeo por confirmar (R14) |
| RNF-04 | Seguridad | La demo no tiene autenticación: sin usuarios, contraseñas ni roles, en la misma aplicación web que la HU-02, que escucha solo en 127.0.0.1. Si el banco decide continuar, la autenticación se conecta mediante un adaptador | Revisión de que la aplicación web solo escucha en la propia máquina | Respondido el 14 dic: sin autenticación en la demo (PA-ARQ-02 de la ARQ-01) |
| RNF-05 | Privacidad | Identificaciones, nombres y valores fuera de los logs técnicos y de la dirección web; nombres de archivos exportados sin datos personales; la descarga de rechazos no lleva nombres ni valores | Revisión de logs, direcciones y archivos en pruebas | Propuesta |
| RNF-06 | Exportación | Archivos .xlsx sin macros, con valores numéricos (no texto) | Apertura y revisión de los archivos en Excel | Propuesta |
| RNF-07 | Portabilidad | En la misma aplicación web que el formulario de la HU-02, en la MacBook Pro, sin servidor de aplicaciones (ARQ-01) | Ejecución de la demo en la MacBook Pro | Por ahora no se despliega en el banco (PRQ-06 de la HU-02) |
| RNF-08 | Accesibilidad | Tablas con encabezados; navegable con teclado; señales que no dependan solo del color | Revisión de accesibilidad | Propuesta |
| RNF-09 | Compatibilidad | Funciona en el navegador corporativo del banco | Prueba en ese navegador | Desconocida |
| RNF-10 | Calidad de pruebas | Cada criterio de aceptación y cada acción con al menos una prueba automatizada trazable | Matriz de trazabilidad entre acción, CA, regla y prueba | Propuesta |

## 11. Datos de prueba

**Corrida de prueba 1:** el resultado del archivo sintético de la HU-02 (sección 11 de la HU-02). Resultado esperado por accionista calculado:

| Fila | Identificación | Tipo y concepto | Participación | Dividendos | Retención | Trasladable | Neto |
|---|---|---|---|---|---|---|---|
| 2 | ID-0001 | Juridica Domiciliado, 7,5% | 0,187500 % | 180.000.000,00 | 13.500.000,00 | 750.000,00 | 165.750.000,00 |
| 3 | ID-0002 | Juridica No Domiciliado, 10% | 0,300000 % | 288.000.000,00 | 28.800.000,00 | 1.200.000,00 | 258.000.000,00 |
| 4 | ID-0003 | Juridica Domiciliado, Exento por norma | 1,125000 % | 1.080.000.000,00 | 0,00 | 4.500.000,00 | 1.075.500.000,00 |
| 5 | ID-0004 | Juridica Domiciliado, Grupo Empresarial | 0,450000 % | 432.000.000,00 | 0,00 | 1.800.000,00 | 430.200.000,00 |
| 6 | ID-0005 | Natural Domiciliado, >300 UVT - 10% | 0,031250 % | 30.000.000,00 | 1.800.000,00 | 125.000,00 | 28.075.000,00 |
| 7 | ID-0006 | Natural Domiciliado, >300 UVT - 10% | 0,012499 % | 11.998.800,00 | 0,00 | 49.995,00 | 11.948.805,00 |
| Total | | | 2,106249 % | 2.021.998.800,00 | 44.100.000,00 | 8.424.995,00 | 1.969.473.805,00 |

La participación de ID-0006 es 0,01249875 % y se muestra con seis decimales; la de la corrida es 2,10624875 %.

**Caso de referencia: Excel de ejemplo de Contabilidad.** La corrida del caso de referencia de la HU-02 (18 accionistas). Los valores esperados son las columnas del año y del mes, y la fila de control, del Excel; están en el slot `hu_01_excel_ejemplo_dividendos` y no se copian aquí (CA-25).

Otras corridas de prueba:

- Corrida 2: ID-0009, igual a ID-0001 pero con la marca de trasladable ya aplicada en «Sí» (CA-08).

- Corrida 3: respuesta simulada con la suma de cuotas distinta del año (CA-11).

- Corrida 4: todas las filas rechazadas (AL-03).

- Corrida 5: un accionista de Grupo Aval (AL-08 y AL-09; sin cifras esperadas hasta que se cierre PRQ-07 de la HU-01).

- Corrida 6: total de acciones del parámetro menor que la suma de acciones del archivo (CA-23).

- Corrida 7: archivo con la columna nombre, con nombres sintéticos y espacios sobrantes (CA-24).

| Caso | Cubierto por los datos de prueba | Criterio |
|---|---|---|
| Resumen, totales y control de cobertura | Sí, corrida 1 | CA-01, CA-22 |
| Reproducción del Excel de Contabilidad | Sí, caso de referencia | CA-25 |
| Jurídica domiciliada, no domiciliada, exento y grupo empresarial | Sí, corrida 1 | CA-04, CA-10 |
| Persona natural sobre y bajo el umbral | Sí, corrida 1 | CA-06, CA-07 |
| Cuotas mes a mes | Sí, corrida 1 | CA-05 |
| Trasladable ya aplicada | Sí, corrida 2 | CA-08 |
| Inconsistencias | Sí, corridas 3 y 6 con un servicio simulado | CA-11, CA-23 |
| Búsqueda, filtros, orden y navegación | Sí, corrida 1 | CA-03, CA-13, CA-17 a CA-19 |
| Nombre del accionista | Sí, corrida 7 | CA-24 |
| Grupo Aval y fracción de centavo | Solo la presentación; sin cifras confirmadas | AL-08, AL-09 |
| Corrida de unos 134 accionistas | No; se arma como dato sintético | RNF-02 |

## 12. Hallazgos, preguntas abiertas y riesgos

La HU no se puede cerrar mientras haya preguntas abiertas que bloqueen un criterio de aceptación; la tabla indica cuál.

**Hallazgos**

- Sin historial en el MVP (SD-07 de la HU-01), el resultado existe solo mientras la sesión esté abierta; en la demo, la exportación es la única forma de conservarlo.

- Las reglas de la HU-01 reproducen exactamente las columnas de resultado del Excel de ejemplo (verificación del 10 dic), así que la tabla y la exportación pueden mostrar los mismos valores que hoy ve la usuaria.

- El Excel muestra una sola cuota mensual: sus columnas del mes corresponden a la cuota 1, con la trasladable completa; las cuotas 2 a 12 no aparecen. La visualización muestra las 12 cuotas, lo que es nuevo para la usuaria (PA-06).

- El Excel trae una fila de totales y una fila de control que compara lo que suma el archivo con el total de la distribución. En el ejemplo, las 18 filas cubren una fracción pequeña de las acciones, por eso su diferencia es grande. Esta versión agrega ese control a la visualización (RV-05).

- El Excel muestra la participación con dos decimales; para los accionistas pequeños eso se ve como 0,01 % o 0,00 %. La visualización la muestra con seis decimales.

- El Excel trae el nombre del accionista; la usuaria lo ve hoy. Esta versión lo muestra cuando viene en el archivo (SD-05).

- La trasladable de Grupo Aval repartida en cuotas puede tener fracción de centavo. Ejemplo sintético: un accionista Grupo Aval con 40.000.000 acciones tiene trasladable de 2.000.000,00; dividida en 12 cuotas da 166.666,666…, que se muestra como 166.666,67, y 12 × 166.666,67 = 2.000.000,04. La suma de las cuotas mostradas no cuadra con el año por 0,04 aunque el valor exacto sí cuadre. Depende de la regla de redondeo (R14).

- La HU-01 devuelve el estado de cada regla aplicada (CA-15 de la HU-01). Mostrarlo en pantalla y en la exportación reduce el riesgo de pagar con reglas no confirmadas.

**Preguntas abiertas**

| ID | Pregunta | A quién | Bloquea |
|---|---|---|---|
| PA-01 | ¿Las columnas de la tabla y de la exportación son las que necesita la usuaria? ¿Se mantiene el nombre del accionista? | Usuaria funcional | CA-03, CA-12, CA-24 |
| PA-02 | ¿Cómo se presentan y suman las cuotas con fracción de centavo? (R14) | Contabilidad y Tributaria | AL-09, CA-12 |
| PA-03 | ¿La demo necesita consultar corridas anteriores? Si es así, se adelanta el historial (Backlog propuesto, ítem 3) | Delivery y usuaria funcional | SD-01 |
| PA-04 | ¿La exportación es solo de consulta o puede servir como soporte del pago? | Contabilidad y Tributaria con la usuaria funcional | CA-12, PRQ-05 |
| PA-05 | ¿Cuánto tiempo debe seguir disponible la corrida en la sesión? | Usuaria funcional y líder técnico del banco | AL-11 |
| PA-06 | ¿La usuaria necesita ver las 12 cuotas o solo la primera, como en el Excel? | Usuaria funcional | CA-05, hoja «Cuotas» |
| PA-07 | ¿El control de cobertura es útil cuando la corrida no incluye a todos los accionistas, o debe mostrarse solo como información? | Contabilidad y Tributaria con la usuaria funcional | CA-22 |

**Riesgos**

| Riesgo | Efecto | Mitigación |
|---|---|---|
| La exportación se usa como soporte oficial con reglas Dicha o supuestos de la demo | Un pago con valores no confirmados | Aviso de datos sintéticos y señal de reglas no confirmadas en cada hoja; uso solo de consulta en la demo (SD-02) |
| La usuaria pierde la corrida al salir | Tiene que repetir la carga | Advertencia antes de salir y exportación (AL-11) |
| Datos personales en archivos exportados compartidos | Incumplimiento de privacidad | Nombres de archivo sin datos personales; descarga de rechazos sin nombres ni valores; datos sintéticos en la demo |
| Diferencias de presentación frente al Excel de Contabilidad | Desconfianza en el resultado | Valor exacto en el detalle y en la exportación; nota de redondeo de presentación (AL-09); caso de referencia con diferencia 0 (CA-25) |
| Una diferencia de cobertura se interpreta como error del cálculo | Alarma innecesaria | Leyenda que explica la diferencia negativa; pregunta PA-07 |

## 13. Checklist de verificación antes de entregar la HU

Tolerancia cero a errores: la HU pasa a la Fábrica Smart solo con todos los ítems marcados, o con cada ítem pendiente declarado como pregunta abierta.

- Cada cifra de los criterios de aceptación se recalculó con los parámetros de la HU-01 y coincide con la corrida de prueba de la HU-02.

- El caso de referencia del Excel de Contabilidad se reprodujo con diferencia 0 (CA-25).

- Cada criterio de aceptación cita la regla o el supuesto que lo sustenta y su estado.

- Cada acción de la usuaria (V-01 a V-10) tiene al menos un criterio de aceptación.

- Cada campo del diccionario de datos tiene tipo, formato y origen, y cada hoja de la exportación tiene sus columnas en orden.

- Ninguna regla RV aparece como confirmada sin la validación de la usuaria funcional.

- Las preguntas PA-01 a PA-07 tienen responsable y fecha, y las que bloquean un criterio están marcadas.

- La usuaria funcional validó las pantallas, las acciones, las columnas y la exportación.

- Contabilidad y Tributaria validó la presentación de valores, el control de cobertura y el uso de la exportación.

- Cada precondición tiene su camino alternativo y cada camino alternativo tiene su criterio o su motivo para quedar fuera.

- Los requisitos no funcionales sin número acordado están declarados como por definir, sin inventar metas.

- Los campos que se muestran existen en el contrato OpenAPI de la HU-01.

- El documento no contiene IPs, nombres de servidor, datos personales reales ni cifras monetarias reales del banco.

- La HU quedó cargada en el proyecto de Kora «BP - Modulo Accionistas» tras la aprobación del Analista de Negocios.

## 14. Supuestos de la demo y condiciones para un desarrollo real

La demo se construye con 8 supuestos propios, además de los de la HU-01 y la HU-02. Sus valores son sintéticos y no afirman vigencia normativa. En un desarrollo real, todos deben cerrarse antes de iniciar cualquier desarrollo.

| ID | Tema (referencia) | Supuesto en la demo | Cierre previo en un desarrollo real | A quién |
|---|---|---|---|---|
| SD-01 | Alcance de la consulta (PA-03) | Solo se visualiza la corrida actual; no hay consulta de corridas anteriores | Decidir si se adelanta el historial (Backlog propuesto, ítem 3) | Delivery y usuaria funcional |
| SD-02 | Exportación (PRQ-03, PRQ-05, PA-04) | Excel de 4 hojas con las columnas de la sección 7, solo para consulta | Aprobar columnas y definir si sirve como soporte del pago | Usuaria funcional con Contabilidad y Tributaria |
| SD-03 | Presentación de valores (R14, PRQ-04, PA-02) | Dos decimales y formato colombiano en pantalla; valor exacto en el detalle y en la exportación; nota en los valores redondeados para presentación | Definir la regla de redondeo y cómo se presentan las cuotas con fracción de centavo | Contabilidad y Tributaria |
| SD-04 | Duración de la corrida (PA-05) | La corrida vive mientras la sesión esté abierta (SD-05 de la HU-02) | Definir la duración y si se guarda | Usuaria funcional y líder técnico del banco |
| SD-05 | Nombre del accionista (PA-01) | Se muestra cuando vino en el archivo (SD-08 de la HU-02); nunca en la dirección web ni en los logs | Confirmar si se necesita y cómo se protege | Usuaria funcional |
| SD-06 | Correcciones manuales (R16) | La visualización no permite editar valores | Definir si Contabilidad corrige después del cálculo y cómo queda registrado (SD-07 de la HU-01) | Contabilidad y Tributaria |
| SD-07 | Control de cobertura (RV-05, PA-07) | Se calcula sobre los accionistas calculados y se compara con el total de la distribución del parámetro | Confirmar con Contabilidad cómo se usa cuando la corrida es parcial | Contabilidad y Tributaria con la usuaria funcional |
| SD-08 | Orden de la tabla | Por defecto, el número de fila del archivo, como el consecutivo del Excel | Confirmar el orden que prefiere la usuaria | Usuaria funcional |

Condiciones de entrada para un desarrollo real:

- Los supuestos SD-01 a SD-08 de esta HU, los de la HU-02 y los de la HU-01 están cerrados con evidencia y validados por el Analista de Negocios.

- La HU-02 está aprobada (PRQ-02) y el contrato OpenAPI está aprobado (PRQ-01).

- Las columnas de pantalla y exportación están aprobadas (PRQ-03).

- Los valores sintéticos de la demo se reemplazaron por parámetros aprobados o datos reales.
