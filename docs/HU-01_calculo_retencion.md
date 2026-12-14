# HU-01 Demo v0.3 – Calcular retención en la fuente y neto a pagar de dividendos

Módulo Accionistas, Banco Popular · Demo v0.3 · 2026-12-14 · Analista de Negocios

Versión para Kora y la Fábrica Smart: cifras sintéticas y sin nombres de personas. La versión de trabajo conserva los valores del Excel de ejemplo.

Alcance de la demo: esta HU sirve para mostrar al Banco Popular cómo funciona la Fábrica Smart. Lo que Contabilidad aún no ha definido se deja como supuesto, declarado en la sección 14; en un desarrollo real, todos esos temas deben definirse antes de iniciar cualquier desarrollo.

Cambios frente a la v0.2, con las respuestas del 14 de diciembre de 2026: la retención en la fuente se descuenta mes a mes (R29 pasa a Confirmada; cambian PRQ-06, PA-03, SD-03, CA-11, el flujo y los parámetros, y se retira CA-10); por ahora no se despliega en el banco (cambian PRQ-09, PA-10, RNF-08, RNF-12 y un riesgo); y la demo no tiene autenticación (se retiran PRE-06 y AL-10; cambian el flujo, CA-17, RNF-04 y RNF-05). Los demás cálculos y criterios no cambian.

Cambios de la v0.2 frente a la v0.1: la demo se despliega y se ejecuta en una MacBook Pro, sin WebLogic ni LDAP, según la arquitectura ARQ-01 (slot `arquitectura_solucion` del nodo Architecture). Cambian PRE-06, PRQ-09, AL-14, RNF-04, RNF-08, RNF-12, PA-10 y un riesgo de la sección 12. Las reglas, los cálculos y los criterios de aceptación no cambian.

## 1. Historia de usuario

Esta HU cubre el MVP acordado: calcular la retención en la fuente, la retención trasladable y el neto a pagar de cada accionista en una distribución de dividendos.

**Como** usuaria funcional del área de Accionistas de Banco Popular,

**quiero** que el sistema calcule, de un accionista en una distribución, los dividendos, la retención en la fuente, la retención trasladable y el neto a pagar, por año y por cada cuota mensual, con los parámetros de la distribución y el detalle de cada cálculo,

**para** dejar de restar a mano los valores del Excel de Contabilidad, pagar el valor correcto y poder sustentar cada descuento.

| Campo | Valor |
|---|---|
| ID | HU-01 (cubre de forma parcial GPD-1054: cálculo para un accionista, alcance de la demo) |
| Versión | Demo v0.3, para revisión del Analista de Negocios antes de compartir con Delivery y la Fábrica Smart |
| Fuentes | Sesiones con Contabilidad y Tributaria (7 dic), inventario de reglas (34 reglas), Excel de ejemplo de dividendos, diagramas AS-IS y TO-BE, arquitectura ARQ-01, respuestas del 14 dic (R29, despliegue y autenticación) |
| Estado de las reglas | 27 Confirmadas, 2 Dicha y 5 Desconocida (ninguna Hipótesis); ver sección 4 |
| Aprobación | Pendiente: Contabilidad y Tributaria (reglas y cifras) y Delivery (alcance) |

## 2. Alcance

El MVP es un API autónomo que calcula; no reemplaza el aplicativo del banco ni genera documentos.

**Incluye**

- Cálculo por accionista de dividendos, retención en la fuente, retención trasladable y neto a pagar, por año y por cuota mensual (12 cuotas).

- Consulta de un accionista por solicitud (decisión de la demo, SD-12); la lista de 1..n accionistas queda en el Backlog propuesto.

- Parámetros de la distribución recibidos como entrada: utilidades decretadas o dividendo por acción, total de acciones, UVT, umbral de 300 UVT, tarifas, número de cuotas y trasladable total. La retención se descuenta siempre mes a mes (R29).

- Detalle y trazabilidad de cada cálculo, con los parámetros usados.

- Datos sintéticos declarados como tales mientras el banco no entregue acceso a datos.

**No incluye (Backlog propuesto, por priorizar con Delivery)**

- Certificado de Retención.

- Historial de pagos y retenciones por accionista, y acumulado de quien no cobra.

- Corrida masiva de más de 8.000 accionistas.

- Reporte de medios magnéticos para la DIAN.

- Integración con el aplicativo del banco (fase posterior, previa revisión del banco).

- Carga del Excel de Contabilidad, asignación del tipo de contribuyente y del concepto (los asigna Contabilidad), y contabilización del pago.

## 3. Precondiciones y prerrequisitos

Las precondiciones deben cumplirse en cada llamada al servicio; los prerrequisitos deben estar resueltos antes de que la Fábrica Smart cierre el desarrollo.

**Precondiciones (en cada ejecución)**

| ID | Precondición | Si no se cumple |
|---|---|---|
| PRE-01 | La distribución está decretada y llega con utilidades decretadas (o dividendo por acción) y el total de acciones, mayor que cero | Rechazo, ver AL-01 |
| PRE-02 | Cada accionista llega con identificación, número de acciones, tipo de contribuyente y concepto de retención | Rechazo del accionista, ver AL-02 y AL-03 |
| PRE-03 | El concepto nunca está vacío: si falta, Contabilidad lo completa con RUT o carta antes de enviar (R19) | Rechazo del accionista, ver AL-03 |
| PRE-04 | Los parámetros de la distribución están completos y vigentes: UVT, umbral de 300 UVT, tarifas por concepto, número de cuotas y retención trasladable total | Rechazo, ver AL-04 |
| PRE-05 | Cada accionista trae la marca de trasladable ya aplicada (sí o no) | Rechazo del accionista, ver AL-05 |
| PRE-06 | Retirada en la v0.3: la demo no tiene autenticación; el servicio atiende solo conexiones de la propia máquina (SG-01 de la ARQ-01) | — |

