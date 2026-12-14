# ARQ-01 Demo v0.2 – Arquitectura de la solución de retención en la fuente (ejecución en MacBook Pro)

Módulo Accionistas, Banco Popular · Demo v0.2 · 2026-12-14 · Analista de Negocios

Versión para Kora y la Fábrica Smart: sin IPs ni nombres de servidor del banco, sin datos personales y con cifras sintéticas.

Alcance: arquitectura de la demo que cubre la HU-01 (cálculo), la HU-02 (carga del archivo) y la HU-03 (visualización del resultado). Toda la solución se despliega y se ejecuta en una MacBook Pro. No es la arquitectura de producción del banco: por ahora no se despliega en el banco (PA-ARQ-01, respondida el 14 de diciembre). El diagrama de contenedores va en SVG al final de este documento; para verlo, guardarlo como archivo `.svg` y abrirlo en un navegador.

Cambios frente a la v0.1, con las respuestas del 14 de diciembre de 2026: la demo no tiene autenticación (CD-04, componentes, rutas, flujo, sección 9, variables de entorno, ADR-10 y diagrama); por ahora no se despliega en el banco (PA-ARQ-01 y PA-ARQ-02 respondidas, riesgos); y la retención se descuenta mes a mes, así que el contrato 0.2.0 ya no recibe el momento del descuento (ADR-11).

## 1. Condiciones de diseño

Las fijó el Analista de Negocios el 11 de diciembre de 2026 sobre la tabla de stacks de partida: Java 21 + Spring Boot 3 con Apache POI, .NET 8 + ASP.NET Core con ClosedXML o EPPlus, y Node.js + Express/NestJS con ExcelJS. Para la demo, reemplazan las restricciones de WebLogic 12c y LDAP que traían las HU y el diagrama TO-BE (ya actualizados, sección 13).

| ID | Condición | Cómo la cumple la arquitectura |
|---|---|---|
| CD-01 | No se despliega en WebLogic; se usa un framework que se pueda instalar en una MacBook | .NET 10 con ASP.NET Core y Node.js con Express corren nativos en macOS, sin servidor de aplicaciones |
| CD-02 | Se descarga la librería que necesita Node.js | decimal.js 10.6.0 (MIT) para la aritmética decimal exacta; descargada el 11 dic en `web/node_modules`, con su integridad verificada contra el registro npm |
| CD-03 | Se leen los valores del Excel, no las fórmulas | ClosedXML lee el valor que Excel guardó en cada celda (`CachedValue`) y nunca recalcula (sección 8) |
| CD-04 | No se usa LDAP; desde el 14 dic, la demo no tiene autenticación | Sin inicio de sesión ni llave de API: los dos procesos atienden solo conexiones de la propia máquina (sección 9) |
| CD-05 | Se mantiene el contrato OpenAPI primero | El contrato `contracts/retencion-api.openapi.yaml` se escribe y aprueba antes del código; el servicio lo implementa y la aplicación web lo consume (sección 6) |
| CD-06 | Se usa ClosedXML | Todo el manejo de Excel está en el servicio .NET con ClosedXML 0.105 (MIT): lectura de la plantilla y generación de plantilla, errores, exportación y rechazos |
| CD-07 | Se despliega y ejecuta en una MacBook Pro | Dos procesos locales que escuchan solo en 127.0.0.1 y un archivo SQLite; sin Docker ni servidores externos (sección 10) |

## 2. Stack seleccionado

ClosedXML solo existe para .NET, y Node.js es condición de la demo. Por eso la solución usa dos runtimes, cada uno con una responsabilidad: .NET calcula y maneja los Excel; Node.js sirve las pantallas y orquesta las corridas.

| Capa | Tecnología | Versión | Licencia | Motivo |
|---|---|---|---|---|
| Servicio de retención | .NET con ASP.NET Core (Minimal APIs) | .NET 10 LTS, con soporte hasta el 14 nov 2028 | MIT | .NET 8, el de la tabla, terminó soporte el 10 nov 2026 |
| Excel | ClosedXML | 0.105.1 | MIT | CD-06; EPPlus exige licencia comercial |
| Aritmética del servicio | Tipo `decimal` de C# | Incluido en .NET | MIT | Decimal exacto, sin coma flotante binaria (RNF-01 de la HU-01) |
| Traza del servicio | SQLite con Microsoft.Data.Sqlite | La vigente para .NET 10 | Dominio público (SQLite) y MIT (paquete) | Un archivo local, sin instalar un motor de base de datos |
| Pruebas del servicio | xUnit | La vigente para .NET 10 | Apache-2.0 | Estándar en .NET |
| Aplicación web | Node.js con Express | Node.js 26 LTS; Express 5.3 | MIT | CD-02; Express basta para dos pantallas y un orquestador |
| Aritmética de la aplicación web | decimal.js | 10.6.0 | MIT | En JavaScript, 0,1 + 0,2 da 0,30000000000000004; con decimal.js da 0,3 |
| Pantallas | HTML, CSS y JavaScript sin framework | — | — | Sin paso de compilación; las sirve Express |
| Pruebas de la aplicación web | Ejecutor de pruebas de Node.js (`node:test`) | Incluido en Node.js | MIT | Sin dependencias adicionales |

**Qué se tomó de la tabla de stacks de partida**

| Stack de la tabla | Decisión | Motivo |
|---|---|---|
| Java 21 + Spring Boot 3 con Apache POI | No se usa | CD-06 fija ClosedXML, que es de .NET; sin WebLogic, Java deja de ser obligatorio |
| .NET 8 + ASP.NET Core con ClosedXML o EPPlus | Se usa con .NET 10 LTS y solo ClosedXML | .NET 8 está sin soporte desde el 10 nov 2026; EPPlus exige licencia comercial |
| Node.js + Express/NestJS con ExcelJS | Se usa Node.js con Express, sin ExcelJS | CD-02; el Excel lo maneja ClosedXML en el servicio, para tener un solo lector y un solo generador |

## 3. Vista de contexto

| Actor o sistema | Relación con la demo |
|---|---|
| Usuaria funcional (área de Accionistas) | Usa el navegador de la misma MacBook: carga el archivo, solicita el cálculo, revisa y exporta el resultado |
| Contabilidad y Tributaria | Entrega el Excel de la distribución; la usuaria copia sus columnas a la plantilla (HU-02, sección 7) |
| Aplicativo Accionistas del banco | Fuera de la demo; en la fase posterior consumirá el mismo contrato OpenAPI |
| Base Oracle 19c del banco | Fuera de la demo; en la integración reemplaza a SQLite en la traza |
| Autenticación del banco | Fuera de la demo, que no tiene autenticación (PA-ARQ-02, respondida el 14 dic); se conecta si el banco decide continuar |

