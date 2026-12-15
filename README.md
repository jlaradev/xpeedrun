# Xpeedrun

**Demo / Demo en línea:** [https://xpeedrun.amplify.app/](https://xpeedrun.amplify.app/)

**Language / Idioma:** [Español](#espanol) · [English](#english)

---

<a id="espanol"></a>
## Español

### Descripción

**Xpeedrun** es un juego de plataformas y acción 2D de partidas rápidas, desarrollado en Unity y publicado como juego WebGL. Combina mapas generados proceduralmente, combate y una competencia diaria en línea: quienes juegan el desafío del día recorren el mismo mapa y pueden comparar sus mejores tiempos en una tabla global.

### El reto que aborda

En un speedrun competitivo, comparar tiempos solo es útil si todos juegan el mismo recorrido bajo las mismas reglas. En Xpeedrun, un servicio asigna al desafío diario una fecha UTC, una semilla y una versión del generador. El juego usa esos datos para producir el mapa del día; el backend conserva la referencia del desafío y valida que el resultado enviado corresponda a ella.

La semilla se crea de manera **bajo demanda**: la primera solicitud del día crea y guarda el desafío si aún no existe. No hay una tarea programada que genere desafíos que nadie vaya a consultar. Las escrituras condicionales de DynamoDB hacen que las solicitudes simultáneas sigan usando un único desafío para esa fecha.

### Cómo funciona el juego

Al iniciar una partida, el generador construye una sala principal con terreno y plataformas, distribuye enemigos y conecta el recorrido con una sala de jefe. La generación se inicializa con una semilla; en el modo diario también se comprueba la versión del generador recibida. Por eso, la misma semilla y la misma versión reproducen el desafío esperado.

- **Practice Mode:** empieza un mapa local con una semilla nueva. La partida no se envía ni se guarda en el ranking.
- **Daily Ranking:** requiere iniciar sesión, descargar el desafío UTC del día y jugar su mapa compartido. Para enviar un resultado, la cuenta debe tener un nombre público.
- **Victoria:** el cronómetro se detiene y el menú muestra el tiempo final. En el modo diario, el juego envía el resultado y permite consultar los diez mejores tiempos y la posición de la cuenta.
- **Mejor marca:** el servidor guarda el mejor tiempo de cada jugador para cada fecha; un envío más lento no reemplaza uno más rápido. La primera marca del día se guarda aunque todavía no haya otra con la cual compararla.
- **Retry / New Run:** reintentar conserva la semilla de la partida; `NEW RUN` inicia otro mapa de práctica. Reintentar un desafío diario conserva el mapa compartido del día.

El gameplay incluye movimiento lateral, salto, salto adicional en el aire, salto de pared, deslizamiento por paredes, dash, disparos, enemigos terrestres y voladores, encuentros de jefe y botiquines que restauran salud hasta el máximo del jugador. La interfaz incluye menús de pausa, derrota y victoria, pantallas de controles y opciones de audio, y un cronómetro de speedrun que sigue corriendo durante la pausa y se detiene al terminar la partida.

#### Controles

| Acción | Control |
| --- | --- |
| Moverse | `A` / `D` o flechas izquierda / derecha |
| Saltar | `Z` o `Space` |
| Dash | `Left Shift`, clic derecho o doble toque en la misma dirección |
| Disparar | `X` o clic izquierdo |
| Pausar / reanudar | `Escape` o `Enter` |
| Interactuar con menús | Mouse |

Los menús también incluyen ajustes de audio separados para volumen maestro, música y efectos de sonido; las preferencias se guardan entre sesiones.

### Servicios de AWS

| Servicio | Uso en Xpeedrun | Motivo |
| --- | --- | --- |
| **AWS Amplify Hosting** | Publica el build de Unity WebGL en [xpeedrun.amplify.app](https://xpeedrun.amplify.app/). | Distribuye el juego como demo web sin requerir una instalación local de Unity. |
| **Amazon Cognito** | Gestiona el registro e inicio de sesión mediante una página donde el jugador puede crear una cuenta con correo y contraseña o iniciar sesión. El juego usa la cuenta autenticada para acceder a las funciones del ranking. | Proporciona identidad de jugador sin incluir credenciales de AWS ni implementar autenticación propia en el juego. |
| **Amazon API Gateway** | Expone por HTTPS las rutas `GET /challenge/today`, `POST /runs`, `GET /leaderboard/{date}`, `GET /profile` y `PUT /profile/username`, conectadas con las funciones Lambda. | Sirve de frontera entre el cliente WebGL y el backend; las operaciones protegidas usan tokens JWT de Cognito. |
| **AWS Lambda** | Ejecuta cuatro handlers Python: `XpeedrunGetDailyChallenge` (`app.get_challenge`), `XpeedrunSubmitDailyRun` (`app.submit_run`), `XpeedrunGetDailyLeaderboard` (`app.get_leaderboard`) y `XpeedrunPlayerProfile` (`app.player_profile`). | Ejecuta las operaciones cuando se solicitan, sin mantener un servidor de juego encendido continuamente. |
| **Amazon DynamoDB** | Guarda desafíos y semillas, perfiles, reservas de nombres públicos y mejores tiempos por jugador y fecha. La tabla usa claves `PK` / `SK` y el índice `ByDateAndTime` para consultar el ranking. | Ofrece almacenamiento administrado para lecturas y actualizaciones del ranking, y escrituras condicionales para evitar registros duplicados o inconsistentes. |
| **AWS IAM** | El rol de ejecución de Lambda usa `AWSLambdaBasicExecutionRole` para los logs de CloudWatch y una política de acceso a DynamoDB. | Limita las operaciones de AWS al backend y evita distribuir credenciales IAM en el cliente del juego. |

Los servicios de ranking y almacenamiento revisados están desplegados en la región **`us-east-2`**.

#### Inicio de sesión y nombres públicos

Al seleccionar iniciar sesión o crear una cuenta, el jugador es redirigido a una página de Cognito para registrarse con correo y contraseña o iniciar sesión. Una vez autenticado, puede acceder a las funciones del ranking.

El nombre público del ranking es distinto del correo de la cuenta:

- Debe tener entre **3 y 16 caracteres** y usar letras inglesas (`A–Z`), números o guion bajo (`_`); no admite espacios ni caracteres acentuados.
- Es **único globalmente y no distingue mayúsculas**: `Runner_1` y `runner_1` cuentan como el mismo nombre.
- Cada cuenta puede elegirlo **una sola vez**. La misma solicitud repetida conserva el nombre actual, pero no se puede cambiar por otro.
- El backend reserva el nombre y crea el perfil en una transacción de DynamoDB para evitar que dos cuentas reclamen el mismo nombre a la vez.

#### Flujo del ranking diario

1. El jugador inicia sesión con Cognito. Para participar, primero elige su nombre público único.
2. Unity solicita el desafío a API Gateway. La función Lambda consulta el desafío de la fecha UTC; si no existe, genera una semilla y guarda la semilla y la versión del generador en DynamoDB.
3. Unity genera el mapa usando esa semilla y versión. El cronómetro y el estado de juego se ejecutan en el cliente WebGL.
4. Al ganar, el cliente envía fecha, semilla, versión y tiempo en milisegundos. Lambda comprueba que la cuenta esté autenticada, que exista el nombre público y que los datos coincidan con el desafío.
5. DynamoDB conserva el mejor tiempo de esa cuenta para ese día. La API devuelve el resultado y permite consultar el top 10 y la posición personal, incluso si el jugador queda fuera de esas diez entradas.

El calendario del desafío usa **UTC**. Se aceptan resultados del día actual y del día UTC anterior para que una partida que cruce la medianoche no se pierda.

#### Latencia de Lambda

Las cuatro funciones consultadas están configuradas para ejecutarse bajo demanda y **no tienen Provisioned Concurrency**. Por eso, un **cold start** (inicialización de un entorno de ejecución después de un periodo sin invocaciones) puede añadir demora a la primera solicitud; no existe un periodo fijo de “enfriamiento” que garantice cuándo ocurre. Es una causa plausible, no un diagnóstico confirmado de cualquier demora: la red, API Gateway, Cognito o DynamoDB también pueden influir. Además, la primera consulta de cada día puede necesitar crear el desafío en DynamoDB. Para confirmar un cold start concreto habría que revisar `Init Duration` y los tiempos de ejecución en los logs de CloudWatch.

#### Permisos IAM y nota de despliegue

La política consultada para el rol de ejecución incluye `GetItem`, `PutItem` y `UpdateItem` sobre la tabla `XpeedrunDailyRanking`, además de `Query` sobre el índice `ByDateAndTime`; también está asociada la política administrada `AWSLambdaBasicExecutionRole`.

#### Limitaciones de infraestructura

El repositorio contiene el código de Lambda y sus pruebas, pero no una plantilla de infraestructura como código para crear la tabla, el índice, el User Pool, la API, los roles IAM y el despliegue de funciones. Esos recursos se configuraron y despliegan por separado.

### Estructura y desarrollo

- `Assets/`: escenas, scripts, arte, audio, prefabs, configuración y plantilla WebGL de Unity.
- `Assets/Scenes/MainMenu.unity`: escena inicial configurada para los builds.
- `Assets/Plugins/WebGL/CognitoAuth.jslib`: integración de autenticación de Cognito para WebGL.
- `Assets/Scripts/DailyRankingApi.cs`: solicitudes del cliente al servicio de ranking.
- `backend/daily-ranking/src/app.py`: handlers de las cuatro funciones Lambda.
- `backend/daily-ranking/tests/test_app.py`: pruebas unitarias del backend.
- `ProjectSettings/` y `Packages/`: configuración y dependencias del proyecto Unity.

El proyecto usa **Unity `6000.7.0f1`**. La plantilla WebGL `Xpeedrun` adapta el canvas al espacio del navegador y conserva la proporción del juego. Para generar una build, abre el proyecto con esa versión de Unity y selecciona WebGL. El editor también ofrece **Tools → WebGL → Build and Run on Fixed Port (60569)** y **Tools → WebGL → Serve Existing Build on Fixed Port (60569)**.

Para ejecutar las pruebas del backend con Python instalado:

```text
python -B -m unittest discover -s backend/daily-ranking/tests -v
```

---

<a id="english"></a>
## English

### Overview

**Xpeedrun** is a fast-session 2D action platformer built with Unity and published as a WebGL game. It combines procedurally generated levels, combat, and an online daily competition: players attempting the same daily challenge run the same map and can compare their best completion times on a shared leaderboard.

### The challenge

Speedrun times are only meaningfully comparable when everyone plays the same route under the same rules. In Xpeedrun, a service assigns each daily challenge a UTC date, a seed, and a generator version. The game uses those values to build that day's map, while the backend stores the canonical challenge and checks submitted results against it.

The seed is generated **on demand**: the first request for a UTC date creates and stores the challenge if one does not exist. There is no scheduled job creating challenges nobody requests. DynamoDB conditional writes ensure concurrent first requests still converge on one challenge for that date.

### How the game works

At the start of a run, the generator builds a main room with terrain and platforms, places enemies, and connects the route to a boss room. Generation is initialized from a seed; daily runs also check the generator version received from the service. Therefore, the same seed and generator version reproduce the intended challenge.

- **Practice Mode:** starts a local map with a new seed. The run is not submitted to or saved on the leaderboard.
- **Daily Ranking:** requires sign-in, downloads the current UTC challenge, and uses its shared map. The account must have a public player name before it can submit a result.
- **Victory:** stops the run timer and displays the final time. In Daily Ranking, the game submits the result and lets the player view the top ten times and their own position.
- **Personal best:** the server stores each player's best time for each date; a slower submission does not replace a faster one. A player's first result is stored even when there is no earlier result to compare against.
- **Retry / New Run:** retrying keeps the current run's seed; `NEW RUN` starts a different practice map. Retrying a daily challenge keeps that day's shared map.

Gameplay includes horizontal movement, jumping, an additional midair jump, wall jumps, wall sliding, dashing, projectile combat, ground and flying enemies, boss encounters, and medkits that restore health up to the player's maximum. The UI includes pause, defeat, and victory menus, controls and audio-options screens, and a speedrun timer that keeps running while the game is paused and stops when the run ends.

#### Controls

| Action | Control |
| --- | --- |
| Move | `A` / `D` or Left / Right Arrow |
| Jump | `Z` or `Space` |
| Dash | `Left Shift`, right mouse button, or double-tap the same direction |
| Shoot | `X` or left mouse button |
| Pause / resume | `Escape` or `Enter` |
| Use menus | Mouse |

The menus also provide separate master, music, and sound-effects volume controls; preferences persist between sessions.

### AWS services

| Service | How Xpeedrun uses it | Why it is used |
| --- | --- | --- |
| **AWS Amplify Hosting** | Hosts the Unity WebGL build at [xpeedrun.amplify.app](https://xpeedrun.amplify.app/). | Distributes the game as a browser demo without requiring players to install Unity. |
| **Amazon Cognito** | Handles registration and sign-in through a page where players can create an account with an email and password or sign in. The game uses the authenticated account to access leaderboard features. | Provides player identity without putting AWS credentials in the game client or implementing a custom authentication system. |
| **Amazon API Gateway** | Exposes the HTTPS routes `GET /challenge/today`, `POST /runs`, `GET /leaderboard/{date}`, `GET /profile`, and `PUT /profile/username`, connected to the Lambda functions. | Acts as the boundary between the WebGL client and backend; protected operations use Cognito JWTs. |
| **AWS Lambda** | Runs four Python handlers: `XpeedrunGetDailyChallenge` (`app.get_challenge`), `XpeedrunSubmitDailyRun` (`app.submit_run`), `XpeedrunGetDailyLeaderboard` (`app.get_leaderboard`), and `XpeedrunPlayerProfile` (`app.player_profile`). | Runs backend operations on demand without keeping a game server continuously running. |
| **Amazon DynamoDB** | Stores daily challenges and seeds, player profiles, public-name reservations, and each player's best time per date. The table uses `PK` / `SK` keys and the `ByDateAndTime` index to query rankings. | Provides managed storage for leaderboard reads and updates, with conditional writes to prevent conflicting or duplicate records. |
| **AWS IAM** | Lambda's execution role uses `AWSLambdaBasicExecutionRole` for CloudWatch logging and a DynamoDB access policy. | Limits AWS access to the backend and avoids distributing IAM credentials to the game client. |

The inspected ranking and storage services are deployed in the **`us-east-2`** region.

#### Sign-in and public player names

When players choose to sign in or create an account, they are redirected to a Cognito page to register with an email and password or sign in. Once authenticated, they can access the leaderboard features.

The leaderboard's public player name is separate from the account email:

- It must contain **3–16 characters** and use English letters (`A–Z`), digits, or underscores (`_`); spaces and accented characters are not accepted.
- It is **globally unique and case-insensitive**: `Runner_1` and `runner_1` are considered the same name.
- Each account can choose a name **only once**. Repeating the same request keeps the existing name, but it cannot be changed to a different one.
- The backend reserves the name and creates the profile in a DynamoDB transaction, preventing two accounts from claiming the same name concurrently.

#### Daily leaderboard flow

1. The player signs in with Cognito. To compete, the account first chooses its unique public name.
2. Unity requests the challenge through API Gateway. The Lambda function looks up the current UTC challenge; if none exists, it generates a seed and stores the seed and generator version in DynamoDB.
3. Unity generates the map from that seed and version. The timer and game state run in the WebGL client.
4. On victory, the client submits the date, seed, generator version, and completion time in milliseconds. Lambda checks that the account is authenticated, has a public name, and submitted values match the challenge.
5. DynamoDB keeps the account's best time for that date. The API returns the result and supports queries for the top ten and the player's position, including players outside those ten entries.

The challenge calendar uses **UTC**. Results are accepted for the current UTC day and the previous UTC day so a run that crosses midnight is not lost.

#### Lambda latency

The four inspected functions run on demand and have **no Provisioned Concurrency** configured. A **cold start** (initializing an execution environment after a period without invocations) can therefore add latency to a first request; there is no fixed “cooldown” period that predicts exactly when this happens. It is a plausible contributor, not a confirmed explanation for every delay: the network, API Gateway, Cognito, or DynamoDB can also affect response time. In addition, the first challenge request of a UTC day may need to create the DynamoDB item. Confirming a specific cold start requires checking `Init Duration` and invocation timings in CloudWatch logs.

#### IAM permissions and deployment note

The inspected execution-role policy includes `GetItem`, `PutItem`, and `UpdateItem` on the `XpeedrunDailyRanking` table, plus `Query` on the `ByDateAndTime` index; the managed `AWSLambdaBasicExecutionRole` policy is also attached.

#### Infrastructure scope

This repository contains the Lambda code and its tests, but no infrastructure-as-code template to create the table, index, User Pool, API, IAM roles, or deploy the functions. Those resources are configured and deployed separately.

### Project structure and development

- `Assets/`: Unity scenes, scripts, art, audio, prefabs, configuration, and the WebGL template.
- `Assets/Scenes/MainMenu.unity`: the startup scene configured for builds.
- `Assets/Plugins/WebGL/CognitoAuth.jslib`: Cognito authentication integration for WebGL.
- `Assets/Scripts/DailyRankingApi.cs`: client requests to the ranking service.
- `backend/daily-ranking/src/app.py`: handlers for the four Lambda functions.
- `backend/daily-ranking/tests/test_app.py`: backend unit tests.
- `ProjectSettings/` and `Packages/`: Unity project configuration and dependencies.

The project uses **Unity `6000.7.0f1`**. The `Xpeedrun` WebGL template adapts the canvas to the browser viewport while preserving the game's aspect ratio. To build, open the project with that Unity version and select WebGL. The editor also provides **Tools → WebGL → Build and Run on Fixed Port (60569)** and **Tools → WebGL → Serve Existing Build on Fixed Port (60569)**.

To run the backend unit tests with Python installed:

```text
python -B -m unittest discover -s backend/daily-ranking/tests -v
```

### Créditos de recursos visuales / Visual asset credits

Algunos recursos visuales de Xpeedrun fueron creados por CraftPix.net y se utilizan conforme a los términos de su licencia aplicable. Consulta la [licencia de CraftPix](https://craftpix.net/file-licenses/).

Some visual assets in Xpeedrun were created by CraftPix.net and are used under the applicable license terms. See the [CraftPix license](https://craftpix.net/file-licenses/).