**Prerrequisitos (antes de cerrar el desarrollo)**

| ID | Prerrequisito | Responsable | Estado | Bloquea |
|---|---|---|---|---|
| PRQ-01 | Contrato OpenAPI revisado y aprobado | El Analista de Negocios con la Fábrica Smart | Pendiente | Todo el desarrollo |
| PRQ-02 | Contabilidad no enviará otro Excel por ahora: el Excel de ejemplo recibido es la única referencia y los casos que no cubre se arman como datos sintéticos declarados; se reabre solo para un registro de persona natural no domiciliada (PA-08) | Contabilidad y Tributaria | Reabierto para un caso (PA-08) | Validación de los casos que el Excel no cubre |
| PRQ-03 | Valor de la UVT de esta distribución, que llega como parámetro de entrada (R21, R22) | Contabilidad y Tributaria | Pendiente; en la demo, supuesto SD-02 | CA-06 y CA-07 |
| PRQ-04 | Vigencia de la tarifa de 7,5 % para jurídica domiciliada (R11) | Contabilidad y Tributaria | Pendiente; en la demo, supuesto SD-01 | CA-02 |
| PRQ-05 | Base del 10 % en persona natural: exceso sobre 300 UVT o total (R23) | Contabilidad y Tributaria | Resuelto el 9 dic: exceso, según el Excel de ejemplo (R23) | CA-06 y CA-07 |
| PRQ-06 | Momento del descuento de la retención: primer pago o mes a mes (R29) | Contabilidad y Tributaria con la usuaria funcional | Resuelto el 14 dic: mes a mes (R29) | Ninguno |
| PRQ-07 | Acuerdo vigente de Grupo Aval: fraccionamiento en 12 o 6 meses, y si cubre también el pago de sus dividendos (R30) | Contabilidad y Tributaria | Pendiente; en la demo, supuesto SD-04 | CA-05 |
| PRQ-08 | Decisión: un accionista o lista de 1..n | Usuaria funcional y desarrollo | Resuelto para la demo: un accionista (SD-12) | CA-12 y CA-13 |
| PRQ-09 | Destino de producción en el banco y si el banco acepta .NET 10 y Node.js (PA-ARQ-01 de la ARQ-01) | Líder técnico del banco y Delivery | Resuelto el 14 dic: por ahora no se despliega en el banco; la demo corre solo en la MacBook Pro. Se retoma si el banco decide continuar | Ninguno en la demo |
| PRQ-10 | Datos sintéticos declarados como tales, hasta que el banco dé acceso a datos | El Analista de Negocios y la Fábrica Smart | Pendiente | Pruebas |

En la demo, los prerrequisitos PRQ-03, PRQ-04 y PRQ-07 se cubren con los supuestos de la sección 14. En un desarrollo real, todos deben quedar cerrados antes de iniciar.

## 4. Reglas de negocio aplicables

Las reglas salen del inventario (34 reglas activas: 27 Confirmada, 2 Dicha, 0 Hipótesis, 5 Desconocida; R5 eliminada por duplicar R26). Una regla es Confirmada cuando tiene evidencia citada con minuto (Excel de ejemplo o transcripción) y el Analista de Negocios la valida; la norma de soporte no está citada todavía.

| Regla | Qué aplica la HU | Estado |
|---|---|---|
| R1, R15 | Se calcula por accionista y por distribución; el cálculo es anual, cuando hay distribución de utilidades | R1 y R15 Confirmadas |
| R4, R17, R18 | Participación = acciones del accionista ÷ total de acciones; dividendo = utilidades decretadas × participación; la retención se calcula sobre el dividendo del accionista | Confirmada |
| R2, R3, R19, R20 | El tipo de contribuyente y el concepto son dos campos que asigna Contabilidad; el concepto nunca está vacío; exento por norma y grupo empresarial no tienen retención | R2, R3, R19 y R20 Confirmadas |
| R11 | Tarifas: 7,5 % jurídica domiciliada, 10 % jurídica no domiciliada, 10 % persona natural sobre 300 UVT, 0 % exento y grupo empresarial | Dicha (vigencia del 7,5 % por confirmar) |
| R12, R30 | Exentos y grupo empresarial: retención 0 %. Grupo Aval: sin retención y trasladable en 12 o 6 meses según acuerdo | R12 y R30 Confirmadas (el acuerdo vigente de Aval llega como parámetro, PRQ-07) |
| R21, R22 | La UVT es un parámetro externo; el umbral es 300 UVT | R21 y R22 Confirmadas (el valor de la UVT llega como parámetro, PRQ-03) |
| R23 | En persona natural, el 10 % se aplica solo sobre el exceso de 300 UVT: (dividendo − 300 UVT) × 10 %; si no supera el umbral, 0 | Confirmada |
| R24, R25 | Trasladable: retención practicada al banco, repartida por participación entre todos los accionistas, incluidos los exentos; solo en ejercicios con utilidades pagadas (hoy 2020 y 2021) | R24 y R25 Confirmadas |
| R26 | La trasladable se descuenta una sola vez, con el primer pago, a todos los accionistas excepto Grupo Aval, y el sistema recuerda que ya se descontó | Confirmada |
| R27 | Neto a pagar = dividendos − retención del año − trasladable | Confirmada |
| R28 | Los dividendos se liquidan y pagan mes a mes, en 12 cuotas | Confirmada |
| R29 | La retención en la fuente se descuenta mes a mes: la retención del año ÷ 12 en cada cuota | Confirmada (respuesta del 14 dic; coincide con las columnas mensuales del Excel) |
| R6 a R9 | Venta parcial y pago atrasado: la retención ya practicada no se traslada al comprador ni se repite | R6 a R9 Confirmadas (usuaria funcional, 2 y 7 dic); fuera del cálculo del MVP, ver AL-08 |
| R13, R14, R16 | Sucesiones, redondeo y moneda, correcciones manuales posteriores | Desconocida; ver AL-09 y la sección 12 |
| R31 | Qué dispara un recálculo | Desconocida; ver AL-12 |
| R32, R33 | Contabilización al cobrar y acumulación de quien no cobra | R32 Confirmada y R33 Dicha; Backlog propuesto, no entra en esta HU |