## 4. Vista de contenedores

| ID | Contenedor | Tecnología | Dirección local | Responsabilidad | HU |
|---|---|---|---|---|---|
| C-01 | Navegador | Navegador de la Mac | — | Muestra la pantalla de carga y la de resultado; no hace aritmética con montos ni llama al servicio | HU-02, HU-03 |
| C-02 | Aplicación web | Node.js 26 LTS, Express 5 y decimal.js | http://127.0.0.1:3000 | Pantallas, reenvío del archivo al servicio, orquestación de la corrida, resumen y control de cobertura; guarda la corrida en memoria | HU-02, HU-03 |
| C-03 | Servicio de retención | .NET 10 LTS, ASP.NET Core y ClosedXML | http://127.0.0.1:5080 | Implementa el contrato OpenAPI: cálculo de un accionista y manejo de los Excel; deja la traza | HU-01, HU-02, HU-03 |
| C-04 | Base de traza | SQLite, archivo `datos/traza.db` | — | Traza por solicitud de cálculo (POST-02 de la HU-01), sin el nombre del accionista | HU-01 |
| C-05 | Contrato OpenAPI | Archivo YAML, OpenAPI 3.1 | `contracts/` | Fuente única del contrato entre C-02 y C-03 | HU-01 |

El navegador solo habla con la aplicación web; la aplicación web es la única que llama al servicio.

## 5. Componentes

**Servicio de retención (.NET)**

| ID | Componente | Proyecto | Responsabilidad | Depende de |
|---|---|---|---|---|
| S-01 | API REST | `Retencion.Api` | Endpoints del contrato; valida la estructura de entrada; responde los errores con código y motivo en español; logs sin datos personales | S-02, S-03, S-04, S-05 |
| S-02 | Motor de liquidación | `Retencion.Dominio` | Participación, dividendos, retención por tipo y concepto, trasladable, neto y cuotas, con `decimal` y sin redondeo intermedio. No depende de ASP.NET, ClosedXML ni SQLite | — |
| S-03 | Validación y catálogos | `Retencion.Dominio` | Precondiciones PRE-01 a PRE-05, rechazos AL-01 a AL-05 y tabla de combinaciones válidas de tipo y concepto (sección 7 de la HU-01) | — |
| S-04 | Archivos Excel | `Retencion.Archivos` | Con ClosedXML: lee la plantilla (valores, no fórmulas) y genera la plantilla, los errores de carga, la exportación de cuatro hojas y los rechazos | ClosedXML |
| S-05 | Traza | `Retencion.Traza` | Interfaz `IRepositorioTraza` con un adaptador SQLite; el adaptador Oracle 19c llega con la integración | Microsoft.Data.Sqlite |
| S-06 | Pruebas | `Retencion.Pruebas` | Criterios de la HU-01 con las cifras sintéticas, pruebas de contrato contra el YAML y pruebas de archivos (fórmulas sin valor, macros, tipos) | xUnit |

**Aplicación web (Node.js)**

| ID | Componente | Ubicación | Responsabilidad |
|---|---|---|---|
| W-01 | Servidor | `web/src/servidor.js` | Express: pantallas estáticas, sesión anónima con cookie HttpOnly y SameSite=Strict, que liga la corrida a la página, protección contra envíos falsificados y rutas internas `/web/api/...` |
| W-02 | Acceso local | — | Retirado el 14 dic: la demo no tiene autenticación. Si el banco decide continuar, aquí se conecta su autenticación (SG-07) |
| W-03 | Cliente del servicio | `web/src/cliente-servicio.js` | Llama al servicio con `fetch` nativo; convierte los montos de texto a `Decimal` |
| W-04 | Orquestador de corridas | `web/src/corridas.js` | Genera el id de corrida; llama al servicio una vez por accionista válido, con concurrencia limitada (4 por defecto, configurable); lleva el avance «n de N»; cancela y reintenta (A-06 a A-08 de la HU-02); guarda la corrida en memoria, ligada a la sesión, y la descarta al cerrar la página o al vencer la sesión (SD-05 de la HU-02) |
| W-05 | Resumen y cobertura | `web/src/resumen.js` | Con decimal.js: filas por estado; totales de dividendos, retención, trasladable y neto; control de cobertura (CA-22 de la HU-03); verificación aritmética de cada respuesta |
| W-06 | Formato | `web/src/formato.js` | Montos en formato colombiano (punto de miles y coma decimal) a partir de `Decimal`, nunca de `Number` |
| W-07 | Pantallas | `web/public/carga.html` y `web/public/resultado.html` | Acciones A-01 a A-10 (HU-02) y V-01 a V-10 (HU-03). Búsqueda, filtros y orden se hacen en el navegador, sin aritmética con montos |
| W-08 | Pruebas | `web/test/` | Con `node:test`: orquestador (avance, cancelar, reintentar), resumen con las cifras sintéticas y formato |

## 6. Contrato OpenAPI (CD-05)

- **Primero el contrato** (PRQ-01 de la HU-01): `contracts/retencion-api.openapi.yaml`, en OpenAPI 3.1, se revisa y aprueba antes de escribir código. Borrador 0.1.0 escrito el 11 de diciembre de 2026; la 0.2.0, del 14 de diciembre, quita la llave de API y el parámetro del momento del descuento. Pendiente de aprobación.
- **El servicio lo implementa**: una prueba de contrato compara cada respuesta con el YAML.
- **La aplicación web lo consume**: sus pruebas usan los ejemplos del mismo YAML.
- **Montos como texto decimal** (ADR-04): por ejemplo `"180000000.00"`, con punto decimal y sin separadores de miles. Las entradas admiten hasta 2 decimales (4 en el dividendo por acción); las salidas van sin redondear.
- **Errores** en formato Problem Details (RFC 9457), con `codigo` y `motivo` en español. El contrato trae el catálogo de códigos (SOL, RET, ARC y TEC).
- **Versión en la ruta**: `/api/v1`.

**Endpoints del servicio (contrato público)**

El endpoint de cálculo es el contrato de la HU-01. Los de archivos se agregan aparte y no lo cambian, como exige la HU-02.

| Método y ruta | Uso | HU | Respuestas |
|---|---|---|---|
| `POST /api/v1/calculos` | Calcula un accionista con los parámetros de la distribución (SD-12 de la HU-01) | HU-01 | 200 resultado; 400 cuerpo que no es JSON; 422 rechazo con código y motivo; 500 y 503 error controlado |
| `GET /api/v1/archivos/plantilla` | Entrega la plantilla vigente | HU-02, A-01 | 200 .xlsx |
| `POST /api/v1/archivos/lecturas` | Recibe el .xlsx (multipart), lee sus valores y devuelve las filas con la validación de estructura de cada una | HU-02, A-03 | 200 filas válidas y rechazadas; 413 archivo demasiado grande; 422 archivo rechazado completo |
| `POST /api/v1/archivos/errores-carga` | Genera el .xlsx de errores de la vista previa | HU-02, A-05 | 200 .xlsx; 422 solicitud no válida |
| `POST /api/v1/archivos/exportaciones` | Genera el .xlsx de cuatro hojas de una corrida | HU-03, V-08 | 200 .xlsx; 422 solicitud no válida o corrida inconsistente |
| `POST /api/v1/archivos/rechazos` | Genera el .xlsx de rechazos y errores, sin nombres ni montos | HU-03, V-09 | 200 .xlsx; 422 solicitud no válida |
| `GET /api/v1/salud` | Estado del servicio | — | 200; 503 |

**Rutas internas de la aplicación web**

No forman parte del contrato público: las usa solo el navegador.

| Método y ruta | Uso |
|---|---|
| `GET /web/api/plantilla` | Descargar la plantilla (A-01) |
| `POST /web/api/lecturas` | Enviar el archivo y recibir la vista previa (A-03) |
| `POST /web/api/errores-carga` | Descargar los errores de la vista previa (A-05) |
| `POST /web/api/corridas` | Iniciar la corrida (A-06) |
| `GET /web/api/corridas/{id}` | Avance, resumen, cobertura y filas (A-09; HU-03) |
| `POST /web/api/corridas/{id}/cancelacion` | Cancelar la corrida (A-07) |
| `POST /web/api/corridas/{id}/reintento` | Reintentar filas con error técnico o pendientes (A-08) |
| `GET /web/api/corridas/{id}/exportacion` | Descargar la exportación (V-08) |
| `GET /web/api/corridas/{id}/rechazos` | Descargar los rechazos (V-09) |

## 7. Flujos

**Carga y corrida (HU-02)**

1. La usuaria abre la pantalla de carga; la demo no tiene autenticación (SG-02).
2. Descarga la plantilla: navegador → W-01 → `GET /archivos/plantilla`; S-04 la genera con ClosedXML.
3. Digita los parámetros de la distribución. El navegador valida el formato y W-01 vuelve a validar al iniciar la corrida.
4. Selecciona el archivo: navegador → W-01 → `POST /archivos/lecturas`. S-04 lo lee en memoria y devuelve las filas y sus rechazos; el archivo no se guarda.
5. La usuaria confirma. W-04 crea la corrida y llama a `POST /calculos` una vez por fila válida; el navegador consulta el avance cada segundo.
6. Con cada solicitud, S-02 calcula y S-05 deja la traza; W-04 guarda la respuesta en memoria.
7. Al terminar, W-05 calcula el resumen con decimal.js y la usuaria abre el resultado.

**Visualización y exportación (HU-03)**

1. El navegador pide la corrida a W-01 (`GET /web/api/corridas/{id}`): encabezado, resumen, cobertura, parámetros y filas, con los montos como texto.
2. La búsqueda, los filtros y el orden se hacen en el navegador sobre las filas recibidas.
3. Para exportar, W-01 envía la corrida a `POST /archivos/exportaciones`; S-04 arma las cuatro hojas con ClosedXML y el navegador descarga «resultado_corrida_[id_corrida].xlsx».

## 8. Lectura del Excel: valores, no fórmulas (CD-03)

| ID | Regla | Detalle |
|---|---|---|
| LX-01 | Solo .xlsx sin macros | Se rechazan los .xls, los .xlsm y cualquier archivo que traiga macros (la parte `vbaProject.bin`), aunque su extensión sea .xlsx |
| LX-02 | Lectura en memoria | ClosedXML abre el archivo desde la memoria; el servicio no lo guarda en disco (RNF-04 de la HU-02) |
| LX-03 | Valor guardado, no fórmula | Cada celda se lee con `CachedValue`, el último valor que Excel calculó y guardó. Nunca se usa `Value`, que recalcula una fórmula pendiente, ni se recalcula el libro |
| LX-04 | Fórmula sin valor guardado | Si una celda tiene fórmula y no tiene valor guardado (por ejemplo, un archivo generado por otro programa), la fila se rechaza con el motivo «La celda [columna][fila] tiene una fórmula sin valor calculado; abra el archivo en Excel, guárdelo y cárguelo de nuevo» |
| LX-05 | Tipos | El número de acciones debe ser un entero; los textos se comparan sin distinguir mayúsculas, tildes ni espacios sobrantes; en el concepto, 0,075 y 0,1 se leen como «7,5%» y «10%» (sección 7 de la HU-02) |
| LX-06 | Versión de la plantilla | La hoja «Control» debe traer «version_plantilla» en A1 y una versión vigente en B1 |
| LX-07 | Tamaño | Tamaño máximo del archivo y número máximo de filas configurables; los valores se definen con la usuaria (PA-ARQ-03). Valores propuestos en el contrato: 5 MB y 200 filas (SD-04 de la HU-02) |
| LX-08 | Escritura | Las exportaciones escriben los montos como celdas numéricas (RNF-06 de la HU-03), sin fórmulas ni macros |

La plantilla no trae montos: los parámetros monetarios se digitan en el formulario. Del Excel solo se leen números enteros (acciones) y textos de lista, así que la lectura no pierde exactitud.

Excel guarda los números con 15 dígitos significativos. Los montos de la demo tienen hasta 11 dígitos enteros y 2 decimales (13 dígitos significativos), así que caben exactos en la exportación. Un monto con más de 15 dígitos significativos perdería exactitud en la celda (ver riesgos).

## 9. Seguridad sin autenticación (CD-04)

| ID | Medida | Detalle |
|---|---|---|
| SG-01 | Solo local | Los dos procesos escuchan en 127.0.0.1 y no quedan expuestos a la red. Es la barrera de la demo, que no tiene autenticación |
| SG-02 | Sin autenticación | Respuesta del 14 de diciembre de 2026: la demo no tiene inicio de sesión, usuarios ni roles. La corrida no registra quién la hizo |
| SG-03 | Sin llave de API | El servicio atiende sin llave a quien lo llame desde la propia máquina; el contrato 0.2.0 no declara esquema de seguridad. El navegador sigue sin llamar al servicio: solo habla con la aplicación web |
| SG-04 | Sesión anónima | Cookie HttpOnly y SameSite=Strict solo para ligar la corrida a la página; token contra envíos falsificados en las rutas que cambian estado |
| SG-05 | Secretos | La demo no usa llaves ni contraseñas. La configuración va en un `.env` local, fuera de cualquier repositorio; la plantilla `.env.ejemplo` no trae valores reales |
| SG-06 | Privacidad | Logs con id de solicitud y de corrida, sin identificaciones, nombres ni montos. El nombre del accionista no va al cálculo (`POST /api/v1/calculos` no lo admite) ni a la traza; solo pasa en memoria por la lectura del archivo y la exportación, que lo necesitan |
| SG-07 | Punto de cambio | Si el banco decide continuar, la autenticación se agrega en la aplicación web (LDAP, LDAPS o el SSO del banco) y una llave o token entre la aplicación web y el servicio, sin tocar el cálculo |