## 5. Flujo principal

Camino exitoso para una distribución y un accionista, con los parámetros ya definidos.

1. La usuaria funcional (o, más adelante, el aplicativo del banco) envía la solicitud: parámetros de la distribución y los datos de un accionista.

2. La demo no tiene autenticación: el servicio atiende solo conexiones de la propia máquina (SG-01 de la ARQ-01).

3. El servicio valida la estructura y las precondiciones PRE-01 a PRE-05; rechaza con motivo lo que no cumple.

4. Calcula la participación (acciones ÷ total de acciones), los dividendos del año (utilidades decretadas × participación) y los dividendos de cada cuota (año ÷ número de cuotas).

5. Determina la retención en la fuente del año según el tipo de contribuyente y el concepto; en persona natural solo si el dividendo anual supera el umbral de 300 UVT.

6. Calcula la retención trasladable del accionista (trasladable total × participación); si la marca indica que ya se descontó, vale cero.

7. Reparte la retención del año en partes iguales entre las cuotas (mes a mes, R29) y carga la trasladable en la primera cuota, o la fracciona en las cuotas del parámetro si es Grupo Aval (R26, R30).

8. Calcula el neto a pagar del año y de cada cuota.

9. Registra la traza del cálculo: parámetros usados, reglas aplicadas y su estado, sin datos personales en los logs técnicos.

10. Devuelve el resultado por accionista, con el detalle del cálculo y la indicación de que la trasladable se aplicó en esta respuesta, para que quien llama la registre (quién la persiste está por decidir, ver sección 12).

El redondeo y la moneda no están definidos (R14): el MVP no redondea valores intermedios y deja el redondeo final como parámetro por confirmar.

## 6. Caminos alternativos y de excepción

Cada camino indica la condición, el comportamiento esperado y qué regla o decisión lo sustenta. Los marcados como por definir no se construyen hasta que Contabilidad responda.

| ID | Condición | Comportamiento esperado | Sustento |
|---|---|---|---|
| AL-01 | La distribución llega sin utilidades decretadas ni dividendo por acción, o el total de acciones es cero | Rechaza toda la solicitud con un motivo claro; no calcula nada | PRE-01 |
| AL-02 | Un accionista llega sin identificación o con número de acciones menor o igual a cero | Rechaza la solicitud con su motivo | PRE-02 |
| AL-03 | El concepto llega vacío, o el tipo y el concepto no forman una combinación válida de la sección 7 | Rechaza a ese accionista e indica que Contabilidad debe completarlo con RUT o carta; no adivina un valor por defecto | R19, R20 |
| AL-04 | Falta un parámetro de la distribución (UVT, umbral, tarifa, cuotas) | Rechaza toda la solicitud e indica el parámetro faltante; nunca usa un valor escrito en el código | PRE-04 |
| AL-05 | Falta la marca de trasladable ya aplicada | Rechaza a ese accionista; no asume que no se ha descontado | PRE-05, R26 |
| AL-06 | El ejercicio no tuvo trasladable (trasladable total igual a cero) | Calcula normalmente con trasladable cero para todos | R25 |
| AL-07 | Accionista de Grupo Aval | Retención en la fuente cero; trasladable fraccionada en 12 o 6 cuotas según el parámetro; el acuerdo vigente está por confirmar; en la demo, supuesto SD-04 | R30 |
| AL-08 | Pago atrasado de periodos anteriores, o comprador tras una venta parcial | Fuera del MVP: el servicio no infiere el historial; la marca de trasladable ya aplicada evita repetir el descuento y quien llama informa los valores a considerar. Por definir con Contabilidad | R6 a R9 |
| AL-09 | Heredero de una sucesión o adjudicación a varios herederos | Fuera del MVP: se rechaza como caso no soportado, con motivo | R13 |
| AL-10 | Retirado en la v0.3: la demo no tiene autenticación | — | — |
| AL-11 | Backlog propuesto (la demo procesa un accionista, SD-12): En una lista, algunos accionistas son válidos y otros no | Devuelve el resultado de los válidos y el rechazo con motivo de los inválidos; el resumen indica cuántos de cada uno | PRQ-08 |
| AL-12 | Cambian los accionistas o los parámetros entre dos cálculos | Cada solicitud se calcula de forma independiente con sus propios datos; qué dispara un recálculo oficial está por definir; en la demo, supuesto SD-07 | R31 |
| AL-13 | El dividendo anual de una persona natural es exactamente igual al umbral | Retención cero, porque el Excel de ejemplo usa la condición «mayor que»; confirmar con Contabilidad | R23 |
| AL-14 | Falla una dependencia (persistencia de la traza o configuración externa) | Responde error controlado, sin calcular valores parciales ni exponer detalles técnicos, y deja el hecho en la traza | Req. no funcionales |

## 7. Datos de entrada y de salida

Contrato propuesto (Hipótesis): los nombres son provisionales y se fijan en el OpenAPI (PRQ-01). Los valores de tarifas, UVT y umbral llegan siempre como parámetros.

**Entrada por distribución**