Por eso se retiraron los criterios de no autorizado de las HU (PRE-06 y AL-10 de la HU-01; PRE-01 y AL-12 de la HU-02 y de la HU-03). CA-17 de la HU-01, CA-12 de la HU-02 y CA-15 de la HU-03 quedan como pruebas de privacidad en logs (SG-06).

## 10. Despliegue y ejecución en la MacBook Pro (CD-07)

**Equipo revisado el 11 dic:** MacBook Pro con procesador Intel (x86_64), 64 GB de RAM y macOS 26.3. No tiene Homebrew, Node.js, .NET ni Docker instalados.

**Compatibilidad con Mac Intel**

| Componente | Soporte en macOS Intel |
|---|---|
| .NET 10 | Soportado en macOS 15, 26 y 27, en x64 y Arm64; Microsoft publica el instalador `dotnet-sdk-osx-x64.pkg` |
| Node.js 26 LTS | Desde la 26.3, macOS x64 pasó a nivel 2 de soporte; Node.js sigue publicando binarios universales para Intel y Apple Silicon, aunque advierte que quizá no durante toda la vida de la versión 26 |
| decimal.js, Express y ClosedXML | JavaScript puro y .NET Standard: no dependen del procesador |

**Prerrequisitos (una sola vez)**

| Paso | Qué | Cómo | Pide permisos de administrador |
|---|---|---|---|
| 1 | .NET 10 SDK | Instalador oficial `dotnet-sdk-osx-x64.pkg` de Microsoft, o el script oficial `dotnet-install.sh` en la carpeta del usuario | El instalador sí; el script no |
| 2 | Node.js 26 LTS | Instalador oficial `.pkg` de nodejs.org, o el `.tar.gz` oficial en la carpeta del usuario | El instalador sí; el `.tar.gz` no |
| 3 | Dependencias de Node.js | `npm install` en `web/`; decimal.js ya está descargada y npm genera `package-lock.json` | No |
| 4 | Paquetes .NET | `dotnet restore` en `api/` (ClosedXML y Microsoft.Data.Sqlite desde NuGet) | No |

**Estructura de carpetas**

```
retencion-fuente/
├── contracts/retencion-api.openapi.yaml   contrato (CD-05)
├── api/                                   servicio .NET 10
│   ├── src/Retencion.Api/
│   ├── src/Retencion.Dominio/
│   ├── src/Retencion.Archivos/
│   ├── src/Retencion.Traza/
│   └── test/Retencion.Pruebas/
├── web/                                   aplicación Node.js
│   ├── package.json                       creado; decimal.js 10.6.0
│   ├── node_modules/decimal.js/           descargada el 11 dic
│   ├── src/
│   ├── public/
│   └── test/
├── datos/traza.db                         SQLite; se crea al arrancar
├── scripts/iniciar.sh                     levanta los dos procesos
├── .env.ejemplo
└── docs/                                  HU y arquitectura
```

La carpeta `.venv` de Python que quedó de la primera propuesta no la usa esta arquitectura.

**Ejecución**

```bash
dotnet run --project api/src/Retencion.Api --urls http://127.0.0.1:5080
node web/src/servidor.js
```

Después se abre http://127.0.0.1:3000 en el navegador. El script `scripts/iniciar.sh` levanta los dos procesos con un solo comando.

**Configuración (variables de entorno)**

| Variable | La usa | Valor en la demo |
|---|---|---|
| `RETENCION_API_URL` | Aplicación web | http://127.0.0.1:5080 |
| `WEB_PUERTO` | Aplicación web | 3000 |
| `CORRIDA_CONCURRENCIA` | Aplicación web | 4 |
| `TRAZA_SQLITE` | Servicio | datos/traza.db |

Puertos: 3000 y 5080. Se evitan el 5000 y el 7000, que en macOS usa el Receptor AirPlay y que en esta Mac están ocupados.

## 11. Decisiones de arquitectura

| ID | Decisión | Alternativas descartadas | Motivo |
|---|---|---|---|
| ADR-01 | Dos runtimes: .NET para el cálculo y el Excel, Node.js para las pantallas y las corridas | Todo en .NET con Razor Pages; todo en Node.js con ExcelJS | ClosedXML (CD-06) solo existe en .NET y Node.js es condición (CD-02). El costo es instalar y mantener dos runtimes |
| ADR-02 | .NET 10 LTS | .NET 8, el de la tabla | .NET 8 está sin soporte desde el 10 nov 2026; .NET 10 tiene soporte hasta el 14 nov 2028 |
| ADR-03 | Node.js 26 LTS con JavaScript en módulos ES, sin compilación | NestJS; TypeScript con paso de compilación | Dos pantallas y un orquestador no justifican un framework mayor ni un paso de compilación |
| ADR-04 | Montos como texto decimal en el contrato | Números JSON | JavaScript convierte los números JSON a coma flotante binaria y perdería exactitud antes de llegar a decimal.js. El texto se convierte a `Decimal` en Node.js y a `decimal` en .NET. Cumple «valores numéricos como decimales sin formato» (RNF-13 de la HU-01); se confirma en el OpenAPI (PA-ARQ-04) |
| ADR-05 | Leer el valor guardado (`CachedValue`) | Recalcular con el motor de fórmulas de ClosedXML | CD-03; además, el resultado no depende de cómo ClosedXML evalúe una fórmula |
| ADR-06 | Todo el Excel en el servicio .NET | Leerlo en el navegador o en Node.js con ExcelJS | Un solo lector y un solo generador (CD-06); el navegador no procesa el archivo |
| ADR-07 | Corrida en la memoria de la aplicación web, ligada a la sesión | Guardarla en base de datos | La HU-02 no guarda el archivo ni la corrida, que existe solo mientras la página esté abierta (SD-05). Se descarta al cerrar la página, al vencer la sesión o al reiniciar; de ahí la advertencia de A-10 (HU-02) y V-10 (HU-03) |
| ADR-08 | Traza en SQLite detrás de una interfaz | Un motor compatible con Oracle desde el inicio | Corre en la Mac sin instalar nada. El diagrama TO-BE prefiere un motor compatible con Oracle: se revisa al integrar |
| ADR-09 | La aplicación web orquesta la corrida, una llamada por accionista | Endpoint de lista en el servicio | La HU-02 no cambia el contrato de la HU-01 (SD-12); el endpoint de lista sigue en el backlog propuesto |
| ADR-10 | Sin autenticación en la demo: ni usuarios ni llave de API | LDAP; usuarios locales y llave de API (decisión del 11 dic, retirada el 14 dic) | Respuesta del 14 dic: la demo corre solo en la Mac, escucha solo en 127.0.0.1 y por ahora no se despliega en el banco (CD-04) |
| ADR-11 | La retención se descuenta siempre mes a mes; el contrato no recibe el momento del descuento | Parámetro con primer pago o mes a mes | Respuesta del 14 dic a PA-03 de la HU-01 (R29 Confirmada) |

## 12. Trazabilidad con las HU

| HU | Qué cubre | Componentes |
|---|---|---|
| HU-01 | Cálculo de un accionista, rechazos controlados y traza por solicitud | S-01, S-02, S-03, S-05 y C-05 |
| HU-02 | Plantilla (A-01), lectura y vista previa (A-03, A-04), errores (A-05), corrida, cancelación y reintento (A-06 a A-08), resultado y nueva carga (A-09, A-10) | W-07, W-01, S-04, W-04, W-05 |
| HU-03 | Búsqueda, filtros y orden (V-01 a V-04), detalle (V-05, V-06), rechazos (V-07, V-09), exportación (V-08), nueva carga (V-10) y control de cobertura (CA-22) | W-07, W-05, W-06, S-04 |

## 13. Impacto en las HU y en Kora

Las condiciones CD-01 y CD-04 contradecían requisitos ya escritos en las HU. El 11 de diciembre de 2026, con aprobación del Analista de Negocios, se actualizaron la HU-01 (v0.2), la HU-02 (v0.3) y la HU-03 (v0.3). El 14 de diciembre de 2026, también con su aprobación, se actualizaron el diagrama TO-BE y los nodos de Features. Ese mismo día, con las respuestas a PA-03 de la HU-01 (mes a mes), PA-ARQ-01 (por ahora no se despliega en el banco) y PA-ARQ-02 (la demo no tiene autenticación), se actualizaron la HU-01 (v0.3), la HU-02 (v0.4), la HU-03 (v0.4), el contrato (0.2.0), el diagrama TO-BE (v4) y los nodos de Kora.

| Documento | Estado | Qué cambia |
|---|---|---|
| HU-01 | Actualizada en la v0.3 (14 dic) | v0.3: R29 Confirmada mes a mes (PRQ-06, PA-03, SD-03 y CA-11; se retira CA-10); sin autenticación (se retiran PRE-06 y AL-10; cambian CA-17, RNF-04 y RNF-05); por ahora no se despliega en el banco (PRQ-09, PA-10, RNF-08 y RNF-12). v0.2: PRE-06, AL-14 y RNF-04 (LDAP); RNF-08 y RNF-12 (WebLogic); PRQ-09 y PA-10 (destino de producción); el riesgo de WebLogic pasa a «La demo no corre tal cual en la infraestructura actual del banco» |
| HU-02 | Actualizada en la v0.4 (14 dic) | v0.4: sin autenticación (se retiran PRE-01 y AL-12; cambian el flujo, CA-12, RNF-03 y la salida, sin usuaria); el formulario ya no pregunta el momento del descuento (R29 y SD-03); por ahora no se despliega en el banco (PRQ-06, RNF-07, RNF-09 y PA-07). v0.3: PRE-01 y RNF-03 (LDAP); RNF-07, PRQ-06 y PA-07 (WebLogic); diccionario de datos, CA-22, POST-07, RNF-04 y SD-08 (el nombre no va al cálculo, pero pasa en memoria por la lectura del archivo y la exportación, SG-06); SD-04 (concurrencia limitada, W-04); PA-04 (respondida por el contrato 0.1.0) |
| HU-03 | Actualizada en la v0.4 (14 dic) | v0.4: sin autenticación (se retiran PRE-01 y AL-12; cambian CA-15, RNF-04 y el resumen, sin usuaria); R29 Confirmada (CA-02, CA-05, CA-10 y cobertura); RNF-07. v0.3: PRE-01 y RNF-04 (LDAP); RNF-07 (WebLogic) |
| Contrato OpenAPI | 0.2.0 (14 dic) | Sin esquema de seguridad, respuestas 401 ni código SEG-001; la corrida sin campo `usuaria`; sin parámetro `momento_descuento`; R29 como CONFIRMADA en los ejemplos |
| Nodo Architecture | Actualizado el 14 dic (TO-BE v4) | El diagrama TO-BE (slot `diagrama_tobe`) muestra la demo de esta arquitectura, sin autenticación; WebLogic 12c y LDAP quedan como restricciones del entorno actual del banco, que aplican solo si el banco decide continuar (PA-ARQ-01 y PA-ARQ-02, respondidas el 14 dic). Resumen, hechos y preguntas abiertas del nodo actualizados |
| Nodos de Features | Actualizados el 14 dic | Nombre, descripción y hechos de `api_retenciones` (.NET 10 en la demo), `entrega_war_weblogic` (ahora «Empaquetado y despliegue en el destino de producción (por definir)»), `ldap_conectable` (ahora «Integración de seguridad: autenticación conectable») y `capa_rest` (un accionista por solicitud, ADR-09). Tras las respuestas del 14 dic: `ldap_conectable`, `entrega_war_weblogic`, `validacion_reglas_contabilidad` y el resumen, los hechos y las preguntas abiertas de los nodos raíz y Features |

## 14. Riesgos y preguntas abiertas

**Riesgos**

| Riesgo | Efecto | Mitigación |
|---|---|---|
| La demo no corre en la infraestructura actual del banco | Lo que se muestre no se puede desplegar tal cual en WebLogic 12c con LDAP | Declararlo en la demo. Por ahora no se despliega en el banco (PA-ARQ-01); si decide continuar, se define el destino |
| Sin autenticación | Cualquier programa de la misma Mac puede llamar a la aplicación web y al servicio | Ambos escuchan solo en 127.0.0.1 y la demo usa datos sintéticos; la autenticación se agrega si el banco decide continuar (SG-07) |
| Mac con procesador Intel | Node.js 26 bajó macOS x64 a nivel 2 de soporte y puede dejar de publicar binarios Intel | Fijar la versión probada; Node.js 24 LTS como alternativa; pasar a una Mac con Apple Silicon si la demo continúa |
| Dos runtimes | Más instalación y mantenimiento | Un script de arranque y versiones fijadas |
| Precisión de Excel (15 dígitos significativos) | Un monto mayor perdería exactitud en la celda exportada | Los montos de la demo llegan a 13 dígitos significativos; si se superan, exportar también el valor como texto |
| Montos como texto en el contrato | Un consumidor que espere números | Fijarlo en el OpenAPI y en las pruebas de contrato (PA-ARQ-04) |
| Corrida en memoria | Se pierde al cerrar la página, al vencer la sesión o al reiniciar la aplicación web | Advertencias de A-10 y V-10; exportar al terminar |