| Campo | Contenido | Obligatorio | Nota |
|---|---|---|---|
| Identificador y ejercicio | Texto y año | Sí | Para la traza |
| Utilidades decretadas o dividendo por acción | Valor monetario | Sí, uno de los dos | En el Excel de ejemplo el dividendo por acción es mensual y el anual es 12 veces ese valor; definir cuál recibe el API |
| Total de acciones | Entero mayor que cero | Sí | Base de la participación |
| Número de cuotas | Entero | Sí | Divisor de las cuotas mensuales de los dividendos del año (dividendos del año ÷ número de cuotas); 12 según el aplicativo. La trasladable de Grupo Aval tiene su propio parámetro, en la fila de abajo |
| UVT y umbral en UVT | Valor y 300 | Sí | Parámetros externos (R21, R22) |
| Tarifas por concepto | Porcentajes | Sí | 7,5 %, 10 %, 0 % (R11) |
| Retención trasladable total | Valor monetario | Sí, cero si no hubo | R24, R25 |
| Cuotas de la trasladable de Grupo Aval | 12 o 6 | Solo si hay accionista Grupo Aval | R30. Aplica al accionista cuyo concepto es Grupo Aval; por confirmar si cubre también el pago de sus dividendos (pregunta 19 del inventario) |

**Entrada por accionista**

| Campo | Contenido | Obligatorio | Nota |
|---|---|---|---|
| Identificación | Texto | Sí | Nunca va a los logs técnicos |
| Número de acciones | Entero mayor que cero | Sí | R17 |
| Tipo de contribuyente | Jurídica domiciliada, jurídica no domiciliada, persona natural | Sí | Lo asigna Contabilidad (R20) |
| Concepto de retención | Exento por norma, grupo empresarial, 7,5 %, 10 %, persona natural sobre umbral, Grupo Aval (propuesta) | Sí, nunca vacío | R19 |
| Trasladable ya aplicada | Sí o no | Sí | R26 |

**Combinaciones válidas de tipo y concepto (del Excel de ejemplo)**

| Tipo de contribuyente | Concepto | Retención en la fuente | Estado |
|---|---|---|---|
| Jurídica domiciliada | Exento por norma (en el Excel, fondos de pensiones) | 0 % | Confirmada (R3, R12) |
| Jurídica domiciliada | Grupo empresarial | 0 % | Confirmada (R3, R12) |
| Jurídica domiciliada | 7,5 % | 7,5 % del dividendo | Dicha; vigencia por confirmar (R11) |
| Jurídica no domiciliada | 10 % | 10 % del dividendo | Dicha (R11) |
| Persona natural domiciliada | Más de 300 UVT, 10 % | 10 % sobre el exceso de 300 UVT si el dividendo lo supera, 0 si no | Confirmada (R23) |
| Persona natural no domiciliada | Por definir | No se calcula en la demo; se rechaza por AL-03 con el motivo «sin regla definida» | Desconocida (R35) |

El servicio no deduce la tarifa ni el concepto a partir del tipo de contribuyente: ambos llegan como entrada, asignados por Contabilidad. En el Excel, la jurídica domiciliada aparece con tres conceptos (exento por norma, grupo empresarial y 7,5 %). Cualquier otra combinación se rechaza (AL-03).

**Salida por accionista**

| Campo | Contenido |
|---|---|
| Identificación y participación | Texto y porcentaje |
| Dividendos, retención en la fuente, trasladable y neto, del año | Valores monetarios |
| Dividendos, retención, trasladable y neto, de cada cuota | Lista de n cuotas |
| Trasladable aplicada en esta respuesta | Sí o no, para que quien llama la registre |
| Parámetros usados y reglas aplicadas con su estado | Detalle de trazabilidad (Dicha, Hipótesis) |
| Resultado | Calculado o rechazado, con motivo si se rechaza |

**Salida por solicitud:** dividendos, retención, trasladable y neto del accionista calculado, o el rechazo con su motivo.

## 8. Criterios de aceptación

Las cifras de esta versión son sintéticas: se construyeron con las mismas fórmulas y los mismos casos del Excel de ejemplo anonimizado que entregó Contabilidad, la única referencia disponible por ahora (PRQ-02), y no son cifras del banco (UVT 40.000, umbral 12.000.000, dividendos anuales 96.000.000.000, trasladable total 400.000.000,00, total de acciones 8.000.000.000); lo que dependa de la UVT o de las tarifas se revalida cuando Contabilidad los confirme. Los valores se muestran con dos decimales; el MVP no redondea valores intermedios.