**Preguntas abiertas**

| ID | Pregunta | A quién |
|---|---|---|
| PA-ARQ-01 | Si WebLogic 12c deja de ser el destino, ¿dónde se desplegará en el banco? ¿El banco acepta .NET 10 y Node.js? Respondida el 14 dic: por ahora no se despliega en el banco | Líder técnico del banco y Delivery |
| PA-ARQ-02 | ¿Qué autenticación reemplaza a LDAP fuera de la demo? Respondida el 14 dic: la demo no tiene autenticación; se retoma si el banco decide continuar | Líder técnico del banco |
| PA-ARQ-03 | ¿Cuál es el tamaño máximo del archivo y el número máximo de filas? | Usuaria funcional |
| PA-ARQ-04 | ¿Se aceptan los montos como texto decimal en el contrato? | Fábrica Smart y equipo técnico del banco |
| PA-ARQ-05 | ¿Cuánto puede tardar una corrida de unos 134 accionistas (RNF-02 de la HU-02)? | Usuaria funcional y Delivery |

## 15. Estado y próximos pasos

**Estado al 14 de diciembre de 2026**

- decimal.js 10.6.0 está descargada del registro npm en `web/node_modules/decimal.js`: archivo de 69.924 bytes, integridad sha512 verificada y licencia MIT. `web/package.json` está creado.
- Como Node.js no está instalado, decimal.js se probó con el motor JavaScript de macOS: reproduce las cifras de los criterios CA-01, CA-02, CA-06 y CA-09 de la HU-01.
- Falta instalar .NET 10 SDK y Node.js 26 LTS (sección 10).
- El contrato OpenAPI 0.2.0 (14 dic) está escrito en `contracts/retencion-api.openapi.yaml`: 7 operaciones, 20 códigos de error y ejemplos tomados de los criterios de aceptación. El 14 de diciembre se validó de nuevo la estructura, los ejemplos contra sus esquemas, 19 casos que el esquema debe rechazar, 2 que debe aceptar y la aritmética de los ejemplos. Falta pasarlo por un validador de OpenAPI cuando Node.js esté instalado.
- La HU-01 (v0.2), la HU-02 (v0.3) y la HU-03 (v0.3) quedaron alineadas con esta arquitectura el 11 de diciembre (sección 13).
- El diagrama TO-BE (v3) y los nodos `api_retenciones`, `entrega_war_weblogic`, `ldap_conectable` y `capa_rest` quedaron alineados con esta arquitectura el 14 de diciembre (sección 13).
- El mismo 14 de diciembre se incorporaron las respuestas a PA-03 de la HU-01, PA-ARQ-01 y PA-ARQ-02: la retención se descuenta mes a mes, por ahora no se despliega en el banco y la demo no tiene autenticación. Quedaron en la HU-01 (v0.3), la HU-02 (v0.4), la HU-03 (v0.4), el contrato (0.2.0), el diagrama TO-BE (v4) y los nodos de Kora (sección 13).

**Próximos pasos**

1. Revisar y aprobar el contrato OpenAPI (CD-05, PRQ-01 de la HU-01).
2. Instalar los prerrequisitos.
3. Construir el servicio y la aplicación web contra el contrato, con las pruebas de la HU-01 primero.

## 16. Fuentes

- HU-01 (slot `hu_01_calculo_retencion`), HU-02 (slot `hu_02_formulario_carga`) y HU-03 (slot `hu_03_visualizacion_resultado`) del nodo Features.
- Diagramas AS-IS y TO-BE (slots `diagrama_asis` y `diagrama_tobe` del nodo Architecture).
- Fin de soporte de .NET 8: https://devblogs.microsoft.com/dotnet/dotnet-8-9-end-of-support/
- Política de soporte de .NET: https://dotnet.microsoft.com/platform/support/policy/dotnet-core
- Sistemas operativos soportados por .NET 10: https://github.com/dotnet/core/blob/main/release-notes/10.0/supported-os.json
- Versiones de Node.js: https://nodejs.org/about/releases/
- Notas de Node.js 26.3.0 (macOS x64 en nivel 2): https://nodejs.org/en/blog/release/v26.3.0/
- Cálculo de fórmulas en ClosedXML (`CachedValue`): https://closedxml.readthedocs.io/en/latest/concepts/formula-calculation.html
- Paquete ClosedXML: https://www.nuget.org/packages/ClosedXML
- Paquete decimal.js: https://www.npmjs.com/package/decimal.js

## SVG