| ID y escenario | Dado | Cuando | Entonces | Estado |
|---|---|---|---|---|
| CA-01 Participación y dividendos | Un accionista con 15.000.000 acciones y los parámetros de la distribución | Se calcula | Participación 0,187500 %; dividendos del año 180.000.000,00; cada una de las 12 cuotas 15.000.000,00 | Confirmada (R17, R18, R28) |
| CA-02 Jurídica domiciliada, 7,5 % | El mismo accionista, tipo jurídica domiciliada y concepto 7,5 % | Se calcula | Retención del año 13.500.000,00; trasladable 750.000,00; neto del año 165.750.000,00 | Dicha; vigencia del 7,5 % por confirmar (PRQ-04); supuesto de la demo SD-01 |
| CA-03 Jurídica no domiciliada, 10 % | Un accionista con 24.000.000 acciones, jurídica no domiciliada, concepto 10 % | Se calcula | Dividendos 288.000.000,00; retención 28.800.000,00; trasladable 1.200.000,00; neto 258.000.000,00 | Dicha; supuesto de la demo SD-01 |
| CA-04 Exento por norma y grupo empresarial | Un exento por norma con 90.000.000 acciones (un fondo de pensiones, jurídica domiciliada) y un grupo empresarial con 36.000.000 | Se calcula | Retención 0 en ambos; trasladable 4.500.000,00 y 1.800.000,00; neto 1.075.500.000,00 y 430.200.000,00 | Confirmada (R3, R12, R24) |
| CA-05 Grupo Aval | Un accionista con concepto Grupo Aval y el parámetro de trasladable en 12 (o en 6) cuotas | Se calcula | Retención en la fuente 0; la trasladable se fracciona en el número de cuotas del parámetro; la forma exacta del reparto la confirma Contabilidad | Dicha; supuesto de la demo SD-04 (12 cuotas); cierre en PRQ-07 |
| CA-06 Persona natural sobre el umbral | Un accionista con 2.500.000 acciones, persona natural, concepto sobre 300 UVT | Se calcula | Dividendos 30.000.000,00, mayores que el umbral; retención 1.800.000,00 (10 % del exceso de 18.000.000,00); trasladable 125.000,00; neto 28.075.000,00 | Confirmada (R23); UVT como parámetro, supuesto de la demo SD-02 (PRQ-03) |
| CA-07 Persona natural justo por debajo del umbral | Un accionista con 999.900 acciones, persona natural, concepto sobre 300 UVT | Se calcula | Dividendos 11.998.800,00, por debajo del umbral en 1.200,00; retención 0; trasladable 49.995,00; neto 11.948.805,00 | Confirmada (R23) con el Excel de ejemplo, fila 17; la vigencia del umbral de 300 UVT sigue sin norma citada (SD-11); UVT como parámetro, supuesto de la demo SD-02 |
| CA-08 Trasladable una sola vez | Un accionista con la marca de trasladable ya aplicada en sí, y otro con la marca en no | Se calcula | Con marca en sí, trasladable 0 y neto = dividendos − retención; con marca en no, trasladable = total × participación y la respuesta indica que se aplicó | Confirmada (R26) |
| CA-09 Consistencia aritmética | Cualquier resultado calculado | Se revisa la respuesta | Neto del año = dividendos − retención − trasladable; la suma de las cuotas es igual al valor del año en dividendos, retención y trasladable; los totales de la lista son la suma de sus accionistas (cuando haya lista; Backlog propuesto) | Confirmada (R27) |
| CA-10 Descuento en el primer pago | — | — | Retirado en la v0.3: la retención se descuenta mes a mes (R29) | Retirado |
| CA-11 Descuento mes a mes | La jurídica domiciliada del CA-02 | Se calcula por cuota | Cuota 1: 15.000.000,00 − 1.125.000,00 − 750.000,00 = 13.125.000,00; cuotas 2 a 12: 13.875.000,00 cada una; la trasladable solo en la cuota 1 | Confirmada (R29, 14 dic); coincide con las columnas mensuales del Excel |
| CA-12 Un accionista | Una solicitud con un solo accionista válido | Se envía | La respuesta trae un resultado con el detalle completo | Aplica en la demo (SD-12) |
| CA-13 Lista con rechazos parciales | Una lista de n accionistas donde uno tiene el concepto vacío | Se envía | Los demás se calculan; el inválido se rechaza con motivo; el resumen indica n − 1 calculados y 1 rechazado | Backlog propuesto; fuera de la demo (SD-12) |
| CA-14 Parámetros externos | Un cambio en la UVT o en una tarifa enviado como parámetro | Se calcula de nuevo | El resultado cambia según el nuevo parámetro, sin cambiar código ni desplegar; el código no contiene UVT, tarifas ni umbral escritos | Aplica siempre |
| CA-15 Trazabilidad y repetibilidad | Una solicitud calculada | Se consulta la respuesta y la traza | Muestran parámetros usados, reglas aplicadas y su estado (Confirmada, Dicha o Hipótesis); la misma entrada produce siempre el mismo resultado | Aplica siempre |
| CA-16 Rechazos controlados | Casos AL-01 a AL-05 | Se envía la solicitud | Rechazo con código y motivo en español, sin valores parciales y sin adivinar datos faltantes | Aplica siempre |
| CA-17 Privacidad en logs | Una solicitud calculada | Se revisan los logs técnicos | No aparecen identificaciones ni valores por persona | Aplica siempre |
| CA-18 Datos sintéticos | Un entorno de demostración con datos sintéticos | Se devuelve cualquier respuesta | La respuesta y la documentación lo declaran como datos sintéticos, no reales | Aplica en el MVP |

## 9. Postcondiciones

Lo que debe ser cierto cuando termina la ejecución, en éxito y en fallo.

| ID | Postcondición | Caso |
|---|---|---|
| POST-01 | Cada accionista aceptado tiene un resultado completo (año y cuotas) y aritméticamente consistente (CA-09) | Éxito |
| POST-02 | Queda una traza por solicitud: identificador, fecha y hora, parámetros usados, reglas aplicadas con su estado, versión del cálculo y resultado por accionista | Éxito y fallo |
| POST-03 | La respuesta indica qué accionistas recibieron la trasladable en esta ejecución, para que la usuaria o el aplicativo la registren; el servicio no la marca por su cuenta en datos del banco (propuesta, ver sección 12) | Éxito |
| POST-04 | Cada accionista rechazado queda identificado con su motivo y sin valores parciales | Parcial |
| POST-05 | No se modifica el Excel de Contabilidad, el aplicativo del banco, los pagos ni la contabilidad: el servicio solo calcula y devuelve | Éxito y fallo |
| POST-06 | Si se rechaza toda la solicitud o falla una dependencia, no queda resultado parcial ni marca de trasladable aplicada | Fallo |
| POST-07 | Repetir la misma solicitud con los mismos datos produce el mismo resultado y no duplica efectos | Éxito |

## 10. Requisitos no funcionales

Son propuestas de GFT, a validar con Delivery y con el banco. Donde el banco no ha dado un dato (disponibilidad, retención de la traza, tiempos), no se fija un número: queda como pregunta abierta.

| ID | Categoría | Requisito | Medida o verificación | Estado |
|---|---|---|---|---|
| RNF-01 | Exactitud | Aritmética decimal exacta, sin coma flotante binaria, y sin redondeo intermedio | Diferencia 0 frente al cálculo de referencia de Contabilidad, con la tolerancia final que defina R14 | Propuesta; redondeo por confirmar |
| RNF-02 | Rendimiento | Resolver un lote del tamaño de los reales (unos 134 accionistas) sin que el usuario perciba espera (Backlog propuesto; la demo procesa un accionista, SD-12) | Meta de tiempo por acordar con Delivery y la usuaria; sin número acordado todavía | Por definir |
| RNF-03 | Escalabilidad | El cálculo no guarda estado entre accionistas, para que la corrida masiva de más de 8.000 (Backlog propuesto) no obligue a rediseñar | Revisión de diseño | Propuesta |
| RNF-04 | Seguridad | La demo no tiene autenticación: el servicio escucha solo en 127.0.0.1 y no queda expuesto a la red; sin secretos en el código. Sin cifrado en tránsito, porque nada sale de la Mac. Si el banco decide continuar, la autenticación se conecta mediante un adaptador | Revisión de que el servicio solo escucha en la propia máquina | Respondido el 14 dic: sin autenticación en la demo (PA-ARQ-02 de la ARQ-01) |
| RNF-05 | Privacidad | Identificaciones y valores por persona fuera de los logs técnicos; la traza queda solo en el archivo local de la Mac | Revisión de logs en pruebas (CA-17) | Propuesta |
| RNF-06 | Auditoría | Traza por cálculo con parámetros, reglas y versión; no modificable | Consulta de la traza (CA-15) | Propuesta; tiempo de conservación por definir con Contabilidad |
| RNF-07 | Configurabilidad | UVT, umbral, tarifas y cuotas son parámetros externos | Prueba CA-14 y revisión de código | Propuesta |
| RNF-08 | Portabilidad | Se ejecuta en una MacBook Pro con .NET 10 LTS, sin servidor de aplicaciones (ARQ-01); persistencia, seguridad y configuración detrás de interfaces, para llevarlo al destino que defina el banco si decide continuar | Ejecución de la demo en la MacBook Pro | Por ahora no se despliega en el banco (PRQ-09) |
| RNF-09 | Mantenibilidad | Contrato OpenAPI primero; código documentado y propiedad del banco; versión de release, no SNAPSHOT | Contrato aprobado antes de codificar | Propuesta |
| RNF-10 | Calidad de pruebas | Cada regla y cada criterio de aceptación con al menos una prueba automatizada trazable | Matriz de trazabilidad entre CA, regla y prueba | Propuesta |
| RNF-11 | Observabilidad | Logs técnicos con identificador de solicitud y errores controlados | Revisión en pruebas (AL-14) | Propuesta |
| RNF-12 | Despliegue | En la demo, el servicio escucha solo en 127.0.0.1, puerto 5080 (ARQ-01). Por ahora no se despliega en el banco; si decide continuar, el despliegue y la capacidad se definen con su líder técnico | Ejecución de la demo en la MacBook Pro | Fuera del alcance por ahora (PRQ-09) |
| RNF-13 | Idioma y formato | Mensajes en español; valores numéricos como decimales sin formato; moneda por confirmar | Revisión del contrato | Por confirmar (R14) |
| RNF-14 | Disponibilidad | Sin requisito dado por el banco | Preguntar al líder técnico y a la usuaria | Desconocida |

## 11. Datos de prueba: qué cubre el Excel de ejemplo y qué falta

El Excel de ejemplo tiene 18 accionistas y sirve de referencia de cálculo, no de datos reales. Cubre seis de los casos y deja nueve sin cubrir; no habrá otro Excel por ahora, así que los que faltan se arman como datos sintéticos declarados y quedan como supuestos de la demo (PRQ-02 y sección 14).

| Caso | Cubierto por el Excel | Criterio |
|---|---|---|
| Exento por norma | Sí, 3 filas | CA-04 |
| Grupo empresarial | Sí, 2 filas | CA-04 |
| Jurídica domiciliada 7,5 % | Sí, 4 filas | CA-01, CA-02 |
| Jurídica no domiciliada 10 % | Sí, 1 fila | CA-03 |
| Persona natural sobre el umbral | Sí, 4 filas con retención | CA-06 |
| Persona natural bajo el umbral | Sí, 4 filas, con un caso justo por debajo del umbral | CA-07 |
| Grupo Aval | No | CA-05 |
| Trasladable ya aplicada | No | CA-08 |
| Persona natural no domiciliada, si existe | No; por confirmar si existe | Por definir |
| Dividendo exactamente igual al umbral | No | AL-13 |
| Concepto vacío o tipo inválido | No | CA-13, CA-16 |
| Ejercicio sin trasladable | No | AL-06 |
| Pago atrasado, venta parcial y sucesión | No | AL-08, AL-09 |
| Lote de unos 134 accionistas | No | RNF-02 |

Esta versión no incluye los totales de control del Excel de ejemplo; se conservan en la versión de trabajo.

## 12. Hallazgos, preguntas abiertas y riesgos

La HU no se puede cerrar mientras haya preguntas abiertas que bloqueen un criterio de aceptación; la tabla indica cuál.

**Hallazgos del Excel de ejemplo (nuevos respecto a las sesiones)**

- El dividendo por acción del Excel de ejemplo es mensual: el valor anual del Excel es un número escrito a mano que coincide con total de acciones × dividendo por acción × 12. El API debe definir si recibe el valor anual, el mensual o las utilidades decretadas.

- La retención trasladable total del Excel de ejemplo también es un valor escrito a mano; la UVT y el umbral de 300 UVT salen de una celda, y las tarifas de 7,5 % y 10 % están dentro de las fórmulas. Es la razón de fondo para parametrizar todo.