```svg
<svg xmlns="http://www.w3.org/2000/svg" width="1280" height="920" viewBox="0 0 1280 920">
<defs><style>text{font-family:Arial,'Liberation Sans','DejaVu Sans',sans-serif}</style><marker id="m_navy" viewBox="0 0 10 10" refX="9" refY="5" markerWidth="8" markerHeight="8" orient="auto-start-reverse"><path d="M0,0 L10,5 L0,10 z" fill="#0B2545"/></marker><marker id="m_blue" viewBox="0 0 10 10" refX="9" refY="5" markerWidth="8" markerHeight="8" orient="auto-start-reverse"><path d="M0,0 L10,5 L0,10 z" fill="#1F5F99"/></marker><marker id="m_gray" viewBox="0 0 10 10" refX="9" refY="5" markerWidth="8" markerHeight="8" orient="auto-start-reverse"><path d="M0,0 L10,5 L0,10 z" fill="#7A8794"/></marker></defs>
<rect width="1280" height="920" fill="#FFFFFF"/>
<text x="40" y="44" font-size="24" font-weight="bold" fill="#0B2545">Retención en la fuente – Arquitectura de contenedores de la demo</text>
<text x="40" y="68" font-size="12.5" fill="#5B6770">ARQ-01 Demo v0.2 · se ejecuta solo en una MacBook Pro, sin autenticación · cubre HU-01, HU-02 y HU-03 · cifras sintéticas</text>
<line x1="880" y1="92" x2="930" y2="92" stroke="#0B2545" stroke-width="1.9" marker-end="url(#m_navy)"/>
<text x="940" y="96" font-size="11" fill="#5B6770">Demo (local)</text>
<line x1="1060" y1="92" x2="1100" y2="92" stroke="#1F5F99" stroke-width="1.9" stroke-dasharray="6 4" marker-end="url(#m_blue)"/>
<text x="1110" y="96" font-size="11" fill="#5B6770">Fase posterior</text>
<line x1="880" y1="112" x2="930" y2="112" stroke="#7A8794" stroke-width="1.5" stroke-dasharray="4 4"/>
<text x="940" y="116" font-size="11" fill="#5B6770">Contrato</text>
<circle cx="1071" cy="108" r="11" fill="#B45309"/>
<text x="1071" y="112.5" font-size="12" font-weight="bold" fill="#FFFFFF" text-anchor="middle">!</text>
<text x="1088" y="112" font-size="11" fill="#5B6770">Por confirmar</text>
<rect x="40" y="170" width="210" height="90" rx="10" fill="#FFFFFF" stroke="#0B2545" stroke-width="1.5"/>
<text x="145" y="200" font-size="14" font-weight="bold" fill="#0B2545" text-anchor="middle">Usuaria funcional</text>
<text x="145" y="222" font-size="11" fill="#5B6770" text-anchor="middle">Área de Accionistas</text>
<text x="145" y="238" font-size="11" fill="#5B6770" text-anchor="middle">usa el navegador de la Mac</text>
<rect x="40" y="330" width="210" height="100" rx="10" fill="#FFFFFF" stroke="#0B2545" stroke-width="1.5"/>
<text x="145" y="358" font-size="13.5" font-weight="bold" fill="#0B2545" text-anchor="middle">Contabilidad y Tributaria</text>
<text x="145" y="380" font-size="11" fill="#5B6770" text-anchor="middle">Entrega el Excel de la distribución;</text>
<text x="145" y="396" font-size="11" fill="#5B6770" text-anchor="middle">la usuaria copia sus columnas</text>
<text x="145" y="412" font-size="11" fill="#5B6770" text-anchor="middle">a la plantilla</text>
<line x1="145" y1="330" x2="145" y2="260" stroke="#0B2545" stroke-width="1.9" marker-end="url(#m_navy)"/>
<text x="155" y="300" font-size="10.5" font-weight="bold" fill="#0B2545">Excel</text>
<rect x="290" y="130" width="700" height="620" rx="12" fill="#F4F7FA" stroke="#0B2545" stroke-width="1.6"/>
<text x="310" y="154" font-size="14" font-weight="bold" fill="#0B2545">MacBook Pro · macOS 26 (Intel x86_64)</text>
<text x="970" y="154" font-size="11" fill="#5B6770" text-anchor="end">todo escucha solo en 127.0.0.1</text>
<line x1="250" y1="205" x2="320" y2="205" stroke="#0B2545" stroke-width="1.9" marker-end="url(#m_navy)"/>
<text x="285" y="196" font-size="10.5" font-weight="bold" fill="#0B2545" text-anchor="middle">Usa</text>
<rect x="320" y="170" width="640" height="70" rx="8" fill="#FFFFFF" stroke="#0B2545" stroke-width="1.5"/>
<text x="640" y="194" font-size="14" font-weight="bold" fill="#0B2545" text-anchor="middle">Navegador</text>
<text x="640" y="213" font-size="11" fill="#5B6770" text-anchor="middle">Pantalla de carga (HU-02) y pantalla de resultado (HU-03)</text>
<text x="640" y="229" font-size="11" fill="#5B6770" text-anchor="middle">HTML, CSS y JavaScript sin framework · no hace aritmética con montos</text>
<line x1="465" y1="240" x2="465" y2="280" stroke="#0B2545" stroke-width="1.9" marker-start="url(#m_navy)" marker-end="url(#m_navy)"/>
<text x="477" y="264" font-size="10.5" font-weight="bold" fill="#0B2545">HTTP · sin inicio de sesión</text>
<rect x="320" y="280" width="290" height="290" rx="10" fill="#E8F1FA" stroke="#1F5F99" stroke-width="2.2"/>
<text x="465" y="304" font-size="15" font-weight="bold" fill="#0B2545" text-anchor="middle">Aplicación web</text>
<text x="465" y="322" font-size="11" fill="#5B6770" text-anchor="middle">Node.js 26 LTS + Express 5 · 127.0.0.1:3000</text>
<rect x="335" y="336" width="260" height="46" rx="7" fill="#FFFFFF" stroke="#1F5F99" stroke-width="1.2"/>
<text x="465" y="355" font-size="12" font-weight="bold" fill="#0B2545" text-anchor="middle">W-01 · Pantallas y sesión</text>
<text x="465" y="372" font-size="10.5" fill="#5B6770" text-anchor="middle">Sin autenticación · sesión anónima</text>
<rect x="335" y="390" width="260" height="46" rx="7" fill="#FFFFFF" stroke="#1F5F99" stroke-width="1.2"/>
<text x="465" y="409" font-size="12" font-weight="bold" fill="#0B2545" text-anchor="middle">W-04 · Orquestador de corridas</text>
<text x="465" y="426" font-size="10.5" fill="#5B6770" text-anchor="middle">1 llamada por accionista · avance · cancelar</text>
<rect x="335" y="444" width="260" height="46" rx="7" fill="#FFFFFF" stroke="#1F5F99" stroke-width="1.2"/>
<text x="465" y="463" font-size="12" font-weight="bold" fill="#0B2545" text-anchor="middle">W-05 · Resumen y cobertura</text>
<text x="465" y="480" font-size="10.5" fill="#5B6770" text-anchor="middle">decimal.js 10.6.0 · montos exactos</text>
<rect x="335" y="498" width="260" height="46" rx="7" fill="#FFFFFF" stroke="#1F5F99" stroke-width="1.2"/>
<text x="465" y="517" font-size="12" font-weight="bold" fill="#0B2545" text-anchor="middle">W-03 · Cliente del servicio</text>
<text x="465" y="534" font-size="10.5" fill="#5B6770" text-anchor="middle">fetch nativo · sin llave de API</text>
<line x1="610" y1="413" x2="670" y2="413" stroke="#0B2545" stroke-width="1.9" marker-start="url(#m_navy)" marker-end="url(#m_navy)"/>
<text x="640" y="403" font-size="10" font-weight="bold" fill="#0B2545" text-anchor="middle">REST</text>
<text x="640" y="430" font-size="10" font-weight="bold" fill="#0B2545" text-anchor="middle">JSON</text>
<text x="640" y="443" font-size="10" font-weight="bold" fill="#0B2545" text-anchor="middle">y .xlsx</text>
<rect x="670" y="280" width="290" height="290" rx="10" fill="#E8F1FA" stroke="#1F5F99" stroke-width="2.2"/>
<text x="815" y="304" font-size="15" font-weight="bold" fill="#0B2545" text-anchor="middle">Servicio de retención</text>
<text x="815" y="322" font-size="11" fill="#5B6770" text-anchor="middle">.NET 10 LTS + ASP.NET Core · 127.0.0.1:5080</text>
<rect x="685" y="336" width="260" height="46" rx="7" fill="#FFFFFF" stroke="#1F5F99" stroke-width="1.2"/>
<text x="815" y="355" font-size="12" font-weight="bold" fill="#0B2545" text-anchor="middle">S-01 · API REST</text>
<text x="815" y="372" font-size="10.5" fill="#5B6770" text-anchor="middle">Implementa el contrato 0.2.0 · sin llave</text>
<rect x="685" y="390" width="260" height="46" rx="7" fill="#FFFFFF" stroke="#1F5F99" stroke-width="1.2"/>
<text x="815" y="409" font-size="12" font-weight="bold" fill="#0B2545" text-anchor="middle">S-02 · Motor de liquidación</text>
<text x="815" y="426" font-size="10.5" fill="#5B6770" text-anchor="middle">decimal de C# · sin redondeo intermedio</text>
<rect x="685" y="444" width="260" height="46" rx="7" fill="#FFFFFF" stroke="#1F5F99" stroke-width="1.2"/>
<text x="815" y="463" font-size="12" font-weight="bold" fill="#0B2545" text-anchor="middle">S-04 · Archivos Excel</text>
<text x="815" y="480" font-size="10.5" fill="#5B6770" text-anchor="middle">ClosedXML 0.105 · lee valores, no fórmulas</text>
<rect x="685" y="498" width="260" height="46" rx="7" fill="#FFFFFF" stroke="#1F5F99" stroke-width="1.2"/>
<text x="815" y="517" font-size="12" font-weight="bold" fill="#0B2545" text-anchor="middle">S-05 · Traza</text>
<text x="815" y="534" font-size="10.5" fill="#5B6770" text-anchor="middle">Interfaz · SQLite hoy, Oracle 19c después</text>
<rect x="320" y="600" width="290" height="56" rx="8" fill="#FFFFFF" stroke="#7A8794" stroke-width="1.5" stroke-dasharray="5 4"/>
<text x="465" y="624" font-size="13" font-weight="bold" fill="#0B2545" text-anchor="middle">Contrato OpenAPI 3.1</text>
<text x="465" y="642" font-size="10.5" fill="#5B6770" text-anchor="middle">contracts/retencion-api.openapi.yaml</text>
<circle cx="604" cy="606" r="10" fill="#B45309"/>
<text x="604" y="610.5" font-size="11.5" font-weight="bold" fill="#FFFFFF" text-anchor="middle">!</text>
<line x1="465" y1="600" x2="465" y2="570" stroke="#7A8794" stroke-width="1.5" stroke-dasharray="4 4"/>
<text x="475" y="590" font-size="10" fill="#5B6770">consume</text>
<line x1="612" y1="628" x2="680" y2="572" stroke="#7A8794" stroke-width="1.5" stroke-dasharray="4 4"/>
<text x="640" y="652" font-size="10" fill="#5B6770" text-anchor="middle">implementa</text>
<rect x="670" y="600" width="290" height="56" rx="8" fill="#FFFFFF" stroke="#1F5F99" stroke-width="1.5"/>
<text x="815" y="624" font-size="13" font-weight="bold" fill="#0B2545" text-anchor="middle">Base de traza · SQLite</text>
<text x="815" y="642" font-size="10.5" fill="#5B6770" text-anchor="middle">datos/traza.db · sin nombres de accionistas</text>
<line x1="900" y1="570" x2="900" y2="600" stroke="#0B2545" stroke-width="1.9" marker-end="url(#m_navy)"/>
<text x="310" y="690" font-size="10.5" fill="#5B6770">Sin WebLogic, sin autenticación y sin Docker. Puertos 3000 y 5080 (se evitan 5000 y 7000, del AirPlay de macOS).</text>
<text x="310" y="708" font-size="10.5" fill="#5B6770">El Excel se lee y se genera solo en el servicio (ClosedXML); la corrida vive en la memoria de la aplicación web.</text>
<text x="310" y="726" font-size="10.5" fill="#5B6770">El navegador nunca llama al servicio. Sin autenticación, la barrera es escuchar solo en 127.0.0.1.</text>
<rect x="1030" y="250" width="210" height="300" rx="10" fill="#FFFFFF" stroke="#1F5F99" stroke-width="1.5" stroke-dasharray="6 4"/>
<text x="1135" y="278" font-size="13" font-weight="bold" fill="#1F5F99" text-anchor="middle">Fase posterior</text>
<text x="1135" y="296" font-size="10.5" fill="#5B6770" text-anchor="middle">fuera de la demo</text>
<text x="1048" y="328" font-size="11.5" font-weight="bold" fill="#0B2545">Aplicativo Accionistas</text>
<text x="1048" y="344" font-size="10.5" fill="#5B6770">consume el contrato OpenAPI</text>
<text x="1048" y="378" font-size="11.5" font-weight="bold" fill="#0B2545">Oracle 19c del banco</text>
<text x="1048" y="394" font-size="10.5" fill="#5B6770">reemplaza a SQLite en la traza</text>
<text x="1048" y="428" font-size="11.5" font-weight="bold" fill="#0B2545">Autenticación</text>
<text x="1048" y="444" font-size="10.5" fill="#5B6770">si el banco decide continuar</text>
<text x="1048" y="478" font-size="11.5" font-weight="bold" fill="#0B2545">Despliegue en el banco</text>
<text x="1048" y="494" font-size="10.5" fill="#5B6770">por ahora no se hace</text>
<line x1="960" y1="300" x2="1030" y2="300" stroke="#1F5F99" stroke-width="1.9" stroke-dasharray="6 4" marker-end="url(#m_blue)"/>
<text x="995" y="290" font-size="10" font-weight="bold" fill="#1F5F99" text-anchor="middle">Integración</text>
<rect x="40" y="780" width="1200" height="115" rx="10" fill="#FFF6E5" stroke="#B45309" stroke-width="1.2"/>
<text x="60" y="806" font-size="14" font-weight="bold" fill="#B45309">Supuestos y puntos por confirmar</text>
<text x="60" y="828" font-size="12" fill="#0B2545">•  Respuestas del 14 dic: la demo no tiene autenticación, por ahora no se despliega en el banco y la retención es mes a mes.</text>
<text x="60" y="846" font-size="12" fill="#0B2545">!  Montos como texto decimal en el contrato («180000000.00»), para no perder exactitud en JavaScript; se confirma en el OpenAPI.</text>
<text x="60" y="864" font-size="12" fill="#0B2545">•  El Excel se lee con el valor que guardó Excel en cada celda, nunca recalculando fórmulas; solo .xlsx sin macros, leído en memoria.</text>
<text x="60" y="882" font-size="12" fill="#0B2545">•  La corrida vive en la memoria de la aplicación web y no se guarda: se exporta antes de cerrar (HU-02 y HU-03).</text>
</svg>
```