- En persona natural, el Excel retiene el 10 % solo sobre el exceso del umbral y solo si el dividendo es mayor que el umbral; por eso un accionista del Excel queda sin retención por estar apenas por debajo del umbral. Es la base de R23, Confirmada con el Excel de ejemplo.

- Las columnas mensuales dividen la retención del año entre 12 y cargan la trasladable completa en la primera cuota. Contabilidad y Tributaria aclaró en la sesión que mensualizó por el tema de Aval y que las retenciones se descuentan en el primer pago, mientras la usuaria funcional dice que la retención en la fuente se cobra mes a mes: el Excel por sí solo no resolvía R29. El 14 de diciembre se respondió: mes a mes, como las columnas mensuales del Excel.

- El Excel no redondea y no incluye Grupo Aval, persona natural no domiciliada ni marca de trasladable ya aplicada.

**Preguntas abiertas**

| ID | Pregunta | A quién | Bloquea |
|---|---|---|---|
| PA-01 | ¿Cuál es la UVT de esta distribución y sigue vigente la tarifa de 7,5 %? En la demo: supuestos SD-01 y SD-02. | Contabilidad y Tributaria | CA-02, CA-06, CA-07 |
| PA-02 | En persona natural, ¿el 10 % es sobre el exceso del umbral o sobre el total? ¿Qué pasa si el dividendo es igual al umbral? La primera parte se resolvió el 9 de diciembre: exceso, según el Excel (R23). | Contabilidad y Tributaria | CA-06, CA-07, AL-13 |
| PA-03 | ¿La retención se descuenta en el primer pago o mes a mes? Respondida el 14 de diciembre: mes a mes (R29). | Contabilidad y Tributaria y usuaria funcional | Ninguno |
| PA-04 | ¿Cuál es el acuerdo de Grupo Aval y cómo se reparte la trasladable? En la demo: supuesto SD-04. | Contabilidad y Tributaria | CA-05 |
| PA-05 | ¿El API recibe utilidades decretadas, dividendo anual por acción o dividendo mensual? | Usuaria funcional y desarrollo | Contrato OpenAPI |
| PA-06 | ¿Un accionista, una lista, o ambos? Para la demo, un accionista (SD-12). ¿Quién persiste la marca de trasladable aplicada? | Usuaria funcional y desarrollo | CA-08, CA-12, CA-13 |
| PA-07 | Redondeo, moneda y fecha de corte (R14). En la demo: supuesto SD-08. | Contabilidad y Tributaria | RNF-01, RNF-13 |
| PA-08 | Ejemplo anonimizado de persona natural no domiciliada; definición de persona natural domiciliada y no domiciliada; si el 10 % de las «personas no domiciliadas» (sesión, min 12:18) cubre jurídicas y naturales y si lleva umbral de 300 UVT; qué accionistas son exentos por norma y qué norma los exime; qué criterio hace que una jurídica domiciliada sea exenta, de grupo empresarial o de 7,5 % | Contabilidad y Tributaria | Tabla de combinaciones válidas, AL-03 |
| PA-09 | ¿Qué dispara un recálculo y qué soporte debe quedar de cada cálculo, por cuánto tiempo? En la demo: supuesto SD-07. | Contabilidad y Tributaria | AL-12, RNF-06 |
| PA-10 | Destino de producción y si el banco acepta .NET 10 y Node.js; autenticación que reemplaza a LDAP; capacidad en producción; disponibilidad esperada (PA-ARQ-01 y PA-ARQ-02 de la ARQ-01). Respondida en parte el 14 de diciembre: por ahora no se despliega en el banco y la demo no tiene autenticación; capacidad y disponibilidad se retoman si el banco decide continuar | Líder técnico del banco | RNF-14, fuera de la demo |

**Riesgos**

| Riesgo | Efecto | Mitigación |
|---|---|---|
| Construir sobre reglas en estado Dicha o Hipótesis | Un valor mal calculado llega a un pago | Mostrar el estado de cada regla en la respuesta; no marcar nada como confirmado sin evidencia citada y validación del Analista de Negocios; parametrizar todo |
| El Excel de ejemplo es de una distribución anterior | Criterios con cifras que ya no aplican | Marcar por confirmar toda cifra que dependa de la UVT o de las tarifas; no habrá otro Excel por ahora (PRQ-02) |
| La demo no corre tal cual en la infraestructura actual del banco (WebLogic 12c con LDAP) | Si el banco decide continuar, hay que definir dónde se despliega | Declararlo en la demo; por ahora no se despliega en el banco (PRQ-09) |
| El banco tarda en entregar código y datos | Retraso del MVP | API autónomo con datos sintéticos declarados |
| Datos personales en pruebas o en logs | Incumplimiento de privacidad | Solo datos anonimizados; sin identificaciones en logs |

## 13. Checklist de verificación antes de entregar la HU

Tolerancia cero a errores: la HU pasa a la Fábrica Smart solo con todos los ítems marcados, o con cada ítem pendiente declarado como pregunta abierta.

- Cada cifra de los criterios de aceptación se recalculó contra el Excel de ejemplo, y toda cifra que dependa de la UVT o de las tarifas está marcada por confirmar.

- Cada criterio de aceptación cita la regla del inventario y su estado (Confirmada, Dicha, Hipótesis, Desconocida).

- Ninguna regla aparece como confirmada sin evidencia citada (Excel o transcripción con minuto) y validación del Analista de Negocios; la norma de soporte pendiente se declara en SD-11.

- Las preguntas PA-01 a PA-10 tienen responsable y fecha, y las que bloquean un criterio están marcadas.

- Contabilidad y Tributaria validó por escrito reglas, tarifas, UVT y base del 10 % (en la demo, las tarifas y la UVT quedan como supuestos SD-01 y SD-02; la base del 10 % ya se confirmó con el Excel).

- La usuaria funcional validó el flujo, el modo de consulta (un accionista en la demo) y el momento del descuento.

- Delivery confirmó qué queda en el MVP y qué en el Backlog propuesto.

- Cada precondición tiene su camino alternativo y cada camino alternativo tiene su criterio o su motivo para quedar fuera.

- Los requisitos no funcionales sin número acordado están declarados como por definir, sin inventar metas.

- El contrato OpenAPI es coherente con la sección 7 y con los criterios de aceptación.

- El documento no contiene IPs, nombres de servidor, datos personales reales ni cifras monetarias reales del banco.

- La HU quedó cargada en el proyecto de Kora «BP - Modulo Accionistas» tras la aprobación del Analista de Negocios.

## 14. Supuestos de la demo y condiciones para un desarrollo real

La demo se construye con 11 supuestos que cubren lo que Contabilidad no ha definido; SD-03 quedó cerrado el 14 de diciembre. Sus valores son sintéticos, no afirman vigencia normativa y viajan como parámetros externos. En un desarrollo real, todos deben cerrarse antes de iniciar cualquier desarrollo.

| ID | Tema (referencia) | Supuesto en la demo | Cierre previo en un desarrollo real | A quién |
|---|---|---|---|---|
| SD-01 | Tarifas (R11, PRQ-04, PA-01) | Jurídica domiciliada 7,5 %, jurídica no domiciliada 10 %, persona natural domiciliada 10 % sobre el exceso de 300 UVT, exento 0 %. Son parámetros con valores sintéticos | Confirmar la tarifa vigente por concepto y la norma que la soporta; definir si el 10 % de «no domiciliadas» cubre jurídicas y naturales | Contabilidad y Tributaria |
| SD-02 | UVT (R21, R22, R23, PRQ-03) | UVT 40.000 como parámetro de entrada; umbral = 300 × UVT = 12.000.000 | Confirmar la UVT que aplica a cada distribución: la del año del decreto o la del año del pago | Contabilidad y Tributaria |
| SD-03 | Momento de la retención en la fuente (R29, PRQ-06, PA-03) | Cerrado el 14 de diciembre: la retención se descuenta mes a mes y deja de ser supuesto | — | — |
| SD-04 | Trasladable de Grupo Aval (R28, R30, PRQ-07, PA-04) | El número de cuotas llega como parámetro y la demo usa 12; el pago de dividendos de Aval no se modela distinto al de los demás | Confirmar el acuerdo vigente (12 o 6 meses), si cubre también el pago de sus dividendos y si hay otros grupos con acuerdo similar | Contabilidad y Tributaria |
| SD-05 | Exentos y tipo de contribuyente (R3, R12, R19, R20, PA-08) | La demo recibe el concepto ya asignado por Contabilidad (R20) y no decide quién es exento | Lista de exentos por norma, la norma que los exime y el criterio que hace a una jurídica domiciliada exenta, de grupo empresarial o de 7,5 % | Contabilidad y Tributaria |
| SD-06 | Persona natural no domiciliada (R35, R2, PA-08) | No se modela en la demo; se rechaza por AL-03 con el motivo «sin regla definida». Se agrega cuando Contabilidad confirme tarifa, base y umbral | Ejemplo anonimizado y definición de persona natural domiciliada y no domiciliada, con su tarifa, base y umbral | Contabilidad y Tributaria |
| SD-07 | Recálculo y correcciones manuales (R16, R31, PA-09) | Cada invocación calcula desde cero con lo que recibe; no guarda correcciones manuales ni historial | Qué dispara un recálculo, qué pasa si cambian los accionistas, y qué soporte debe quedar y por cuánto tiempo | Contabilidad y Tributaria y equipo técnico del banco |
| SD-08 | Redondeo, moneda y fecha de corte (R14, PA-07) | Pesos colombianos; valores con dos decimales, como se ven en el Excel de ejemplo (formato de celda; el Excel no aplica redondeo); sin redondeo de valores intermedios y el redondeo final como parámetro, pendiente de confirmación definitiva del cliente; fecha de corte recibida como dato de entrada | Definir la regla de redondeo (por accionista o por total), la moneda y la fecha de corte | Contabilidad y Tributaria |
| SD-09 | Sucesiones y adjudicaciones (R13) | Se rechaza como caso no soportado, con motivo (AL-09) | Definir el tratamiento por heredero y qué dato lo identifica | Contabilidad y Tributaria |
| SD-10 | Accionista que no cobra (R33) | La demo liquida el periodo recibido; no modela la acumulación ni el pago diferido | Confirmar la regla de acumulación y el pago de las retenciones acumuladas | Contabilidad y Tributaria |
| SD-11 | Norma de soporte (todas las reglas) | La demo no cita normas ni afirma que las tarifas y el umbral estén vigentes. Las reglas se apoyan en el Excel de ejemplo y en lo explicado por Contabilidad y Tributaria en las sesiones del 2 y 7 de diciembre, no en normas citadas | Citar la norma o concepto de cada tarifa y del umbral de 300 UVT, empezando por R11 | Contabilidad y Tributaria |
| SD-12 | Un accionista o una lista (PRQ-08) | La demo procesa un accionista por solicitud; la lista de 1..n queda en el Backlog propuesto | Decidir con el equipo de desarrollo si el servicio acepta lista y cómo se corre el lote mensual de unos 134 accionistas | Usuaria funcional y desarrollo |

Condiciones de entrada para un desarrollo real:

- Los supuestos SD-01, SD-02 y SD-04 a SD-12 están cerrados con evidencia (Excel o transcripción con minuto) y validados por el Analista de Negocios.

- La norma de soporte de cada tarifa y del umbral está citada.

- Los prerrequisitos PRQ-03, PRQ-04 y PRQ-07 están resueltos.

- Los valores sintéticos de la demo se reemplazaron por parámetros aprobados o datos reales.
