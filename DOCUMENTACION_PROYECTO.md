# Reparto a contrarreloj — documentación del proyecto

**Proyecto:** `Proyecto_U2` · **Unity:** `6000.3.26f1` · **Revisión:** 15 de diciembre de 2026.

**Raíz local:** `C:/Users/Alejo/Videojuegos/Proyecto_U2/`. Todas las rutas siguientes son relativas a esa carpeta, salvo indicación contraria.

Documento basado en los scripts actuales, los prefabs, `ProjectSettings` y la inspección de las tres escenas guardadas mediante el Editor de Unity. Describe lo que está implementado; no confirma el estado de despliegue ni las reglas publicadas en Firebase Console. Las jerarquías corresponden al estado guardado, no a los objetos temporales de una partida.

## Índice

1. [Mapa general y rutas](#1-mapa-general-y-rutas)
2. [Carpetas de Assets](#2-carpetas-de-assets)
3. [Prefabs principales](#3-prefabs-principales)
4. [Scripts propios: ubicación y función](#4-scripts-propios-ubicación-y-función)
5. [Configuración de Mirror](#5-configuración-de-mirror)
6. [Firebase y datos guardados](#6-firebase-y-datos-guardados)
7. [Modificar tiempo, velocidad y puntuación](#7-modificar-tiempo-velocidad-y-puntuación)
8. [Hierarchy de las tres escenas](#8-hierarchy-de-las-tres-escenas)
9. [Mantenimiento y comprobaciones](#9-mantenimiento-y-comprobaciones)
10. [Anexos de inventario](#10-anexos-de-inventario)

## 1. Mapa general y rutas

El juego es cooperativo: los repartidores recogen paquetes en un depósito y los llevan al destino indicado antes de terminar la ronda. Los livianos requieren un jugador; los pesados, dos. El equipo acumula puntos base y un bono por rapidez. Mirror sincroniza la partida; Firebase conserva perfiles y resultados.

```text
Proyecto_U2/
├── Assets/                 Contenido que importa Unity: escenas, prefabs, scripts, arte y SDK
├── Packages/               manifest.json y resolución de paquetes de Unity
├── ProjectSettings/        Configuración compartida: render, entradas, escenas, Player Settings
├── UserSettings/           Preferencias locales del Editor
├── Library/                Caché de importación y compilación generada por Unity
├── Temp/                   Archivos temporales de Unity
├── Logs/                   Registros del Editor y herramientas
├── Captures/               Capturas y archivos de inspección; fuera de Assets
├── Art/                    Carpeta auxiliar fuera de la importación de Unity
├── functions/              Carpeta presente, sin implementación de Functions encontrada
├── .vscode/                Configuración del editor de código
├── *.csproj, *.slnx        Solución/proyectos C# generados para el IDE
└── DOCUMENTACION_PROYECTO.md
```

**Diferencia entre rutas:** `Assets/Scenes/Barrio.unity` es un archivo del proyecto; `Barrio/Gameplay/DeliveryPoints` es una ruta de objetos dentro del Hierarchy de esa escena. Un prefab es una plantilla `.prefab`; su instancia en una escena puede tener modificaciones locales. Un objeto creado directamente en una escena no tiene necesariamente un prefab propio.

Los `.meta` conservan los GUID con los que Unity enlaza modelos, materiales, scripts y prefabs. Al mover o renombrar recursos, hacerlo desde Project o conservar el archivo y su `.meta` juntos.

### Escenas de distribución

Fuente: `ProjectSettings/EditorBuildSettings.asset`.

| Archivo | Estado | Función |
|---|---|---|
| `Assets/Scenes/MenuLobby.unity` | Habilitada | Menú, conexión y sala de espera |
| `Assets/Scenes/Barrio.unity` | Habilitada | Primer escenario, 15 destinos |
| `Assets/Scenes/ZonaIndustrial.unity` | Habilitada | Segundo escenario, 12 destinos |
| `Assets/Scenes/SampleScene.unity` | Deshabilitada | Escena auxiliar; no es una de las tres escenas principales |

En la lista guardada, SampleScene aparece antes de ZonaIndustrial pero está deshabilitada. No confundir la posición en esa lista con el índice final del build. El código propio utiliza principalmente nombres/rutas de escena.

### Flujo entre sistemas

```text
MenuLobby: MenuLobbyUIController → MirrorLobbyAdapter → RepartoNetworkManager
    → Host crea sala / clientes entran → todos Listo → Host inicia mapa
    → Barrio o ZonaIndustrial → DeliveryOrderManager
    → pedidos → recogida / transporte / entrega → puntos y métricas
    → RoundCompleted(RoundSnapshot)
    → RoundResultsCoordinator → cola local → FirebasePersistenceService
    → Firestore: players/{uid}/matchResults/{matchId}

Barrio termina → ScenarioAutoAdvance espera 7 s → ZonaIndustrial
```

## 2. Carpetas de Assets

**Núcleo** significa código/configuración propios del funcionamiento. **Dependencia** significa SDK o recurso del que puede depender el juego. **Biblioteca visual** significa un paquete importado: no implica que todos sus ejemplos y prefabs estén utilizados. El anexo muestra referencias detectadas desde las tres escenas; una ausencia en esa lista no demuestra que un archivo pueda eliminarse, porque hay herramientas que cargan recursos por ruta.

| Carpeta | Contenido y relevancia |
|---|---|
| `Assets/Scenes/` | **Núcleo.** Escenas principales y SampleScene auxiliar. |
| `Assets/Scripts/` | **Núcleo.** Reglas, personajes, interfaz, integración de red y persistencia. |
| `Assets/Characters/` | **Núcleo.** Cuatro prefabs jugables y `Animations/Courier_Playable.controller`. |
| `Assets/Prefabs/` | **Contenido propio.** Casas, depósito, correo alterno, jugador de lobby y montacargas adaptado. |
| `Assets/Materials/` | **Dependencia visual.** Materiales propios Barrio y subcarpeta ZonaIndustrial, incluidas conversiones a URP. |
| `Assets/UI/` | **Contenido propio.** `Sprites/`: fondo, emblema y botones del menú. |
| `Assets/Settings/` | **Configuración de render.** `PC_RPAsset.asset`, `PC_Renderer.asset`, variantes Mobile, perfiles de volumen y ajustes globales URP. Las asignaciones efectivas se consultan también en Graphics y Quality de Project Settings. |
| `Assets/Editor/` | Herramientas propias que construyen/configuran escenas y prefabs; pruebas en `Tests/`. Solo Editor, no lógica de ejecución del jugador. |
| `Assets/Mirror/` | **Dependencia de red.** Core, componentes, transportes y ejemplos del paquete. Los ejemplos son distintos del código propio de `Scripts/Networking`. |
| `Assets/Firebase/` | **Dependencia de persistencia.** SDK administrado y nativo, plugins y herramientas del Editor. Existen App, Auth y Firestore; DLL nativa App `14_2_0`. |
| `Assets/ExternalDependencyManager/` | Resolución de dependencias de SDK; relevante para importación y plataformas. |
| `Assets/Plugins/` | Ubicación para plugins de plataforma y auxiliares; revisar plataforma y referencias antes de modificar. |
| `Assets/StreamingAssets/` | Configuración de escritorio: `google-services-desktop.json`. |
| `Assets/DenysAlmaral/` | **Biblioteca importante.** CityPeople: personajes, peatones, modelos, materiales y animaciones usados por el juego. |
| `Assets/WarehousePack/` | **Biblioteca importante.** Paquetes, pallets, estantes, transpaletas, puertas y utilería industrial. Se usan prefabs `Prefabs/URP/`. |
| `Assets/RPG_FPS_game_assets_industrial/` | **Biblioteca importante.** Hangares, contenedores, silos, tuberías, generadores y suministros industriales. |
| `Assets/Game Assets/` | Biblioteca de recursos. En particular `Aegis77/Cardboard Boxes/Prefabs/Box 5.prefab` es el visual del paquete pesado. |
| `Assets/Toon Gas Station/` | Biblioteca urbana: gasolinera, edificios, barriles, calles, coches y señalización; usada también por herramientas del Barrio. |
| `Assets/LowpolyBakersHouse/` | Panadería y complementos, utilizados por la ampliación del Barrio. |
| `Assets/Brick Project Studio/` | Kits de arquitectura, interiores y utilería. Inspeccionar dependencias de las casas/prefabs propios antes de retirar recursos. |
| `Assets/Simple Vehicle Pack/` | Vehículos y ejemplos. Usado para tráfico/coches decorativos; Taxi aparece en ZonaIndustrial. |
| `Assets/FreeForkLift/` | Montacargas original, demo y controladores del paquete. La versión estacionada propia está en `Prefabs/ZonaIndustrial/`. |
| `Assets/SimpleNaturePack/` | Biblioteca de árboles, rocas y vegetación. |
| `Assets/Synty/` | SimpleSky, shaders/materiales y herramientas del proveedor. El generador industrial referencia SimpleSky y luego aplica su acabado de cielo propio. |
| `Assets/SciFi Warehouse Kit/` | Biblioteca adicional de almacenes; distinguir su contenido del WarehousePack utilizado por la lógica de paquetes. |
| `Assets/HardArtcore/` | Biblioteca `UI/SimpleIcons`: iconos y escena de demostración. |
| `Assets/TextMesh Pro/` | Dependencia de textos e inputs TMP del menú. |
| `Assets/Editor Default Resources/` | Recursos destinados a herramientas del Editor. |
| `Assets/ScriptTemplates/` | Plantillas de scripts y utilidad de organización del Editor; no controla entregas ni puntuación. |
| `Assets/TutorialInfo/` | Readme y herramientas de la plantilla inicial del proyecto. |
| `Assets/Screenshots/` | Capturas; no confundir con recursos del menú en `UI/Sprites/`. |
| `Assets/_Recovery/` | Copias de recuperación de escenas; no son escenas principales de distribución. |

Archivos sueltos relevantes: `Assets/google-services.json` configura Firebase; `Assets/InputSystem_Actions.inputactions` es el asset de acciones registrado en Build Settings; `Assets/Readme.asset` pertenece a la plantilla. El controlador y el interactor propios también leen dispositivos directamente mediante `UnityEngine.InputSystem`.

## 3. Prefabs principales

El catálogo completo de todos los `.prefab` importados está al final de este mismo documento. Esta tabla identifica los que conviene localizar primero.

| Ruta | Uso |
|---|---|
| `Assets/Characters/Prefabs/Courier_Luna.prefab` | Repartidora Luna; índice 0, prefab principal del NetworkManager. |
| `Assets/Characters/Prefabs/Courier_Mateo.prefab` | Repartidor Mateo; índice 1. |
| `Assets/Characters/Prefabs/Courier_Sara.prefab` | Repartidora Sara; índice 2. |
| `Assets/Characters/Prefabs/Courier_Bruno.prefab` | Repartidor Bruno; índice 3. |
| `Assets/Prefabs/Networking/RepartoRoomPlayer.prefab` | Representante de un participante en la sala; no es el avatar que camina en el mapa. |
| `Assets/Prefabs/Casa_Barrio_01.prefab` | Casa reutilizable del Barrio. |
| `Assets/Prefabs/Casa_Barrio_02.prefab` | Segunda variante de casa. |
| `Assets/Prefabs/Casa_Barrio_03.prefab` | Tercera variante de casa. |
| `Assets/Prefabs/Depot_Mensajeria.prefab` | Edificio/estructura del depósito de mensajería. |
| `Assets/Prefabs/Edificio_Correo_Alterno.prefab` | Variante de edificio de correo disponible en el proyecto. |
| `Assets/Prefabs/ZonaIndustrial/Forklift_Parked.prefab` | Montacargas decorativo adaptado. El generador elimina controladores y rigidbodies de la instancia original al preparar esta versión. |
| `Assets/WarehousePack/Prefabs/URP/ShippedParcel.prefab` | Modelo del pedido liviano en ambos escenarios; también puede usarse como decoración. |
| `Assets/Game Assets/Aegis77/Cardboard Boxes/Prefabs/Box 5.prefab` | Modelo del pedido pesado en ambos escenarios. |
| `Assets/WarehousePack/Prefabs/URP/EuroPallet.prefab` | Pallet. |
| `Assets/WarehousePack/Prefabs/URP/PalletRack_StartBay.prefab` | Estantería inicial. |
| `Assets/WarehousePack/Prefabs/URP/PalletRack_AddOnBay.prefab` | Ampliación de estantería. |
| `Assets/WarehousePack/Prefabs/URP/HandPalletJack.prefab` | Transpaleta decorativa. |
| `Assets/WarehousePack/Prefabs/URP/PackingTable.prefab` | Mesa de preparación. |
| `Assets/RPG_FPS_game_assets_industrial/Containers/Cargo_container_v1/Cargo_container_v1_LD1close.prefab` | Contenedor industrial cerrado. |
| `Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v2/Hangar_v2.prefab` | Hangar del depósito. |
| `Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v3/Hangar_v3.prefab` | Hangar de ensamblaje. |
| `Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v4/Hangar_v4.prefab` | Hangar del taller. |

Los cuatro personajes comparten capacidades. En su raíz se configuran `CourierCharacterController`, `PlayableCharacterProfile`, `CharacterController`, `CourierPackageInteractor` y componentes Mirror. El Animator usa `Assets/Characters/Animations/Courier_Playable.controller`; el perfil referencia anclas de cámara y de identificación visual. `CarryPoint` se busca o crea al ejecutar el interactor.

**Una caja decorativa no equivale a un pedido.** `DeliveryOrderManager` instancia el visual, le asigna `PackageInteractable`, genera la baliza y registra la orden. En las cajas de pedido desactiva los colliders del modelo. Los puntos de entrega están guardados como objetos de escena con `DeliveryPoint`, no como una colección de prefabs propios por destino.

## 4. Scripts propios: ubicación y función

### Personajes y ambiente

| Ruta | Qué hace y dónde interviene |
|---|---|
| `Assets/Scripts/Characters/CourierCharacterController.cs` | Movimiento relativo a cámara, caminar/sprint, salto, gravedad y parámetros del Animator. Solo procesa entrada si `IsLocalControlled`. En cada prefab Courier. |
| `Assets/Scripts/Characters/PlayableCharacterProfile.cs` | Identidad Luna/Mateo/Sara/Bruno, nombre, rol, colores y símbolos; mantiene anclas visuales. No define estadísticas diferentes por personaje. |
| `Assets/Scripts/Characters/PlayableCharacterSpawnZone.cs` | Referencias a los cuatro prefabs, slots de aparición y cámara. Crea personajes en modo local y expone `GetSpawnSlot` para red; con red activa evita el spawn local duplicado. Puede recordar selección mediante PlayerPrefs. |
| `Assets/Scripts/Characters/CourierThirdPersonCamera.cs` | Seguimiento, órbita, zoom, límites, colisiones y vista general. En `Barrio/UI/BarrioCamera` y `ZonaIndustrial/Cameras/IndustrialCamera`. |
| `Assets/Scripts/CityPeopleSidewalkWalker.cs` | Peatones por waypoints, rotación, animaciones, pausas y recorrido de ida/vuelta configurable. En NPCs del Barrio e industriales. |
| `Assets/Scripts/Gameplay/BarrioTrafficVehicle.cs` | Tráfico por waypoints con aceleración, frenado, giro y distancias de seguridad. |

### Jugabilidad

| Ruta | Qué hace |
|---|---|
| `Assets/Scripts/Gameplay/DeliveryOrderManager.cs` | Coordina ronda, reloj, órdenes, destinos, recogida, carga cooperativa, entrega, puntuación, HUD y navegación. Publica estado en red y emite el resultado final. También declara `PackageType`, `DeliveryOrderState`, `DeliveryOrder` y `NetworkOrderSnapshot`. Está en el objeto `Gameplay` de ambos mapas. |
| `Assets/Scripts/Gameplay/DeliveryScoringCalculator.cs` | Declara `DeliveryScoringConfig`, calcula tiempo objetivo, puntos base, bono y récords de menor tiempo. Es lógica compartida; no es un componente para añadir al Hierarchy. |
| `Assets/Scripts/Gameplay/DeliveryPoint.cs` | ID del destino y referencia a su collider trigger. `Contains` comprueba la huella horizontal y tolerancia de altura para aceptar una entrega. |
| `Assets/Scripts/Gameplay/PackageInteractable.cs` | Guarda `orderId`, origen y gestor de una caja instanciada. No genera pedidos por sí solo. |
| `Assets/Scripts/Gameplay/CourierPackageInteractor.cs` | Lee E para recoger/entregar y Q para soltar, mantiene pedido/ancla de carga y solicita acciones al servidor cuando hay red. Libera carga al desactivarse/destruirse cuando corresponde. |
| `Assets/Scripts/Gameplay/DeliveryGuideVisual.cs` | Presentación de balizas: anillo, haz y texto orientado a cámara para paquete/destino. |
| `Assets/Scripts/Gameplay/ScenarioAutoAdvance.cs` | Tras el fin de ronda espera el retraso configurado y cambia al siguiente mapa. En red lo solicita el Host para todos. Está en Barrio; no hay una siguiente transición equivalente configurada en ZonaIndustrial. |

### Interfaz y red

| Ruta | Qué hace |
|---|---|
| `Assets/Scripts/UI/MenuLobbyUIController.cs` | Alterna paneles, recoge nombre/IP/puerto, conecta botones, tarjetas de jugadores, estado Listo y selección de mapa. Guarda preferencias locales. En `MenuCanvas`. |
| `Assets/Scripts/UI/ArcadeButtonFX.cs` | Feedback visual/animación de interacción de botones del menú. |
| `Assets/Scripts/UI/LobbyDataModels.cs` | Modelos `LobbyConnectionSettings` y `LobbySlotViewData`: datos de conexión y representación de cada plaza. |
| `Assets/Scripts/UI/MirrorLobbyAdapter.cs` | Puente entre UI y Mirror: crear/unirse/salir, endpoint, Listo, elegir escena e iniciar. Actualiza slots cada 0,25 s. Incluye una rama de simulación para compilaciones sin `MIRROR_PRESENT`; no es la red utilizada en esta copia. |
| `Assets/Scripts/Networking/RepartoNetworkManager.cs` | Extiende `NetworkRoomManager`; crea el avatar según índice de slot y spawn de la escena. Gestiona reemplazo de jugadores al cambiar entre mapas. El inicio depende del botón del Host, no del callback automático de todos listos. |
| `Assets/Scripts/Networking/RepartoRoomPlayer.cs` | Extiende `NetworkRoomPlayer`; sincroniza `playerName` y acepta el comando de cambio de nombre, recortándolo a 24 caracteres. |
| `Assets/Scripts/Networking/RepartoNetworkCourier.cs` | Activa control/cámara solo para el jugador local; envía comandos de interactuar y soltar al gestor del servidor. |

### Persistencia

| Ruta | Qué hace |
|---|---|
| `Assets/Scripts/Persistence/PersistenceBootstrap.cs` | Crea automáticamente `FirebasePersistence` antes de cargar la escena, lo conserva con `DontDestroyOnLoad`, carga perfil y muestra estado/récords/reintento. No requiere arrastrar un prefab Firebase a cada escena. |
| `Assets/Scripts/Persistence/FirebasePersistenceService.cs` | Inicializa SDK, Auth anónimo y Firestore; carga perfil y guarda resultados/estadísticas mediante transacción. Contiene el modelo `PlayerProfile` y `CurrentScoringVersion = 2`. |
| `Assets/Scripts/Persistence/RoundResultsCoordinator.cs` | Escucha `RoundCompleted`, conserva resultados pendientes en disco y los reenvía para la sesión/UID correspondiente. Se conecta a cambios de escena y coordina actualización del perfil. |
| `Assets/Scripts/Persistence/RoundSnapshot.cs` | DTO del resultado: identificadores, puntos, entregas, tiempos, equipo y fecha. Permite serialización JSON local. |

### Herramientas de construcción y pruebas

Estos scripts se ejecutan en el Editor. **Los constructores pueden recrear objetos o escenas:** no ejecutarlos solo para abrir/visualizar el juego.

| Ruta | Responsabilidad / acceso |
|---|---|
| `Assets/Editor/BuildPlayableCharactersSetup.cs` | Construye personajes, Animator, zona de spawn y cámara. `Tools/Characters/Build Playable Characters, Spawn Zone & Camera`. |
| `Assets/Editor/BuildMenuLobbyScene.cs` | Construye el menú y sus controles. `Tools/UI/Build Menu & Mirror Lobby Scene`. |
| `Assets/Editor/BuildBarrioExpansion.cs` | Amplía calles, viviendas, utilería y destinos del Barrio; limpia los grupos de ampliación anteriores que administra. `Tools/Barrio/Expand Barrio Neighborhood`. |
| `Assets/Editor/BuildBarrioPopulation.cs` | Crea población CityPeople y vehículos/animaciones asociados. `Tools/Barrio/Build City People population`. |
| `Assets/Editor/BuildZonaIndustrialScene.cs` | Construye la escena industrial base, spawns, gestor y siete muelles originales; llama a pases de acabado. `Tools/Zona Industrial/Construir escena`. **No reproduce la ampliación posterior a 12 destinos.** |
| `Assets/Editor/PolishZonaIndustrialScene.cs` | Añade señalización, marcas, utilería y detalles mediante grupos `DetailPass`. `Tools/Zona Industrial/Mejorar escena existente`. |
| `Assets/Editor/IndustrializeZonaIndustrialScene.cs` | Aplica materiales industriales, silos, grúa, muelles y detalles en `IndustrialPass`. `Tools/Zona Industrial/Aplicar estética industrial`. |
| `Assets/Editor/AddZonaIndustrialSky.cs` | Material `ZI_AtmosphereSky.mat` y ambiente/cielo industrial. `Tools/Zona Industrial/Agregar cielo`. |
| `Assets/Editor/ConfigureMirrorMultiplayer.cs` | Configura sala, transporte, prefabs jugables y NetworkIdentity en escenas. Menús `Tools/Multiplayer/Configure Mirror in All Game Scenes` y `Repair Courier Prefabs`. |
| `Assets/Editor/MirrorAutoDefine.cs` | Detecta el ensamblado Mirror y añade/quita `MIRROR_PRESENT` en el destino seleccionado. |
| `Assets/Editor/Tests/DeliveryScoringTests.cs` | Pruebas de tiempo objetivo, bono, récords/perfil y serialización de RoundSnapshot. |
| `Assets/ScriptTemplates/Editor/MoveToAssetsFolder.cs` | Utilidad auxiliar que busca y mueve la carpeta de plantillas a `Assets/ScriptTemplates`; no pertenece a las reglas del juego. |

Los scripts restantes dentro de Mirror, Firebase, paquetes de arte, TutorialInfo y SDK son código del proveedor o ejemplos. El anexo ofrece sus rutas para localizarlos; no deben confundirse con estos scripts propios de jugabilidad.

## 5. Configuración de Mirror

### Dónde está configurado

- Paquete importado: `Assets/Mirror/`.
- Script de configuración: `Assets/Editor/ConfigureMirrorMultiplayer.cs`.
- Objeto guardado: `Assets/Scenes/MenuLobby.unity` → `MirrorNetworkManager`.
- Componentes: `RepartoNetworkManager` y `kcp2k.KcpTransport`.
- Símbolo propio de compilación: `MIRROR_PRESENT`, presente en Standalone dentro de `ProjectSettings/ProjectSettings.asset`; lo mantiene `MirrorAutoDefine`.

| Ajuste guardado | Valor |
|---|---|
| Transporte | KCP, UDP; no Telepathy en la escena actual |
| Puerto inicial | 7777 |
| Dirección inicial | localhost |
| Máximo de conexiones | 4 |
| Mínimo de jugadores | 1 |
| Frecuencia de envío del manager | 60 |
| `offlineScene` / `RoomScene` | `Assets/Scenes/MenuLobby.unity` |
| `GameplayScene` inicial | `Assets/Scenes/Barrio.unity` |
| `onlineScene` | Vacía |
| `dontDestroyOnLoad` / `runInBackground` / `autoCreatePlayer` | Activados |
| `showRoomGUI` | Desactivado; se utiliza la interfaz propia |
| `roomPlayerPrefab` | `Assets/Prefabs/Networking/RepartoRoomPlayer.prefab` |
| `playerPrefab` | Courier_Luna |
| `courierPrefabs` | Luna, Mateo, Sara, Bruno, en ese orden |

En la escena inspeccionada `spawnPrefabs` contiene Mateo, Sara y Bruno; Luna está como `playerPrefab`. El constructor configura la lista de una forma ligeramente distinta (añade los cuatro). Para mantenimiento, distinguir el resultado guardado de las instrucciones del constructor.

La UI puede reemplazar IP/puerto y máximo de conexiones al iniciar la sala. `MirrorLobbyAdapter` usa `PortTransport.Port`, permite como máximo cuatro plazas y exige que todos los participantes estén listos. Un Host solo puede iniciar con su propio estado Listo aunque el máximo de plazas sea cuatro.

### Qué sincroniza

| Elemento | Mecanismo |
|---|---|
| Participante del lobby | NetworkIdentity + RepartoRoomPlayer; nombre SyncVar y estado Listo de NetworkRoomPlayer. |
| Avatar | NetworkIdentity, RepartoNetworkCourier y componentes del controlador/interactor. |
| Transform del avatar | NetworkTransformReliable, dirección ClientToServer. |
| Animación | NetworkAnimator con autoridad del cliente y dirección ClientToServer. |
| Ronda, puntos y entregas | DeliveryOrderManager como NetworkBehaviour, en el `Gameplay` con NetworkIdentity. Usa SyncVar para tiempo final, ID de partida, puntos, entregas y métricas. |
| Pedidos | SyncList de NetworkOrderSnapshot; clientes reconstruyen los visuales de cajas y sus estados. |
| Recoger/soltar | Commands del RepartoNetworkCourier; el servidor ejecuta la interacción. |

El movimiento tiene autoridad del cliente; las interacciones y el resultado de la ronda se resuelven en el servidor/Host. Esto no constituye por sí solo una validación antitrampas completa ni vincula la autenticación de Mirror con el UID de Firebase.

### Cómo probar el flujo correcto

1. Abrir `MenuLobby`, iniciar Play, crear Host y marcar Listo.
2. Para varios jugadores, abrir otra instancia/build, indicar IP del Host y puerto 7777, unirse y marcar Listo.
3. El Host elige Barrio o ZonaIndustrial e inicia. La asignación de avatar en red usa el índice del slot.
4. Probar recogida, entrega y paquete pesado con dos jugadores. Al terminar Barrio, el Host cambia de escena para todos.

`localhost` solo señala el mismo equipo; para otro equipo se necesita su IP accesible. La interfaz implementa conexión por IP/puerto, no una lista pública de salas ni matchmaking. Pulsar Play directamente en un mapa no reproduce necesariamente la inicialización de objetos de escena de Mirror; para validar red y guardado, iniciar desde el menú.

## 6. Firebase y datos guardados

### Configuración real

| Ubicación | Papel |
|---|---|
| `Assets/google-services.json` | Configuración del proyecto Firebase. |
| `Assets/StreamingAssets/google-services-desktop.json` | Configuración para escritorio; corresponde al mismo proyecto. |
| Project ID leído en ambos | `reparto-a-contrarreloj` |
| `Assets/Firebase/Plugins/` | SDK App/Auth/Firestore y bibliotecas de escritorio. |
| `Assets/Scripts/Persistence/FirebasePersistenceService.cs` | Obtiene FirebaseAuth.DefaultInstance y FirebaseFirestore.DefaultInstance. |
| Firebase Console del proyecto | Proveedores de Authentication, reglas de Firestore, índices y documentos reales. No se verificaron desde esta revisión local. |

La implementación usa **Cloud Firestore**, no Firebase Realtime Database. No hay una URL de base de datos codificada en DeliveryOrderManager. Tampoco se usa actualmente una Cloud Function propia para guardar la ronda: la transacción se realiza desde el SDK de Unity. La carpeta raíz `functions/` no contiene implementación encontrada.

`InitializeAsync` comprueba dependencias, obtiene Auth y Firestore y llama a `SignInAnonymouslyAsync` únicamente si no hay usuario actual. El UID identifica el perfil; el apodo del lobby es `displayName`, no la clave de la cuenta.

### Estructura de Firestore que escribe el código

```text
players                         colección
└── {uid}                       documento del jugador
    └── matchResults            subcolección
        └── {matchId}           documento de resultado por ronda
```

**Documento `players/{uid}`:**

| Campo | Contenido |
|---|---|
| `displayName` | Nombre visible del jugador. |
| `createdAt` | Timestamp del servidor al crear el perfil. |
| `updatedAt` | Timestamp del servidor de la última escritura de perfil. |
| `matchesPlayed` | Número de rondas guardadas; una ronda por mapa, no necesariamente una sesión completa con ambos mapas. |
| `deliveriesTotal` | Acumulado de entregas de resultados guardados. |
| `timeBonusTotal` | Acumulado de puntos de bono por rapidez. |
| `bestScoreBarrio` / `bestScoreZonaIndustrial` | Mayor puntuación por escenario. |
| `fastestDeliveryBarrioSeconds` / `fastestDeliveryZonaIndustrialSeconds` | Menor tiempo positivo de una entrega por escenario. |
| `bestAvgTimeBarrioSeconds` / `bestAvgTimeZonaIndustrialSeconds` | Menor promedio positivo de tiempos de entrega por escenario. |

**Documento `players/{uid}/matchResults/{matchId}`:**

| Campo | Contenido |
|---|---|
| `sceneId` | Barrio o ZonaIndustrial. |
| `score` | Puntos totales. |
| `baseScore` | Puntos base acumulados. |
| `timeBonusScore` | Bono por rapidez acumulado. |
| `deliveries` | Número de entregas completadas. |
| `averageDeliverySeconds` | Promedio del tiempo de las entregas completadas. |
| `fastestDeliverySeconds` | Tiempo de la entrega más rápida. |
| `teamSize` | Tamaño del equipo registrado por el gestor. |
| `scoringVersion` | 2 en esta versión del servicio. |
| `finishedAt` | Timestamp del servidor al guardar. No utiliza directamente la cadena local de RoundSnapshot como timestamp de Firestore. |
| `status` | `completed`. |

`matchId` es el ID del documento y no se escribe además como campo en `matchData`. Los tiempos del perfil y resultado se redondean a dos decimales. Cero significa que aún no hay marca válida para los récords de tiempo. Las rondas sin entregas no sustituyen esos récords por cero.

Los puntos y entregas son **del equipo**, según el DeliveryOrderManager. Cada cliente que capture y sincronice el resultado lo guarda bajo su propio UID; no existe en este código una clasificación de puntos individuales por repartidor. No se guardan posiciones, movimientos, inventario en curso, todos los pedidos individuales, recorridos, personaje seleccionado ni una partida reanudable.

### Cuándo guarda y cómo evita duplicados

1. El gestor crea un `matchId` por ronda y, al terminar, emite `RoundCompleted` con `RoundSnapshot`.
2. RoundResultsCoordinator guarda primero un pendiente local y solicita envío cuando Firebase está listo.
3. FirebasePersistenceService lee resultado y perfil en una transacción.
4. Si ya existe ese `matchId`, no vuelve a incrementar contadores; compara score, deliveries, teamSize y sceneId y rechaza discrepancias en esos campos.
5. Si no existe, actualiza el perfil y crea el resultado en la misma transacción. La comprobación de un resultado repetido no compara todos los campos nuevos de métricas.

**Cola local:** `Application.persistentDataPath/pending-rounds.json`. Con los Player Settings actuales (`DefaultCompany` / `Proyecto_U2`), en Windows normalmente corresponde a `%USERPROFILE%/AppData/LocalLow/DefaultCompany/Proyecto_U2/pending-rounds.json`. Confirmar el valor efectivo de `Application.persistentDataPath` si se cambia la plataforma o identidad del producto.

La cola conserva UID, identificador de ejecución, nombre y snapshot. Los pendientes ligados a otra sesión esperan el UID original; no se reasignan indiscriminadamente. Se reintenta al cargar la sesión, al producirse un resultado y mediante el botón de reintento. No hay un temporizador de reintentos periódico implementado.

**Preferencias locales:** `Reparto.PlayerName`, preferencias de dirección/puerto del menú y `Reparto.SelectedCourierId` se guardan con PlayerPrefs. No equivalen al perfil de Firestore.

Las reglas desplegadas de Firestore determinan si estas escrituras están permitidas; no se encontró un archivo local `.rules` que permita afirmar cuáles están publicadas. Esta documentación describe el esquema que intenta escribir el código, no una auditoría de documentos remotos.

## 7. Modificar tiempo, velocidad y puntuación

### Regla para editar valores

Modificar los **campos del Inspector del componente de escena/prefab correspondiente**. Cambiar `= 600f` o `= 3.6f` en un script modifica el valor inicial para nuevas instancias, pero no necesariamente reemplaza el valor ya serializado en escenas y prefabs existentes. Guardar la escena o aplicar el cambio al prefab fuera de Play Mode.

### Ronda y pedidos

Seleccionar `Barrio/Gameplay` o `ZonaIndustrial/Gameplay` → componente **Delivery Order Manager**. Los dos mapas tienen ahora estos valores guardados:

| Campo C# | Inspector / efecto | Valor |
|---|---|---|
| `roundSeconds` | Round Seconds: duración total de la ronda | 600 s = 10 min |
| `interactionRadius` | Interaction Radius: distancia de recogida/interacción | 2,7 m |
| `simultaneousOrders` | Simultaneous Orders: cantidad inicial de pedidos, que se repone al entregar | 3 |
| `packageDepot` | Origen de pedidos livianos | Ver referencias por escena abajo |
| `loadingBay` | Origen de pedidos pesados | Ver referencias por escena abajo |
| `activePackages` | Padre de las cajas instanciadas | Gameplay/ActivePackages |
| `lightVisual` / `heavyVisual` | Modelos instanciados de cajas | ShippedParcel / Box 5 |

En Barrio, `packageDepot` y `loadingBay` apuntan al mismo `Barrio/Gameplay/PackageSpawnPoint`. En ZonaIndustrial apuntan a `ZonaIndustrial/Gameplay/PackageDepot/PackageSpawnPoint_01` y `PackageSpawnPoint_Heavy`, respectivamente.

La secuencia de destinos se ordena por ID y rota con `(nextId - 1) % points.Count`; no es una elección aleatoria. Para agregar un destino: duplicar uno, asignar un ID único positivo, mantener un collider trigger válido en `dropOffTrigger`, actualizar cartel y posición, y verificar acceso. No hace falta ampliar un array manual en el gestor.

En `Barrio/Gameplay` → **Scenario Auto Advance**, `nextSceneName = ZonaIndustrial` y `transitionDelaySeconds = 7`. No hay ese componente en el Gameplay industrial inspeccionado.

### Velocidad y movimiento de los personajes

Abrir cada `Assets/Characters/Prefabs/Courier_*.prefab` → **Courier Character Controller**. Los cuatro guardan los mismos valores:

| Campo | Valor | Efecto |
|---|---|---|
| `walkSpeed` | 3,6 | Velocidad base de movimiento. |
| `sprintSpeed` | 6,2 | Velocidad de sprint. |
| `rotationSmoothTime` | 0,08 | Suavizado de giro. |
| `speedChangeRate` | 11 | Rapidez de transición de velocidad. |
| `jumpHeight` | 1,15 | Altura de salto. |
| `gravity` | -22 | Aceleración vertical. |

Para mantener equilibrio entre repartidores, aplicar el mismo ajuste a los cuatro prefabs. El perfil `PlayableCharacterProfile` cambia identidad/colores, no velocidad. `BuildPlayableCharactersSetup.cs` es el lugar a revisar si además se quiere conservar esos valores al reconstruir prefabs con la herramienta.

Para cámara: `CourierThirdPersonCamera` del mapa controla distancia, sensibilidad, FOV, zoom y límites. Para peatones: `CityPeopleSidewalkWalker.speed`/waypoints en cada instancia. Para tráfico: `BarrioTrafficVehicle.cruiseSpeed`, aceleración, frenado y waypoints. Estos valores son independientes de la velocidad del jugador.

### Métricas del sistema de puntos

En el mismo **Delivery Order Manager**, desplegar **Scoring Config**. La lógica está en `Assets/Scripts/Gameplay/DeliveryScoringCalculator.cs`; la configuración está embebida en cada componente de escena, no en un ScriptableObject separado.

| Campo | Ambos mapas | Significado |
|---|---|---|
| `lightBasePoints` | 100 | Base por liviano. |
| `heavyBasePoints` | 200 | Base por pesado. |
| `maxBonusMultiplier` | 1 | Bono máximo igual al 100% de la base. |
| `fullBonusWindowRatio` | 0,15 | Primer 15% del tiempo objetivo mantiene bono completo. |
| `lightBaseGraceSeconds` | 25 | Término fijo del tiempo objetivo liviano. |
| `lightSecondsPerMeter` | 0,75 | Tiempo adicional por metro horizontal. |
| `lightMinTargetSeconds` / `lightMaxTargetSeconds` | 35 / 150 | Límites del objetivo liviano. |
| `heavyBaseGraceSeconds` | 38 | Término fijo del objetivo pesado. |
| `heavySecondsPerMeter` | 0,95 | Tiempo adicional por metro horizontal. |
| `heavyMinTargetSeconds` / `heavyMaxTargetSeconds` | 50 / 175 | Límites del objetivo pesado. |

Para los valores actuales:

```text
Objetivo liviano T = clamp(25 + distancia_horizontal × 0,75, 35, 150)
Objetivo pesado  T = clamp(38 + distancia_horizontal × 0,95, 50, 175)
t = tiempo actual - spawnedAt del pedido
ratio = clamp01((T - t) / (T × (1 - 0,15)))
bono = RoundToInt(base × 1 × ratio), si t < T; de lo contrario 0
puntos de la entrega = base + bono
```

La distancia es la recta horizontal entre origen de la caja y destino, no la longitud del recorrido por calles. El tiempo empieza **cuando se genera el pedido**, no al recogerlo: esperar en el depósito también consume ventana de bono. Llegar después del objetivo conserva la base mientras la ronda siga activa; al agotarse la ronda los pendientes se marcan fallidos.

Ejemplo liviano a 40 m: objetivo = 55 s; hasta 8,25 s conserva 100 de bono y entrega 200 puntos. A los 55 s o más entrega solo 100. El pesado puede sumar hasta 400 con la configuración actual.

Para cambiar reglas no expuestas: la separación máxima de la pareja pesada (`> 4f`) está en `DeliveryOrderManager.Update`; ambos deben estar dentro del destino. La tolerancia de entrega está en `DeliveryPoint.Contains` (0,45 m horizontal y 2,5 m respecto al centro vertical). Cambiar porcentajes, distancias o bases no requiere modificar Firebase; si cambia el significado de las métricas, revisar `CurrentScoringVersion` y la comparabilidad de los récords existentes.

## 8. Hierarchy de las tres escenas

### MenuLobby — `Assets/Scenes/MenuLobby.unity`

```text
Main Camera
EventSystem
NetworkLobbyBridge [MirrorLobbyAdapter]
MenuCanvas [Canvas, CanvasScaler, GraphicRaycaster, MenuLobbyUIController]
├── Background_Hero
├── Background_ContrastOverlay
├── Panel_MainMenu
├── Panel_Connection       inicialmente inactivo
├── Panel_LobbyRoom        inicialmente inactivo
└── Modal_Controls         inicialmente inactivo
MirrorNetworkManager [RepartoNetworkManager, KcpTransport]
```

- **Main Camera:** cámara de la escena del menú.
- **EventSystem:** entrada y navegación de UI mediante InputSystemUIInputModule.
- **NetworkLobbyBridge:** separa los botones y paneles del funcionamiento de Mirror.
- **MenuCanvas:** agrupa imagen de fondo y paneles. MainMenu ofrece jugar/controles/salir; Connection recoge nombre/IP/puerto y crear/unirse; LobbyRoom muestra plazas, selección de mapa, Listo e iniciar; Modal_Controls muestra ayuda.
- **MirrorNetworkManager:** persiste entre escenas y crea participantes/avatares de red. No se necesita copiar otro manager a cada mapa.

Los controles, tarjetas y elementos decorativos están anidados en `MainHeroCard`, `ConnectionCard`, `LobbyDispatchCard` y `ControlsCard`, con objetos de borde intermedios. El campo de código `btnMapIndustrialLocked` conserva ese nombre, pero el adaptador sí admite seleccionar ZonaIndustrial; no deducir el estado funcional por el nombre histórico del campo.

### Barrio — `Assets/Scenes/Barrio.unity`

```text
Barrio
├── Environment
│   └── Expansion_Environment
├── Buildings
│   └── Expansion_Houses
├── Props
│   └── Expansion_Props
├── Gameplay [DeliveryOrderManager, ScenarioAutoAdvance, NetworkIdentity]
│   ├── DeliveryPoints
│   ├── VehicleSpawn
│   ├── PlayerSpawnPoints
│   ├── PackageDepot
│   ├── PackageSpawnPoint
│   ├── ActivePackages
│   └── CourierSpawnZone [PlayableCharacterSpawnZone]
├── Lighting
└── UI
    └── BarrioCamera [CourierThirdPersonCamera]
Peatones_CityPeople
├── Peatones_CircuitoExterior
├── Peatones_ManzanasNorte
├── Peatones_ManzanasSur
├── Peatones_ManzanaCentral
├── Peatones_CrucesPeatonales
└── Vecinos_Ambientales
```

- **Environment:** terreno, calles, aceras, cruces y expansión del trazado. El nombre `Ground_80x60` de la pieza original no describe necesariamente el tamaño de toda la ampliación.
- **Buildings:** edificios y casas; Expansion_Houses contiene elementos añadidos por la herramienta de ampliación.
- **Props:** utilería urbana, vehículos y detalles. Los vehículos con script de tráfico siguen waypoints; un coche meramente decorativo no tiene esa función.
- **Gameplay:** reglas y referencias jugables. DeliveryPoints contiene destinos base y ampliados; el gestor detecta recursivamente los `DeliveryPoint` activos. `CourierSpawnZone` es la referencia efectiva para los cuatro avatares; no confundirla con grupos históricos de marcadores de spawn.
- **Lighting:** iluminación del escenario.
- **UI/BarrioCamera:** aunque esté bajo UI, es la cámara 3D que sigue al jugador. El HUD de pedidos/puntos lo dibuja DeliveryOrderManager con `OnGUI`, no un Canvas completo situado bajo UI.
- **Peatones_CityPeople:** raíz separada con recorridos exteriores, manzanas, cruces y vecinos. Los NPCs son distintos de los cuatro repartidores jugables.

Hay **15 puntos de entrega, IDs 1–15**. El anexo muestra nombres y coordenadas de todos. El quinto se llama `Entrega_05_Gasolinera_Opcional`; ese nombre no lo excluye de la rotación del gestor si está activo y tiene trigger válido.

### ZonaIndustrial — `Assets/Scenes/ZonaIndustrial.unity`

```text
ZonaIndustrial
├── Environment
│   ├── GroundAndRoads
│   ├── FencesAndSigns
│   ├── LightingAndSky
│   │   ├── Sun_Directional
│   │   └── SkyPass
│   └── BackgroundProps
│       ├── DetailPass
│       ├── IndustrialPass
│       └── Expansion_Logistica
├── Buildings
│   ├── CentralDepot
│   ├── AssemblyWarehouse
│   ├── ContainerYard
│   ├── Workshop
│   └── Offices
├── Gameplay [DeliveryOrderManager, NetworkIdentity]
│   ├── CourierSpawnZone [PlayableCharacterSpawnZone]
│   ├── PackageDepot
│   │   ├── PackageSpawnPoint_01
│   │   └── PackageSpawnPoint_Heavy
│   ├── DeliveryPoints
│   │   └── ZI_Entrega_01 … ZI_Entrega_12
│   └── ActivePackages
├── NPCs
│   ├── Worker_Office
│   └── Worker_West
├── Cameras
│   └── IndustrialCamera [CourierThirdPersonCamera]
└── UI
```

- **GroundAndRoads:** terreno 160 × 130, patio, anillo, conexiones, franjas peatonales y marcas. Los nombres de calles identifican anchuras originales de 6/8 m.
- **FencesAndSigns:** perímetro y orientación mediante carteles.
- **LightingAndSky:** sol y acabado de cielo. `RenderSettings.skybox` es también una propiedad de escena, no necesariamente un objeto físico.
- **BackgroundProps:** vehículos estacionados, portón y utilería. `DetailPass` e `IndustrialPass` son grupos de objetos generados, no scripts de ejecución.
- **Expansion_Logistica:** 45 conjuntos de objetos añadidos en la última ampliación: carga ensacada, estanterías, contenedores, generadores y transpaletas. Están guardados en la escena.
- **Buildings:** depósito, nave de ensamblaje, patio de contenedores, taller y oficinas. Cada grupo reúne estructura, muelle y detalles visuales del sector.
- **Gameplay:** spawns, dos orígenes de paquetes, gestor y destinos. No tiene ScenarioAutoAdvance en el estado inspeccionado.
- **NPCs:** dos trabajadores con animación/recorrido; no cuentan como jugadores de red.
- **Cameras:** cámara de seguimiento industrial. **UI:** agrupación de escena; el HUD jugable se genera mediante código.

Hay **12 puntos, IDs 101–112**. Los cinco últimos corresponden a Clasificación Norte (108), Despacho Sur (109), Almacén Oeste (110), Repuestos (111) y Suministros (112).

Cada destino industrial contiene `DropOff_Trigger`, `DeliveryArea`, `SignPost`, `SignBoard` y texto. La placa amarilla es visual; la aceptación depende de `DeliveryPoint` y su collider. Cambiar solo el cartel no cambia el ID del destino.

### Objetos que aparecen durante la ejecución

`FirebasePersistence` se crea automáticamente y persiste; Mirror crea los participantes de sala y reemplaza estos por avatares al jugar; `ActivePackages` recibe cajas de pedidos; el gestor crea `ActiveDeliveryBeacon`, y cada caja recibe su `PackageBeacon`. No esperar encontrar todos esos objetos en el archivo de escena antes de iniciar una partida.

## 9. Mantenimiento y comprobaciones

### Dónde realizar cambios habituales

| Necesidad | Lugar principal |
|---|---|
| Cambiar duración o presión de pedidos | Gameplay → DeliveryOrderManager, en cada mapa |
| Cambiar velocidad del jugador | Los cuatro Courier prefabs → CourierCharacterController |
| Cambiar fórmula/bonos | Scoring Config de escena y DeliveryScoringCalculator.cs |
| Cambiar tiempo antes de pasar al segundo mapa | Barrio/Gameplay → ScenarioAutoAdvance |
| Mover aparición de personajes | Spawn slots referenciados por CourierSpawnZone |
| Cambiar destinos | DeliveryPoints: Transform, ID y collider asignado |
| Cambiar modelo de caja | DeliveryOrderManager.lightVisual/heavyVisual |
| Cambiar dirección/puerto de conexión | UI de conexión; valor inicial en MirrorNetworkManager/KcpTransport y LobbyConnectionSettings |
| Cambiar lo persistido | RoundSnapshot + emisión en DeliveryOrderManager + FirebasePersistenceService + normalización del coordinador |
| Cambiar el proyecto Firebase | Archivos de configuración correspondientes al nuevo registro y comprobación de consola; no DeliveryOrderManager |
| Cambiar menú | MenuCanvas y MenuLobbyUIController; sprites en Assets/UI/Sprites |
| Cambiar objetos industriales nuevos | ZonaIndustrial/Environment/BackgroundProps/Expansion_Logistica |

### Límites de los generadores y de las guías anteriores

La escena guardada es la fuente del estado actual. `BuildZonaIndustrialScene` crea siete muelles y no contiene todavía la ampliación manual/MCP a doce: reconstruirla desde cero perdería esa ampliación. Para regenerar el mismo resultado, incorporar previamente los nuevos objetos/destinos al constructor o conservar la escena actual. Existe una copia previa a la ampliación en `Captures/Scene2Backup/ZonaIndustrial.before.unity`.

`FIREBASE_CONFIGURACION_UNITY.md` y `FIREBASE_BASE_DATOS_NOSQL.md` contienen propuestas o inventarios históricos mezclados con actualizaciones; no interpretar las secciones de API HTTPS/Cloud Functions como una implementación actual. `DIFICULTAD_ESCENARIOS.md` es anterior a la ampliación industrial del 15 de diciembre. Este documento usa los scripts y escenas actuales para los valores y cantidades.

### Verificación tras cambios

- Comprobar consola y referencias de escena/prefab.
- Iniciar desde MenuLobby; probar Host y cliente, selección de mapa y movimiento de avatares.
- Entregar un liviano y un pesado; comprobar destino, coordinación, puntos base y bono.
- Terminar una ronda, revisar transición de Barrio y resultado/estado de sincronización. Una prueba real de guardado escribe una ronda en la base configurada.
- Confirmar en Firestore el documento del UID y su subcolección; verificar que reenviar el mismo matchId no duplique acumulados.
- Para cambios de puntuación, ejecutar las pruebas EditMode de `Assets/Editor/Tests/DeliveryScoringTests.cs` en Test Runner.

La ampliación industrial se revisó con comprobaciones geométricas de acceso y triggers, y la escena no mostró scripts ausentes ni prefabs rotos. Eso no sustituye una prueba multijugador completa de los cinco destinos nuevos. Esta tarea documental no realizó escrituras en Firestore ni cambió reglas del juego.

## 10. Anexos de inventario

Los siguientes anexos se generaron a partir de los archivos y escenas guardadas en la fecha de revisión. Sirven para buscar por nombre con Ctrl+F. Son una fotografía del proyecto: actualizar al añadir/mover recursos.

### A. Resumen cuantitativo de Assets

| Carpeta | Prefabs disponibles | Scripts C# | Recursos referenciados por las tres escenas |
|---|---:|---:|---:|
| `Assets/_Recovery/` | 0 | 0 | 0 |
| `Assets/Brick Project Studio/` | 325 | 19 | 0 |
| `Assets/Characters/` | 4 | 0 | 19 |
| `Assets/DenysAlmaral/` | 32 | 4 | 99 |
| `Assets/Editor/` | 0 | 11 | 0 |
| `Assets/Editor Default Resources/` | 0 | 0 | 0 |
| `Assets/ExternalDependencyManager/` | 0 | 0 | 0 |
| `Assets/Firebase/` | 0 | 12 | 0 |
| `Assets/FreeForkLift/` | 6 | 5 | 9 |
| `Assets/Game Assets/` | 7 | 0 | 4 |
| `Assets/HardArtcore/` | 0 | 0 | 0 |
| `Assets/LowpolyBakersHouse/` | 2 | 0 | 8 |
| `Assets/Materials/` | 0 | 0 | 48 |
| `Assets/Mirror/` | 115 | 564 | 5 |
| `Assets/Plugins/` | 0 | 0 | 0 |
| `Assets/Prefabs/` | 7 | 0 | 5 |
| `Assets/RPG_FPS_game_assets_industrial/` | 134 | 0 | 44 |
| `Assets/Scenes/` | 0 | 0 | 3 |
| `Assets/SciFi Warehouse Kit/` | 98 | 5 | 0 |
| `Assets/Screenshots/` | 0 | 0 | 0 |
| `Assets/Scripts/` | 0 | 24 | 16 |
| `Assets/ScriptTemplates/` | 0 | 1 | 0 |
| `Assets/Settings/` | 0 | 0 | 0 |
| `Assets/Simple Vehicle Pack/` | 17 | 0 | 16 |
| `Assets/SimpleNaturePack/` | 24 | 0 | 16 |
| `Assets/StreamingAssets/` | 0 | 0 | 0 |
| `Assets/Synty/` | 7 | 6 | 0 |
| `Assets/TextMesh Pro/` | 0 | 0 | 4 |
| `Assets/Toon Gas Station/` | 47 | 0 | 43 |
| `Assets/TutorialInfo/` | 0 | 2 | 0 |
| `Assets/UI/` | 0 | 0 | 8 |
| `Assets/WarehousePack/` | 15 | 0 | 34 |

La columna de referencias procede de AssetDatabase.GetDependencies recursivo sobre MenuLobby, Barrio y ZonaIndustrial. No cuenta todos los usos por código, herramientas del Editor ni copias de objetos con prefab desempaquetado. Un cero no autoriza a borrar una carpeta. Las DLL no se cuentan como scripts C#.

### B. Jerarquías inspeccionadas y destinos

Árboles extraídos del Editor hasta tres niveles bajo cada raíz. Los puntos suspensivos indican descendientes no desplegados; no se omiten los grupos principales. Entre corchetes aparecen componentes, y se indica si un objeto tiene activeSelf desactivado.

<details>
<summary>MenuLobby: jerarquía y listado de entregas</summary>

```text
Main Camera [Camera, AudioListener, UniversalAdditionalCameraData]
EventSystem [EventSystem, InputSystemUIInputModule]
NetworkLobbyBridge [MirrorLobbyAdapter]
MenuCanvas [Canvas, CanvasScaler, GraphicRaycaster, MenuLobbyUIController]
  Background_Hero [CanvasRenderer, Image]
  Background_ContrastOverlay [CanvasRenderer, Image]
  Panel_MainMenu
    MainHeroCard_Border [CanvasRenderer, Image]
      MainHeroCard [CanvasRenderer, Image]
        … 8 hijos
  Panel_Connection [inactivo]
    BackdropDim [CanvasRenderer, Image]
    ConnectionCard_Border [CanvasRenderer, Image]
      ConnectionCard [CanvasRenderer, Image]
        … 10 hijos
  Panel_LobbyRoom [inactivo]
    BackdropDim [CanvasRenderer, Image]
    LobbyDispatchCard_Border [CanvasRenderer, Image]
      LobbyDispatchCard [CanvasRenderer, Image]
        … 12 hijos
  Modal_Controls [inactivo]
    ModalBackdrop [CanvasRenderer, Image]
    ControlsCard_Border [CanvasRenderer, Image]
      ControlsCard [CanvasRenderer, Image]
        … 5 hijos
MirrorNetworkManager [RepartoNetworkManager, KcpTransport]
```

Puntos de entrega: 0

</details>

<details>
<summary>Barrio: jerarquía y listado de entregas</summary>

```text
Barrio
  Environment
    Ground_80x60 [MeshFilter, BoxCollider, MeshRenderer]
    Road_North [MeshFilter, BoxCollider, MeshRenderer]
    Road_South [MeshFilter, BoxCollider, MeshRenderer]
    Road_West [MeshFilter, BoxCollider, MeshRenderer]
    Road_East [MeshFilter, BoxCollider, MeshRenderer]
    Sidewalk_NorthSouth_21 [MeshFilter, BoxCollider, MeshRenderer]
    Sidewalk_NorthSouth_11 [MeshFilter, BoxCollider, MeshRenderer]
    Sidewalk_NorthSouth_11 (1) [MeshFilter, BoxCollider, MeshRenderer]
    Sidewalk_NorthSouth_-11 [MeshFilter, BoxCollider, MeshRenderer]
    Sidewalk_NorthSouth_-21 [MeshFilter, BoxCollider, MeshRenderer]
    Sidewalk_EastWest_-30 [MeshFilter, BoxCollider, MeshRenderer]
    Sidewalk_EastWest_-20 [MeshFilter, BoxCollider, MeshRenderer]
    Sidewalk_EastWest_20 [MeshFilter, BoxCollider, MeshRenderer]
    Sidewalk_EastWest_30 [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_North [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_South [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_Cross [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_North [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_South [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_North [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_South [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_North [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_South [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_Cross [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_North [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_South [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_North [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_South [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_West [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_East [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_West [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_East [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_West [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_East [MeshFilter, BoxCollider, MeshRenderer]
    ShortcutAlley [MeshFilter, BoxCollider, MeshRenderer]
    ShortcutSidewalk_L [MeshFilter, BoxCollider, MeshRenderer]
    ShortcutSidewalk_R [MeshFilter, BoxCollider, MeshRenderer]
    Expansion_Environment
      Road_OuterNorth [MeshFilter, BoxCollider, MeshRenderer]
      Road_OuterSouth [MeshFilter, BoxCollider, MeshRenderer]
      Road_OuterWest [MeshFilter, BoxCollider, MeshRenderer]
      Road_OuterEast [MeshFilter, BoxCollider, MeshRenderer]
      Road_Connect_NW [MeshFilter, BoxCollider, MeshRenderer]
      Road_Connect_W [MeshFilter, BoxCollider, MeshRenderer]
      Road_Connect_SE [MeshFilter, BoxCollider, MeshRenderer]
      Road_Connect_E [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_OuterNorth_Top [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_OuterNorth_Bot_W [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_OuterNorth_Bot_E [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_OuterSouth_Bot [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_OuterSouth_Top_W [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_OuterSouth_Top_E [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_OuterWest_Outer [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_OuterWest_Inner_N [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_OuterWest_Inner_S [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_OuterEast_Outer [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_OuterEast_Inner_N [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_OuterEast_Inner_S [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_ConnNW_W [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_ConnNW_E [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_ConnW_N [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_ConnW_S [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_ConnSE_W [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_ConnSE_E_N [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_ConnSE_E_S [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_ConnE_N [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_ConnE_S [MeshFilter, BoxCollider, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      GardenPath_Casa_NorteExt_01 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_CasaPanadero_NorteExt_02 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_CasaPanadero_NorteExt_02 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_NorteExt_03 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_NorteExt_04 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_Casa_NorteExt_04 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_EdificioResidencial_Norte_05 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_NorteExt_06 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_Casa_NorteExt_06 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_CasaPanadero_NorteExt_07 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_NorteExt_08 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_Casa_NorteExt_08 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_CasaPanadero_ManzanaNO_01 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_ManzanaNO_02 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_Casa_ManzanaNO_02 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_ManzanaNO_03 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_ManzanaNO_04 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_Casa_ManzanaNO_04 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_NorteInt_01 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_NorteInt_02 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_Casa_NorteInt_02 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_CasaPanadero_NorteInt_03 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_NorteInt_04 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_Casa_NorteInt_04 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_OesteExt_01 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_CasaPanadero_OesteExt_02 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_CasaPanadero_OesteExt_02 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_EdificioResidencial_Oeste_03 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_OesteExt_04 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_Casa_OesteExt_04 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_CasaPanadero_OesteExt_05 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_OesteExt_06 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_Casa_OesteExt_06 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_ManzanaSO_01 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_CasaPanadero_ManzanaSO_02 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_CasaPanadero_ManzanaSO_02 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_ManzanaSO_03 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_ManzanaSO_04 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_Casa_ManzanaSO_04 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_CasaPanadero_ManzanaSO_05 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_ManzanaSO_06 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_Casa_ManzanaSO_06 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_SurInt_01 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_CasaPanadero_SurInt_02 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_CasaPanadero_SurInt_02 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_SurInt_03 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_SurExt_01 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_Casa_SurExt_01 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_CasaPanadero_SurExt_02 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_SurExt_03 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_Casa_SurExt_03 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_EdificioResidencial_Sur_04 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_SurExt_05 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_Casa_SurExt_05 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_SurExt_06 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_CasaPanadero_SurExt_07 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_CasaPanadero_SurExt_07 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_ManzanaSE_01 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_ManzanaSE_02 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_Casa_ManzanaSE_02 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_EsteInt_01 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_CasaPanadero_EsteInt_02 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_CasaPanadero_EsteInt_02 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_EsteInt_03 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_EsteExt_01 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_Casa_EsteExt_01 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_EdificioResidencial_Este_02 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_CasaPanadero_EsteExt_03 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_CasaPanadero_EsteExt_03 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_EsteExt_04 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_EsteExt_05 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_Casa_EsteExt_05 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_CasaPanadero_EsteExt_06 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_ManzanaCentro_01 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_Casa_ManzanaCentro_01 [MeshFilter, BoxCollider, MeshRenderer]
  Buildings
    Depot_Mensajeria
      Building [MeshFilter, BoxCollider, MeshRenderer]
      FlatRoof [MeshFilter, BoxCollider, MeshRenderer]
      WideLoadingDoor [MeshFilter, BoxCollider, MeshRenderer]
      DoorHeader [MeshFilter, BoxCollider, MeshRenderer]
      Sign [MeshFilter, BoxCollider, MeshRenderer]
      ServiceWindow [MeshFilter, BoxCollider, MeshRenderer]
    BakerHouse_Principal
      Baker_house [MeshFilter, MeshRenderer, MeshCollider]
    Casa_Barrio_01
      Walls [MeshFilter, BoxCollider, MeshRenderer]
      Roof_FrontSlope [MeshFilter, BoxCollider, MeshRenderer]
      Roof_BackSlope [MeshFilter, BoxCollider, MeshRenderer]
      Door [MeshFilter, BoxCollider, MeshRenderer]
      Window_L [MeshFilter, BoxCollider, MeshRenderer]
      Window_R [MeshFilter, BoxCollider, MeshRenderer]
    Casa_Barrio_02
      Walls [MeshFilter, BoxCollider, MeshRenderer]
      Roof_FrontSlope [MeshFilter, BoxCollider, MeshRenderer]
      Roof_BackSlope [MeshFilter, BoxCollider, MeshRenderer]
      Door [MeshFilter, BoxCollider, MeshRenderer]
      Window_L [MeshFilter, BoxCollider, MeshRenderer]
      Window_R [MeshFilter, BoxCollider, MeshRenderer]
    Casa_Barrio_03
      Walls [MeshFilter, BoxCollider, MeshRenderer]
      Roof_FrontSlope [MeshFilter, BoxCollider, MeshRenderer]
      Roof_BackSlope [MeshFilter, BoxCollider, MeshRenderer]
      Door [MeshFilter, BoxCollider, MeshRenderer]
      Window_L [MeshFilter, BoxCollider, MeshRenderer]
      Window_R [MeshFilter, BoxCollider, MeshRenderer]
    Edificio_Correo_Alterno
      Walls [MeshFilter, BoxCollider, MeshRenderer]
      Roof_FrontSlope [MeshFilter, BoxCollider, MeshRenderer]
      Roof_BackSlope [MeshFilter, BoxCollider, MeshRenderer]
      Door [MeshFilter, BoxCollider, MeshRenderer]
      Window_L [MeshFilter, BoxCollider, MeshRenderer]
      Window_R [MeshFilter, BoxCollider, MeshRenderer]
    GasStation_Referencia [MeshFilter, MeshRenderer, MeshCollider, Animator]
      Gas_Station_1A_D_Addon [MeshFilter, MeshRenderer]
      Gas_Station_1A_Rotating_Text [MeshFilter, MeshRenderer]
      Gas_Station_1A_Window_Lights [MeshFilter, MeshRenderer]
    Expansion_Houses
      Casa_NorteExt_01
        … 6 hijos
      CasaPanadero_NorteExt_02
        … 1 hijos
      Casa_NorteExt_03
        … 6 hijos
      Casa_NorteExt_04
        … 6 hijos
      EdificioResidencial_Norte_05 [MeshFilter, MeshRenderer, MeshCollider]
        … 1 hijos
      Casa_NorteExt_06
        … 6 hijos
      CasaPanadero_NorteExt_07
        … 1 hijos
      Casa_NorteExt_08
        … 6 hijos
      CasaPanadero_ManzanaNO_01
        … 1 hijos
      Barrel_CasaPanadero_ManzanaNO_01
        … 1 hijos
      Casa_ManzanaNO_02
        … 6 hijos
      Casa_ManzanaNO_03
        … 6 hijos
      Casa_ManzanaNO_04
        … 6 hijos
      Casa_NorteInt_01
        … 6 hijos
      Casa_NorteInt_02
        … 6 hijos
      CasaPanadero_NorteInt_03
        … 1 hijos
      Barrel_CasaPanadero_NorteInt_03
        … 1 hijos
      Casa_NorteInt_04
        … 6 hijos
      Casa_OesteExt_01
        … 6 hijos
      CasaPanadero_OesteExt_02
        … 1 hijos
      Barrel_CasaPanadero_OesteExt_02
        … 1 hijos
      EdificioResidencial_Oeste_03 [MeshFilter, MeshRenderer, MeshCollider]
        … 2 hijos
      Casa_OesteExt_04
        … 6 hijos
      CasaPanadero_OesteExt_05
        … 1 hijos
      Barrel_CasaPanadero_OesteExt_05
        … 1 hijos
      Casa_OesteExt_06
        … 6 hijos
      Casa_ManzanaSO_01
        … 6 hijos
      CasaPanadero_ManzanaSO_02
        … 1 hijos
      Barrel_CasaPanadero_ManzanaSO_02
        … 1 hijos
      Casa_ManzanaSO_03
        … 6 hijos
      Casa_ManzanaSO_04
        … 6 hijos
      CasaPanadero_ManzanaSO_05
        … 1 hijos
      Barrel_CasaPanadero_ManzanaSO_05
        … 1 hijos
      Casa_ManzanaSO_06
        … 6 hijos
      Casa_SurInt_01
        … 6 hijos
      CasaPanadero_SurInt_02
        … 1 hijos
      Barrel_CasaPanadero_SurInt_02
        … 1 hijos
      Casa_SurInt_03
        … 6 hijos
      Casa_SurExt_01
        … 6 hijos
      CasaPanadero_SurExt_02
        … 1 hijos
      Barrel_CasaPanadero_SurExt_02
        … 1 hijos
      Casa_SurExt_03
        … 6 hijos
      EdificioResidencial_Sur_04 [MeshFilter, MeshRenderer, MeshCollider]
        … 1 hijos
      Casa_SurExt_05
        … 6 hijos
      Casa_SurExt_06
        … 6 hijos
      CasaPanadero_SurExt_07
        … 1 hijos
      Casa_ManzanaSE_01
        … 6 hijos
      Casa_ManzanaSE_02
        … 6 hijos
      Casa_EsteInt_01
        … 6 hijos
      CasaPanadero_EsteInt_02
        … 1 hijos
      Barrel_CasaPanadero_EsteInt_02
        … 1 hijos
      Casa_EsteInt_03
        … 6 hijos
      Casa_EsteExt_01
        … 6 hijos
      EdificioResidencial_Este_02 [MeshFilter, MeshRenderer, MeshCollider]
        … 2 hijos
      CasaPanadero_EsteExt_03
        … 1 hijos
      Casa_EsteExt_04
        … 6 hijos
      Casa_EsteExt_05
        … 6 hijos
      CasaPanadero_EsteExt_06
        … 1 hijos
      Casa_ManzanaCentro_01
        … 6 hijos
  Props
    ParkedCars
      Auto_Estacionado_01
        … 5 hijos
      Auto_Estacionado_02
        … 5 hijos
      Auto_Estacionado_03
        … 5 hijos
      Car_4_Estacionado_A
        … 5 hijos
      Car_2_Estacionado_B
        … 5 hijos
    StreetLights
      StreetLight
        … 3 hijos
      StreetLight
        … 3 hijos
      StreetLight
        … 3 hijos
      StreetLight
        … 3 hijos
      StreetLight
        … 3 hijos
      StreetLight
        … 3 hijos
    Trees
      LowPolyTree
        … 4 hijos
      LowPolyTree
        … 4 hijos
      LowPolyTree
        … 4 hijos
      LowPolyTree
        … 4 hijos
      LowPolyTree
        … 4 hijos
      LowPolyTree
        … 4 hijos
      LowPolyTree
        … 4 hijos
    Obstacles
      Cone_Base [MeshFilter, BoxCollider, MeshRenderer]
      TrafficCone [MeshFilter, MeshRenderer]
      Cone_Base [MeshFilter, BoxCollider, MeshRenderer]
      TrafficCone [MeshFilter, MeshRenderer]
      Crate_Street [MeshFilter, BoxCollider, MeshRenderer]
    Mailbox_North [MeshFilter, BoxCollider, MeshRenderer]
    Expansion_Props
      Trees_And_Gardens
        … 59 hijos
      StreetLights_And_Signs
        … 26 hijos
      ParkedCars_Extended
        … 11 hijos
  Gameplay [DeliveryOrderManager, ScenarioAutoAdvance, NetworkIdentity]
    DeliveryPoints
      Entrega_01_Panaderia [DeliveryPoint]
        … 3 hijos
      Entrega_02_CasaNorte [DeliveryPoint]
        … 3 hijos
      Entrega_03_CasaSur [DeliveryPoint]
        … 3 hijos
      Entrega_04_CasaOeste [DeliveryPoint]
        … 3 hijos
      Entrega_05_Gasolinera_Opcional [DeliveryPoint]
        … 3 hijos
      Expansion_DeliveryPoints
        … 10 hijos
    VehicleSpawn
    PlayerSpawnPoints
      PlayerSpawn_01
      PlayerSpawn_02
      PlayerSpawn_03
      PlayerSpawn_04
    LoadingBay [MeshFilter, BoxCollider, MeshRenderer]
    PackageDepot
      Rack_Base [MeshFilter, BoxCollider, MeshRenderer]
      Rack_Shelf [MeshFilter, BoxCollider, MeshRenderer]
      Paquete_Pendiente_1 [MeshFilter, BoxCollider, MeshRenderer]
      Paquete_Abajo_1 [MeshFilter, BoxCollider, MeshRenderer]
      Paquete_Pendiente_2 [MeshFilter, BoxCollider, MeshRenderer]
      Paquete_Abajo_2 [MeshFilter, BoxCollider, MeshRenderer]
      Paquete_Pendiente_3 [MeshFilter, BoxCollider, MeshRenderer]
      Paquete_Abajo_3 [MeshFilter, BoxCollider, MeshRenderer]
      Paquete_Pendiente_4 [MeshFilter, BoxCollider, MeshRenderer]
      Paquete_Abajo_4 [MeshFilter, BoxCollider, MeshRenderer]
    Route_ReturnToDepot
    PackageSpawnPoint
    ActivePackages
    TrafficVehicles
      TrafficCar_01 [BarrioTrafficVehicle]
        … 1 hijos
      TrafficCar_02 [BarrioTrafficVehicle]
        … 1 hijos
      TrafficCar_03 [BarrioTrafficVehicle]
        … 1 hijos
      TrafficCar_04 [BarrioTrafficVehicle]
        … 1 hijos
      TrafficCar_05 [BarrioTrafficVehicle]
        … 1 hijos
      TrafficCar_06 [BarrioTrafficVehicle]
        … 1 hijos
      TrafficCar_07 [BarrioTrafficVehicle]
        … 1 hijos
      TrafficCar_08 [BarrioTrafficVehicle]
        … 1 hijos
      TrafficCar_09 [BarrioTrafficVehicle]
        … 1 hijos
      TrafficCar_10 [BarrioTrafficVehicle]
        … 1 hijos
      TrafficCar_11 [BarrioTrafficVehicle]
        … 1 hijos
      TrafficCar_12 [BarrioTrafficVehicle]
        … 1 hijos
    CourierSpawnZone [PlayableCharacterSpawnZone]
      TeamStagingApron [MeshFilter, BoxCollider, MeshRenderer]
      SafetyFrontLine [MeshFilter, MeshRenderer]
      SpawnSignPost [MeshFilter, BoxCollider, MeshRenderer]
      SpawnSignBoard [MeshFilter, BoxCollider, MeshRenderer]
      SpawnPad_01_Luna
        … 3 hijos
      SpawnPad_02_Mateo
        … 3 hijos
      SpawnPad_03_Sara
        … 3 hijos
      SpawnPad_04_Bruno
        … 3 hijos
  Lighting
    Sun [Light, UniversalAdditionalLightData]
  UI
    BarrioCamera [Camera, AudioListener, CourierThirdPersonCamera]
Peatones_CityPeople
  Peatones_CircuitoExterior
    Corredor_PerimetroCompleto_A [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_intelect_glasses [SkinnedMeshRenderer]
      casual_Male_K [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Corredora_PerimetroCompleto_B [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      casual_Female_G [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Paseante_AvenidaNorte_Oeste [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      casual_Male_G [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    PaseanteCelular_AvenidaNorte_Este [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_hair_punkin [SkinnedMeshRenderer]
      casual_Female_K [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    AdultaMayor_AvenidaNorte [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_intelect_glasses [SkinnedMeshRenderer]
      elder_Female_A [SkinnedMeshRenderer]
      hair_oldLady [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Doctor_AvenidaEste_Norte [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      Doctor_Male_B [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
      stetho [SkinnedMeshRenderer]
    Paseante_EsquinaSurEste [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_hair_punkin [SkinnedMeshRenderer]
      ProstheticLeg_girl [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    PaseanteCelular_AvenidaSur_Este [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_intelect_glasses [SkinnedMeshRenderer]
      casual_Male_K [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Policia_PatrullaSurOeste [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      police_Female_A [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Paseante_AvenidaOeste_Centro [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      casual_Male_G [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Nino_EsquinaNoroeste [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      hair [SkinnedMeshRenderer]
      little_boy_B [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Paseante_AceraEsteInterior [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      casual_Female_G [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
  Peatones_ManzanasNorte
    Vecina_CircuitoManzanaNO_A [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_hair_punkin [SkinnedMeshRenderer]
      casual_Female_K [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Vecino_CircuitoManzanaNO_B [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      casual_Male_G [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Paseante_ConectorNO_Este [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_intelect_glasses [SkinnedMeshRenderer]
      casual_Male_K [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    AdultaMayor_PanaderiaNorte [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_intelect_glasses [SkinnedMeshRenderer]
      elder_Female_A [SkinnedMeshRenderer]
      hair_oldLady [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Nino_ManzanaNorteEste [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      hair [SkinnedMeshRenderer]
      little_boy_B [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Paseante_ConectorOeste_Sur [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      casual_Female_G [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
  Peatones_ManzanasSur
    Vecino_CircuitoManzanaSE_A [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_intelect_glasses [SkinnedMeshRenderer]
      casual_Male_K [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Vecina_CircuitoManzanaSE_B [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      casual_Female_G [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Paseante_ManzanaSO_Oeste [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_hair_punkin [SkinnedMeshRenderer]
      ProstheticLeg_girl [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Paseante_ManzanaSurCentral [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      casual_Male_G [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Doctor_AceraSurDeposito [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      Doctor_Male_B [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
      stetho [SkinnedMeshRenderer]
    Policia_RondaGasolinera [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      police_Female_A [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Paseante_ConectorEste_Norte [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_hair_punkin [SkinnedMeshRenderer]
      casual_Female_K [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
  Peatones_ManzanaCentral
    Paseante_CircuitoManzanaCentral [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      casual_Male_G [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    PaseanteCelular_CentroOeste [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_hair_punkin [SkinnedMeshRenderer]
      casual_Female_K [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    AdultaMayor_PlazaCentral [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_intelect_glasses [SkinnedMeshRenderer]
      elder_Female_A [SkinnedMeshRenderer]
      hair_oldLady [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Nino_AceraCentralSur [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      hair [SkinnedMeshRenderer]
      little_boy_B [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Paseante_PasajeCorreo [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_intelect_glasses [SkinnedMeshRenderer]
      casual_Male_K [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
  Peatones_CrucesPeatonales
    PeatonCruce_NorteOeste [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      casual_Female_G [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    PeatonCruce_SurEste [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      casual_Male_G [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    PeatonCruce_ConectorOeste [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_intelect_glasses [SkinnedMeshRenderer]
      casual_Male_K [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    PeatonCruce_AvenidaNorte [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_hair_punkin [SkinnedMeshRenderer]
      ProstheticLeg_girl [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    PeatonCruce_AvenidaSur [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_hair_punkin [SkinnedMeshRenderer]
      casual_Female_K [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    PeatonCruce_FrenteDeposito [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      Doctor_Male_B [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
      stetho [SkinnedMeshRenderer]
  Vecinos_Ambientales
    Operario_DepositoMensajeria [Animator, CapsuleCollider, CityPeopleSidewalkWalker]
      rig_CharRoot
        … 1 hijos
      worker_Male_constructor_B [SkinnedMeshRenderer]
    Vecina_CharlaTorreNorte_A [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_hair_punkin [SkinnedMeshRenderer]
      casual_Female_K [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Vecina_CharlaTorreNorte_B [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_hair_punkin [SkinnedMeshRenderer]
      ProstheticLeg_girl [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Cliente_Gasolinera [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_intelect_glasses [SkinnedMeshRenderer]
      casual_Male_K [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Vecino_CharlaTorreSur_A [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      casual_Male_G [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Vecina_CharlaTorreSur_B [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_intelect_glasses [SkinnedMeshRenderer]
      elder_Female_A [SkinnedMeshRenderer]
      hair_oldLady [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
```

Puntos de entrega: 15

- 1: Entrega_01_Panaderia — (-10.00, 0.25, 21.80)
- 2: Entrega_02_CasaNorte — (8.00, 0.25, 21.80)
- 3: Entrega_03_CasaSur — (8.00, 0.25, -21.80)
- 4: Entrega_04_CasaOeste — (-10.00, 0.25, -21.80)
- 5: Entrega_05_Gasolinera_Opcional — (28.00, 0.25, 7.00)
- 6: Entrega_06_NorteOeste — (-44.00, 0.25, 57.60)
- 7: Entrega_07_EdificioNorte — (5.00, 0.25, 57.60)
- 8: Entrega_08_NorteEste — (56.00, 0.25, 57.60)
- 9: Entrega_09_ManzanaNO — (-55.00, 0.25, 21.40)
- 10: Entrega_10_AvenidaOeste — (-73.60, 0.25, 7.00)
- 11: Entrega_11_ManzanaSO — (-62.50, 0.25, -27.00)
- 12: Entrega_12_SurOeste — (-41.00, 0.25, -57.60)
- 13: Entrega_13_EdificioSur — (-6.00, 0.25, -57.60)
- 14: Entrega_14_CalleEste — (54.00, 0.25, -31.40)
- 15: Entrega_15_AvenidaEste — (73.60, 0.25, 8.00)

</details>

<details>
<summary>ZonaIndustrial: jerarquía y listado de entregas</summary>

```text
ZonaIndustrial
  Environment
    GroundAndRoads
      Terrain_160x130 [MeshFilter, BoxCollider, MeshRenderer]
      ServiceYard [MeshFilter, BoxCollider, MeshRenderer]
      Road_North_8m [MeshFilter, BoxCollider, MeshRenderer]
      Road_South_8m [MeshFilter, BoxCollider, MeshRenderer]
      Road_West_8m [MeshFilter, BoxCollider, MeshRenderer]
      Road_East_8m [MeshFilter, BoxCollider, MeshRenderer]
      Road_Cross_8m [MeshFilter, BoxCollider, MeshRenderer]
      Road_Depot_8m [MeshFilter, BoxCollider, MeshRenderer]
      Road_Offices_6m [MeshFilter, BoxCollider, MeshRenderer]
      Road_WestYard_6m [MeshFilter, BoxCollider, MeshRenderer]
      Road_EastWorkshop_6m [MeshFilter, BoxCollider, MeshRenderer]
      Road_NorthBays_6m [MeshFilter, BoxCollider, MeshRenderer]
      Road_SouthExit_6m [MeshFilter, BoxCollider, MeshRenderer]
      PedestrianStrip_-39 [MeshFilter, BoxCollider, MeshRenderer]
      PedestrianStrip_-25 [MeshFilter, BoxCollider, MeshRenderer]
      PedestrianStrip_25 [MeshFilter, BoxCollider, MeshRenderer]
      PedestrianStrip_39 [MeshFilter, BoxCollider, MeshRenderer]
      NorthLaneMark_-2 [MeshFilter, MeshRenderer]
      SouthLaneMark_-2 [MeshFilter, MeshRenderer]
      NorthLaneMark_-1 [MeshFilter, MeshRenderer]
      SouthLaneMark_-1 [MeshFilter, MeshRenderer]
      NorthLaneMark_0 [MeshFilter, MeshRenderer]
      SouthLaneMark_0 [MeshFilter, MeshRenderer]
      NorthLaneMark_1 [MeshFilter, MeshRenderer]
      SouthLaneMark_1 [MeshFilter, MeshRenderer]
      NorthLaneMark_2 [MeshFilter, MeshRenderer]
      SouthLaneMark_2 [MeshFilter, MeshRenderer]
      DetailPass
        … 93 hijos
    FencesAndSigns
      FenceWest_-44 [MeshFilter, BoxCollider, MeshRenderer]
      FenceEast_-44 [MeshFilter, BoxCollider, MeshRenderer]
      FenceWest_-22 [MeshFilter, BoxCollider, MeshRenderer]
      FenceEast_-22 [MeshFilter, BoxCollider, MeshRenderer]
      FenceWest_0 [MeshFilter, BoxCollider, MeshRenderer]
      FenceEast_0 [MeshFilter, BoxCollider, MeshRenderer]
      FenceWest_22 [MeshFilter, BoxCollider, MeshRenderer]
      FenceEast_22 [MeshFilter, BoxCollider, MeshRenderer]
      FenceWest_44 [MeshFilter, BoxCollider, MeshRenderer]
      FenceEast_44 [MeshFilter, BoxCollider, MeshRenderer]
      FenceNorth [MeshFilter, BoxCollider, MeshRenderer]
      FenceSouthWest [MeshFilter, BoxCollider, MeshRenderer]
      FenceSouthEast [MeshFilter, BoxCollider, MeshRenderer]
      Sign_ZONA INDUSTRIAL [MeshRenderer, TextMesh]
      Sign_MUELLES 03 / 04  ↑ [MeshRenderer, TextMesh]
      Sign_PATIO 02  ← [MeshRenderer, TextMesh]
      Sign_TALLER 05  → [MeshRenderer, TextMesh]
      DetailPass
        … 28 hijos
    LightingAndSky
      Sun_Directional [Light, UniversalAdditionalLightData]
      SkyPass
    BackgroundProps
      Car_Parked_Exit
        … 5 hijos
      ExitGate_Left [MeshFilter, BoxCollider, MeshRenderer]
      ExitGate_Right [MeshFilter, BoxCollider, MeshRenderer]
      ExitGate_Header [MeshFilter, BoxCollider, MeshRenderer]
      Forklift_Parked
        … 1 hijos
      DetailPass
        … 34 hijos
      IndustrialPass
        … 37 hijos
      Expansion_Logistica
        … 45 hijos
  Buildings
    CentralDepot
      DepotHangar
        … 2 hijos
      DepotLoadingApron [MeshFilter, BoxCollider, MeshRenderer]
      DepotYellowLine [MeshFilter, MeshRenderer]
      PackingTable
        … 14 hijos
      Pallet_01
        … 18 hijos
      DecorativeBox
        … 2 hijos
      DepotDockBumper
        … 4 hijos
      Sign_DEPÓSITO [MeshRenderer, TextMesh]
      IndustrialPass
        … 38 hijos
    AssemblyWarehouse
      AssemblyHangar
        … 3 hijos
      AssemblyLoadingApron [MeshFilter, BoxCollider, MeshRenderer]
      AssemblyRack_01
        … 30 hijos
      AssemblyRack_02
        … 18 hijos
      HighBayLight
        … 4 hijos
      IndustrialPass
        … 17 hijos
    ContainerYard
      Container_A1 [MeshFilter, MeshRenderer, BoxCollider]
      Container_A2 [MeshFilter, MeshRenderer, BoxCollider]
      Container_B1 [MeshFilter, MeshRenderer, BoxCollider]
      Container_B2 [MeshFilter, MeshRenderer, BoxCollider]
      IndustrialPass
        … 4 hijos
    Workshop
      WorkshopHangar [MeshFilter, MeshRenderer, BoxCollider]
      WorkshopLoadingApron [MeshFilter, BoxCollider, MeshRenderer]
      WorkshopGenerator [MeshFilter, MeshRenderer, BoxCollider]
      IndustrialPass
        … 5 hijos
    Offices
      OfficeBlock [MeshFilter, BoxCollider, MeshRenderer]
      OfficeRoof [MeshFilter, BoxCollider, MeshRenderer]
      OfficeGlass [MeshFilter, MeshRenderer]
      DetailPass
        … 3 hijos
      IndustrialPass
        … 12 hijos
  Gameplay [DeliveryOrderManager, NetworkIdentity]
    CourierSpawnZone [PlayableCharacterSpawnZone]
      PlayerSpawn_01
      SpawnPad_1 [MeshFilter, MeshRenderer]
      PlayerSpawn_02
      SpawnPad_2 [MeshFilter, MeshRenderer]
      PlayerSpawn_03
      SpawnPad_3 [MeshFilter, MeshRenderer]
      PlayerSpawn_04
      SpawnPad_4 [MeshFilter, MeshRenderer]
    PackageDepot
      PackageSpawnPoint_01
      PackageSpawnPoint_Heavy
    DeliveryPoints
      ZI_Entrega_01 [DeliveryPoint]
        … 5 hijos
      ZI_Entrega_02 [DeliveryPoint]
        … 5 hijos
      ZI_Entrega_03 [DeliveryPoint]
        … 5 hijos
      ZI_Entrega_04 [DeliveryPoint]
        … 5 hijos
      ZI_Entrega_05 [DeliveryPoint]
        … 5 hijos
      ZI_Entrega_06 [DeliveryPoint]
        … 5 hijos
      ZI_Entrega_07 [DeliveryPoint]
        … 5 hijos
      ZI_Entrega_08 [DeliveryPoint]
        … 5 hijos
      ZI_Entrega_09 [DeliveryPoint]
        … 5 hijos
      ZI_Entrega_10 [DeliveryPoint]
        … 5 hijos
      ZI_Entrega_11 [DeliveryPoint]
        … 5 hijos
      ZI_Entrega_12 [DeliveryPoint]
        … 5 hijos
    ActivePackages
  NPCs
    Worker_Office [Animator, CityPeopleSidewalkWalker]
      rig_CharRoot
        … 1 hijos
      worker_Male_constructor_B [SkinnedMeshRenderer]
    Worker_West [Animator, CityPeople, CityPeopleSidewalkWalker]
      casual_Female_G [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
  Cameras
    IndustrialCamera [Camera, AudioListener, CourierThirdPersonCamera, UniversalAdditionalCameraData]
  UI
```

Puntos de entrega: 12

- 101: ZI_Entrega_01 — (-20.00, 0.20, -35.00)
- 102: ZI_Entrega_02 — (-45.00, 0.20, 6.00)
- 103: ZI_Entrega_03 — (-11.00, 0.20, 33.00)
- 104: ZI_Entrega_04 — (11.00, 0.20, 33.00)
- 105: ZI_Entrega_05 — (42.00, 0.20, 7.00)
- 106: ZI_Entrega_06 — (25.00, 0.20, -39.00)
- 107: ZI_Entrega_07 — (51.00, 0.20, -39.00)
- 108: ZI_Entrega_08 — (-15.00, 0.20, 7.00)
- 109: ZI_Entrega_09 — (15.00, 0.20, -7.00)
- 110: ZI_Entrega_10 — (-62.00, 0.20, -6.00)
- 111: ZI_Entrega_11 — (40.00, 0.20, -16.00)
- 112: ZI_Entrega_12 — (-28.00, 0.20, 34.00)

</details>

### C. Catálogo completo de prefabs

Total de archivos .prefab encontrados: **840**. Se listan también recursos de demostración de proveedores. «Referencia de escena» indica presencia en las dependencias recursivas inspeccionadas; no equivale a una instancia visible ni a una lista exhaustiva de objetos construidos por scripts.

<details>
<summary>Brick Project Studio — 325 prefabs</summary>

| Ruta exacta | Referencia de escena |
|---|---|
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Base Scene/BA_Concrete Plane.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Base Scene/BA_Concrete Plane.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Base Scene/BA_First Person Player.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Base Scene/BA_First Person Player.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Base Scene/BA_Simple Cursor.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Base Scene/BA_Simple Cursor.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Exterior/Ext_BA_01_Pillar_1x1.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Exterior/Ext_BA_01_Pillar_1x1.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Exterior/Ext_BA_01_Pillar_2x2.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Exterior/Ext_BA_01_Pillar_2x2.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Exterior/Ext_BA_01_Pillar_3x3.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Exterior/Ext_BA_01_Pillar_3x3.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Exterior/Ext_BA_01_Pillar_4x4.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Exterior/Ext_BA_01_Pillar_4x4.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Exterior/Ext_BA_01_Wall_01.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Exterior/Ext_BA_01_Wall_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Exterior/Ext_BA_01_Wall_02.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Exterior/Ext_BA_01_Wall_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Exterior/Ext_BA_Door Frame_01.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Exterior/Ext_BA_Door Frame_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Exterior/Ext_BA_Roof_01.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Exterior/Ext_BA_Roof_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Exterior/Ext_BA_Roof_02.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Exterior/Ext_BA_Roof_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Exterior/Ext_BA_Roof_03.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Exterior/Ext_BA_Roof_03.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Doors Frames/Int_BA_Door_01.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Doors Frames/Int_BA_Door_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Doors Frames/Int_BA_Frame_01.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Doors Frames/Int_BA_Frame_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Doors Frames/Int_BA_Frame_02.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Doors Frames/Int_BA_Frame_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_01/int_BA_01_Ceiling_01.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_01/int_BA_01_Ceiling_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_01/Int_BA_01_Filler_01.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_01/Int_BA_01_Filler_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_01/Int_BA_01_Filler_02.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_01/Int_BA_01_Filler_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_01/Int_BA_01_Filler_03.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_01/Int_BA_01_Filler_03.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_01/Int_BA_01_Floor_01.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_01/Int_BA_01_Floor_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_01/Int_BA_01_Pillar_1x1.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_01/Int_BA_01_Pillar_1x1.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_01/Int_BA_01_Pillar_2x2.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_01/Int_BA_01_Pillar_2x2.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_01/Int_BA_01_Pillar_3x3.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_01/Int_BA_01_Pillar_3x3.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_01/Int_BA_01_Pillar_4x4.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_01/Int_BA_01_Pillar_4x4.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_01/Int_BA_01_Wall_01.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_01/Int_BA_01_Wall_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_01/Int_BA_01_Wall_02.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_01/Int_BA_01_Wall_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_01/Int_BA_01_Wall_03.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_01/Int_BA_01_Wall_03.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_02/Int_BA_02_Ceiling_01.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_02/Int_BA_02_Ceiling_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_02/Int_BA_02_Filler_01.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_02/Int_BA_02_Filler_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_02/Int_BA_02_Filler_02.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_02/Int_BA_02_Filler_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_02/Int_BA_02_Filler_03.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_02/Int_BA_02_Filler_03.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_02/Int_BA_02_Floor_01.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_02/Int_BA_02_Floor_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_02/Int_BA_02_Pillar_1x1.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_02/Int_BA_02_Pillar_1x1.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_02/Int_BA_02_Pillar_2x2.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_02/Int_BA_02_Pillar_2x2.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_02/Int_BA_02_Pillar_3x3.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_02/Int_BA_02_Pillar_3x3.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_02/Int_BA_02_Pillar_4x4.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_02/Int_BA_02_Pillar_4x4.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_02/Int_BA_02_Wall_01.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_02/Int_BA_02_Wall_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_02/Int_BA_02_Wall_02.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_02/Int_BA_02_Wall_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_02/Int_BA_02_Wall_03.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/Interior/Int_02/Int_BA_02_Wall_03.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/IntExt/IntExt_BA_GlassFrame_01.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/IntExt/IntExt_BA_GlassFrame_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/IntExt/IntExt_BA_GlassFrame_02.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/IntExt/IntExt_BA_GlassFrame_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/IntExt/IntExt_BA_GlassFrameDoor_01.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/BA Build Kit/IntExt/IntExt_BA_GlassFrameDoor_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/Furniture_Props/BA_Ceiling Light_01.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/Furniture_Props/BA_Ceiling Light_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/Furniture_Props/BPS_Chair_01.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/Furniture_Props/BPS_Chair_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/Furniture_Props/BPS_Table_01.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Basic Asset/Furniture_Props/BPS_Table_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Fire/Candle Flame.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Fire/Candle Flame.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Fire/Small Flame.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Fire/Small Flame.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Fire/Torch Flame.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Fire/Torch Flame.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Legacy/Base Room Scene.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Legacy/Base Room Scene.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Legacy/Base Scene.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Legacy/Base Scene.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Legacy/Buliding FloorPlane.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Legacy/Buliding FloorPlane.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Legacy/Large Floor.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Legacy/Large Floor.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Legacy/office chair.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Legacy/office chair.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Legacy/Tiled Floor.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Legacy/Tiled Floor.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/Fixtures/RR_HandDryer_01.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/Fixtures/RR_HandDryer_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/Fixtures/RR_LampCeiling_01.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/Fixtures/RR_LampCeiling_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/Fixtures/RR_MirrorFrame_01.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/Fixtures/RR_MirrorFrame_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/Fixtures/RR_PaperTowelDispenser_01.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/Fixtures/RR_PaperTowelDispenser_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/Fixtures/RR_Sink_01.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/Fixtures/RR_Sink_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/Fixtures/RR_SoapDispenser_01.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/Fixtures/RR_SoapDispenser_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/Fixtures/RR_Toilet_01.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/Fixtures/RR_Toilet_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/Fixtures/RR_ToiletPaperDispenser.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/Fixtures/RR_ToiletPaperDispenser.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/Fixtures/RR_Urinal_01.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/Fixtures/RR_Urinal_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/Fixtures/RR_UrinalDivider_01.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/Fixtures/RR_UrinalDivider_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/RR Build Kit/Doors/Int_RR_DoorFrame_01_Man.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/RR Build Kit/Doors/Int_RR_DoorFrame_01_Man.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/RR Build Kit/Doors/Int_RR_DoorFrame_01_Unisex.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/RR Build Kit/Doors/Int_RR_DoorFrame_01_Unisex.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/RR Build Kit/Doors/Int_RR_DoorFrame_01_Woman.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/RR Build Kit/Doors/Int_RR_DoorFrame_01_Woman.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/RR Build Kit/Floors Ceilings/Int_RR_01_Ceiling_01.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/RR Build Kit/Floors Ceilings/Int_RR_01_Ceiling_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/RR Build Kit/Floors Ceilings/Int_RR_01_Floor_01.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/RR Build Kit/Floors Ceilings/Int_RR_01_Floor_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/RR Build Kit/Stall/RR_Stall_01_DoorFrame.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/RR Build Kit/Stall/RR_Stall_01_DoorFrame.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/RR Build Kit/Stall/RR_Stall_01_L.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/RR Build Kit/Stall/RR_Stall_01_L.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/RR Build Kit/Stall/RR_Stall_01_R.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/RR Build Kit/Stall/RR_Stall_01_R.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/RR Build Kit/Walls/Int_RR_01_Corner_01.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/RR Build Kit/Walls/Int_RR_01_Corner_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/RR Build Kit/Walls/Int_RR_01_pillar_1x1.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/RR Build Kit/Walls/Int_RR_01_pillar_1x1.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/RR Build Kit/Walls/Int_RR_01_pillar_2x2.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/RR Build Kit/Walls/Int_RR_01_pillar_2x2.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/RR Build Kit/Walls/Int_RR_01_pillar_3x3.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/RR Build Kit/Walls/Int_RR_01_pillar_3x3.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/RR Build Kit/Walls/Int_RR_01_pillar_4x4.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/RR Build Kit/Walls/Int_RR_01_pillar_4x4.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/RR Build Kit/Walls/Int_RR_01_Wall_01.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/RR Build Kit/Walls/Int_RR_01_Wall_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/RR Build Kit/Walls/Int_RR_01_Wall_02.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/RR Build Kit/Walls/Int_RR_01_Wall_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/Signs/RR_Restroom_Men_Sign.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/Signs/RR_Restroom_Men_Sign.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/Signs/RR_Restroom_Unisex_Sign.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/Signs/RR_Restroom_Unisex_Sign.prefab>) | No detectada |
| [Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/Signs/RR_Restroom_Woman_Sign.prefab](<Assets/Brick Project Studio/_BPS Basic Assets/_Prefabs/Restroom/Signs/RR_Restroom_Woman_Sign.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Exteriors/Ext_Apt_01/Ext_Apt_01_Corner_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Exteriors/Ext_Apt_01/Ext_Apt_01_Corner_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Exteriors/Ext_Apt_01/Ext_Apt_01_Pillar_1x1.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Exteriors/Ext_Apt_01/Ext_Apt_01_Pillar_1x1.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Exteriors/Ext_Apt_01/Ext_Apt_01_Pillar_2x2.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Exteriors/Ext_Apt_01/Ext_Apt_01_Pillar_2x2.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Exteriors/Ext_Apt_01/Ext_Apt_01_Pillar_3x3.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Exteriors/Ext_Apt_01/Ext_Apt_01_Pillar_3x3.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Exteriors/Ext_Apt_01/Ext_Apt_01_Pillar_4x4.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Exteriors/Ext_Apt_01/Ext_Apt_01_Pillar_4x4.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Exteriors/Ext_Apt_01/Ext_Apt_01_Roof_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Exteriors/Ext_Apt_01/Ext_Apt_01_Roof_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Exteriors/Ext_Apt_01/Ext_Apt_01_Roof_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Exteriors/Ext_Apt_01/Ext_Apt_01_Roof_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Exteriors/Ext_Apt_01/Ext_Apt_01_Roof_03.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Exteriors/Ext_Apt_01/Ext_Apt_01_Roof_03.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Exteriors/Ext_Apt_01/Ext_Apt_01_Roof_Corner_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Exteriors/Ext_Apt_01/Ext_Apt_01_Roof_Corner_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Exteriors/Ext_Apt_01/Ext_Apt_01_Roof_Edge_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Exteriors/Ext_Apt_01/Ext_Apt_01_Roof_Edge_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Exteriors/Ext_Apt_01/Ext_Apt_01_Roof_Mid_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Exteriors/Ext_Apt_01/Ext_Apt_01_Roof_Mid_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Exteriors/Ext_Apt_01/Ext_Apt_01_Wall_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Exteriors/Ext_Apt_01/Ext_Apt_01_Wall_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Exteriors/Ext_Apt_01/Ext_Apt_01_Wall_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Exteriors/Ext_Apt_01/Ext_Apt_01_Wall_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Exteriors/Ext_Apt_01/Ext_Apt_01_Wall_Window_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Exteriors/Ext_Apt_01/Ext_Apt_01_Wall_Window_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Exteriors/Special/Ext_apt_01_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Exteriors/Special/Ext_apt_01_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Exteriors/Special/Ext_apt_01_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Exteriors/Special/Ext_apt_01_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Int into Ext/IntExt_apt_01_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Int into Ext/IntExt_apt_01_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Int into Ext/IntExt_apt_01_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Int into Ext/IntExt_apt_01_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Int into Ext/IntExt_apt_01_03.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Int into Ext/IntExt_apt_01_03.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Int into Ext/IntExt_apt_DoorFrame_02_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Int into Ext/IntExt_apt_DoorFrame_02_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Int into Ext/IntExt_apt_DoorFrame_L_01_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Int into Ext/IntExt_apt_DoorFrame_L_01_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Int into Ext/IntExt_apt_DoorFrame_R_01_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Int into Ext/IntExt_apt_DoorFrame_R_01_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Apartment_Kit.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Apartment_Kit.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Flooring & Ceilings/Int_apt_01_Ceiling_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Flooring & Ceilings/Int_apt_01_Ceiling_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Flooring & Ceilings/Int_apt_01_Floor_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Flooring & Ceilings/Int_apt_01_Floor_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Flooring & Ceilings/Int_apt_02_Floor_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Flooring & Ceilings/Int_apt_02_Floor_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Flooring & Ceilings/Int_apt_02_Floor_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Flooring & Ceilings/Int_apt_02_Floor_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Flooring & Ceilings/Int_apt_03_Floor_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Flooring & Ceilings/Int_apt_03_Floor_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Flooring & Ceilings/Int_apt_03_Floor_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Flooring & Ceilings/Int_apt_03_Floor_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Flooring & Ceilings/Int_BR_02_Floor.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Flooring & Ceilings/Int_BR_02_Floor.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Frames Windows Stairs & Doors/DoorFrame_Apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Frames Windows Stairs & Doors/DoorFrame_Apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Frames Windows Stairs & Doors/DoorFrame_Apt_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Frames Windows Stairs & Doors/DoorFrame_Apt_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Frames Windows Stairs & Doors/DoorFrame_Apt_03.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Frames Windows Stairs & Doors/DoorFrame_Apt_03.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Frames Windows Stairs & Doors/DoorFrame_Apt_04.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Frames Windows Stairs & Doors/DoorFrame_Apt_04.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Frames Windows Stairs & Doors/Frame_Apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Frames Windows Stairs & Doors/Frame_Apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Frames Windows Stairs & Doors/Frame_Apt_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Frames Windows Stairs & Doors/Frame_Apt_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Frames Windows Stairs & Doors/Int_apt_01_Boarder_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Frames Windows Stairs & Doors/Int_apt_01_Boarder_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Frames Windows Stairs & Doors/Int_apt_01_EdgeRail_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Frames Windows Stairs & Doors/Int_apt_01_EdgeRail_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Frames Windows Stairs & Doors/Int_apt_01_Staircase_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Frames Windows Stairs & Doors/Int_apt_01_Staircase_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Frames Windows Stairs & Doors/Staricases_01_Setup.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Frames Windows Stairs & Doors/Staricases_01_Setup.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Frames Windows Stairs & Doors/Window_Frame_Apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Frames Windows Stairs & Doors/Window_Frame_Apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Collum/Int_Collum_Apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Collum/Int_Collum_Apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Collum/Int_Collum_Apt_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Collum/Int_Collum_Apt_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Molding/Int_Molding_Base_Apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Molding/Int_Molding_Base_Apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Molding/Int_Molding_Base_Apt_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Molding/Int_Molding_Base_Apt_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Molding/Int_Molding_Base_Apt_03.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Molding/Int_Molding_Base_Apt_03.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Molding/Int_Molding_Base_Apt_04.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Molding/Int_Molding_Base_Apt_04.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Molding/Int_Molding_Base_Apt_05.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Molding/Int_Molding_Base_Apt_05.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Molding/Int_Molding_Ceiling_Apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Molding/Int_Molding_Ceiling_Apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Molding/Int_Molding_Ceiling_Apt_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Molding/Int_Molding_Ceiling_Apt_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Wall Modern/Int_WallExtrude_01_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Wall Modern/Int_WallExtrude_01_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Wall Modern/Int_WallExtrude_02_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Wall Modern/Int_WallExtrude_02_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Wall Modern/Int_WallExtrude_02_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Wall Modern/Int_WallExtrude_02_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Wall Tiles/BR_Tile_APT_01_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Wall Tiles/BR_Tile_APT_01_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Wall Tiles/BR_Tile_APT_01_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Wall Tiles/BR_Tile_APT_01_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Wall Tiles/BR_Tile_APT_01_03.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Wall Tiles/BR_Tile_APT_01_03.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Wall Tiles/BR_Tile_APT_01_04.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Wall Tiles/BR_Tile_APT_01_04.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Wall Tiles/BR_Tile_APT_01_05.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Wall Tiles/BR_Tile_APT_01_05.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Wall Tiles/BR_Tile_APT_01_06.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Wall Tiles/BR_Tile_APT_01_06.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Wall Tiles/BR_Tile_APT_02_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Wall Tiles/BR_Tile_APT_02_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Wall Tiles/BR_Tile_APT_02_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Wall Tiles/BR_Tile_APT_02_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Wall Tiles/BR_Tile_APT_02_03.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Wall Tiles/BR_Tile_APT_02_03.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Wall Tiles/BR_Tile_APT_02_04.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Wall Tiles/BR_Tile_APT_02_04.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Wall Tiles/BR_Tile_APT_02_05.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Wall Tiles/BR_Tile_APT_02_05.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Wall Tiles/BR_Tile_APT_02_06.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Special/Wall Tiles/BR_Tile_APT_02_06.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_01/Int_Apt_01_Corner_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_01/Int_Apt_01_Corner_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_01/Int_Apt_01_Pillar_1x1.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_01/Int_Apt_01_Pillar_1x1.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_01/Int_Apt_01_Pillar_2x2.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_01/Int_Apt_01_Pillar_2x2.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_01/Int_Apt_01_Pillar_3x3.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_01/Int_Apt_01_Pillar_3x3.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_01/Int_Apt_01_Pillar_4x4.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_01/Int_Apt_01_Pillar_4x4.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_01/Int_Apt_01_Wall_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_01/Int_Apt_01_Wall_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_01/Int_Apt_01_Wall_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_01/Int_Apt_01_Wall_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_01/Int_Apt_01_Wall_03.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_01/Int_Apt_01_Wall_03.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_01/Int_Apt_01_Wall_04.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_01/Int_Apt_01_Wall_04.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_01/Int_Apt_01_Wall_Double_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_01/Int_Apt_01_Wall_Double_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_02/Int_Apt_02_Corner_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_02/Int_Apt_02_Corner_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_02/Int_Apt_02_Pillar_1x1.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_02/Int_Apt_02_Pillar_1x1.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_02/Int_Apt_02_Pillar_2x2.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_02/Int_Apt_02_Pillar_2x2.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_02/Int_Apt_02_Pillar_3x3.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_02/Int_Apt_02_Pillar_3x3.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_02/Int_Apt_02_Pillar_4x4.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_02/Int_Apt_02_Pillar_4x4.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_02/Int_Apt_02_Wall_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_02/Int_Apt_02_Wall_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_02/Int_Apt_02_Wall_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_02/Int_Apt_02_Wall_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_02/Int_Apt_02_Wall_03.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_02/Int_Apt_02_Wall_03.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_02/Int_Apt_02_Wall_04.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_02/Int_Apt_02_Wall_04.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_03/Int_Apt_03_Corner_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_03/Int_Apt_03_Corner_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_03/Int_Apt_03_Pillar_1x1.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_03/Int_Apt_03_Pillar_1x1.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_03/Int_Apt_03_Pillar_2x2.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_03/Int_Apt_03_Pillar_2x2.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_03/Int_Apt_03_Pillar_3x3.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_03/Int_Apt_03_Pillar_3x3.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_03/Int_Apt_03_Pillar_4x4.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_03/Int_Apt_03_Pillar_4x4.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_03/Int_Apt_03_Wall_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_03/Int_Apt_03_Wall_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_03/Int_Apt_03_Wall_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_03/Int_Apt_03_Wall_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_03/Int_Apt_03_Wall_04.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Apt Build Kit/Interiors/Walls Frames & Doors/Apt_03/Int_Apt_03_Wall_04.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Bathroom/BathTub_Base_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Bathroom/BathTub_Base_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Bathroom/BR_Cabinet_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Bathroom/BR_Cabinet_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Bathroom/BR_Vanity_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Bathroom/BR_Vanity_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Bathroom/Hamper_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Bathroom/Hamper_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Bathroom/Shower_Base_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Bathroom/Shower_Base_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Bathroom/Toilet_Apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Bathroom/Toilet_Apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Bedroom/Bed_Apt_01_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Bedroom/Bed_Apt_01_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Bedroom/Bed_Apt_01_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Bedroom/Bed_Apt_01_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Bedroom/Bed_Apt_02_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Bedroom/Bed_Apt_02_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Bedroom/Dresser Closet_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Bedroom/Dresser Closet_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Bedroom/Dresser_Apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Bedroom/Dresser_Apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Bedroom/Table_End_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Bedroom/Table_End_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Bedroom/Table_End_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Bedroom/Table_End_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Kitchen/Appliances/Fridge_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Kitchen/Appliances/Fridge_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Kitchen/Appliances/Range_Hood.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Kitchen/Appliances/Range_Hood.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Kitchen/Appliances/Stove_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Kitchen/Appliances/Stove_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Kitchen/Cabinets/Cabinet_Base_Corner_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Kitchen/Cabinets/Cabinet_Base_Corner_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Kitchen/Cabinets/Cabinet_Base_DD_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Kitchen/Cabinets/Cabinet_Base_DD_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Kitchen/Cabinets/Cabinet_Base_SD_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Kitchen/Cabinets/Cabinet_Base_SD_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Kitchen/Cabinets/Cabinet_Base_Sink_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Kitchen/Cabinets/Cabinet_Base_Sink_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Kitchen/Cabinets/Cabinet_Shelf_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Kitchen/Cabinets/Cabinet_Shelf_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Kitchen/Cabinets/Cabinet_Tall_DD_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Kitchen/Cabinets/Cabinet_Tall_DD_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Kitchen/Cabinets/Cabinet_Wall_Corner_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Kitchen/Cabinets/Cabinet_Wall_Corner_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Kitchen/Cabinets/Cabinet_Wall_DD_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Kitchen/Cabinets/Cabinet_Wall_DD_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Kitchen/Cabinets/Cabinet_Wall_DD_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Kitchen/Cabinets/Cabinet_Wall_DD_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Kitchen/Cabinets/Cabinet_Wall_DD_03.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Kitchen/Cabinets/Cabinet_Wall_DD_03.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Kitchen/Cabinets/Cabinet_Wall_SD_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Kitchen/Cabinets/Cabinet_Wall_SD_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Living Room/Bench_Apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Living Room/Bench_Apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Living Room/Chair_Apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Living Room/Chair_Apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Living Room/Shelf_Apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Living Room/Shelf_Apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Living Room/Sofa_Apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Living Room/Sofa_Apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Living Room/Sofa_Apt_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Living Room/Sofa_Apt_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Living Room/Table_Coffee_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Living Room/Table_Coffee_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Living Room/Table_Computer_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Living Room/Table_Computer_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Living Room/Table_Computer_01_Setup.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Living Room/Table_Computer_01_Setup.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Living Room/Table_Dining_Apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Living Room/Table_Dining_Apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Living Room/Table_Dining_Apt_01_Setup Variant.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Living Room/Table_Dining_Apt_01_Setup Variant.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Living Room/Table_Media_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Living Room/Table_Media_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Living Room/Table_Side_Apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Living Room/Table_Side_Apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Living Room/WallShelf_Apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Living Room/WallShelf_Apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Living Room/WallShelf_Apt_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Living Room/WallShelf_Apt_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Misc/Bench_Apt_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Misc/Bench_Apt_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Wine Cabinet/BarCabinet_Apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Wine Cabinet/BarCabinet_Apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Wine Cabinet/BarCabinet_Apt_01_Filled Variant.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Wine Cabinet/BarCabinet_Apt_01_Filled Variant.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Wine Cabinet/BarCabinet_Apt_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Wine Cabinet/BarCabinet_Apt_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Wine Cabinet/BarCabinet_Apt_02_Base.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Wine Cabinet/BarCabinet_Apt_02_Base.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Wine Cabinet/BarCabinet_Apt_02_Center.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Wine Cabinet/BarCabinet_Apt_02_Center.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Wine Cabinet/BarCabinet_Apt_02_CenterBase.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Wine Cabinet/BarCabinet_Apt_02_CenterBase.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Wine Cabinet/BarCabinet_Apt_02_CenterTower.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Wine Cabinet/BarCabinet_Apt_02_CenterTower.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Wine Cabinet/BarCabinet_Apt_02_Filled.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Wine Cabinet/BarCabinet_Apt_02_Filled.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Wine Cabinet/BarCabinet_Apt_02_Side.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Wine Cabinet/BarCabinet_Apt_02_Side.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Wine Cabinet/BarCabinet_Apt_02_Tower.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Wine Cabinet/BarCabinet_Apt_02_Tower.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Wine Cabinet/BarCabinet_Apt_03.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Wine Cabinet/BarCabinet_Apt_03.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Wine Cabinet/BarCabinet_Apt_03_Filled.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Wine Cabinet/BarCabinet_Apt_03_Filled.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Wine Cabinet/BarCabinet_Apt_04.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Wine Cabinet/BarCabinet_Apt_04.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Wine Cabinet/BarCabinet_Apt_04_Filled.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Furniture/Wine Cabinet/BarCabinet_Apt_04_Filled.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Art/Canvas_Nat_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Art/Canvas_Nat_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Art/Canvas_Nat_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Art/Canvas_Nat_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Art/Canvas_Nat_03.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Art/Canvas_Nat_03.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Art/Canvas_Nat_04.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Art/Canvas_Nat_04.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Art/Canvas_Nat_05.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Art/Canvas_Nat_05.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Art/Canvas_Nat_06.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Art/Canvas_Nat_06.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Art/Canvas_Nat_07.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Art/Canvas_Nat_07.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Art/Canvas_Nat_08.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Art/Canvas_Nat_08.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Art/Canvas_Painting_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Art/Canvas_Painting_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Art/Canvas_Painting_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Art/Canvas_Painting_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Art/Canvas_Painting_03.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Art/Canvas_Painting_03.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Art/Rug_Apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Art/Rug_Apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Art/Rug_Apt_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Art/Rug_Apt_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Art/Wall Wine Rack_Apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Art/Wall Wine Rack_Apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Art/Wall Wine Rack_Apt_01_Filled Variant.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Art/Wall Wine Rack_Apt_01_Filled Variant.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Art/WallArt_Apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Art/WallArt_Apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Art/WallArt_Apt_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Art/WallArt_Apt_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Art/WallArt_Apt_03.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Art/WallArt_Apt_03.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Art/WallArt_Apt_04.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Art/WallArt_Apt_04.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Bathroom/BathroomMat_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Bathroom/BathroomMat_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Bathroom/Shower_Faucet_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Bathroom/Shower_Faucet_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Bathroom/Shower_Handel_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Bathroom/Shower_Handel_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Bathroom/Shower_Head_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Bathroom/Shower_Head_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Bathroom/ToiletPaperHolder_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Bathroom/ToiletPaperHolder_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Bathroom/Toothbrush_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Bathroom/Toothbrush_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Bathroom/Toothbrush_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Bathroom/Toothbrush_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Bathroom/Toothbrush_03.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Bathroom/Toothbrush_03.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Bathroom/ToothbrushCup.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Bathroom/ToothbrushCup.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Bathroom/ToothbrushCup_Filled.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Bathroom/ToothbrushCup_Filled.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Bathroom/TowelRack_Apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Bathroom/TowelRack_Apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Bathroom/TowelRack_Apt_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Bathroom/TowelRack_Apt_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Electronics/Computer_apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Electronics/Computer_apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Electronics/GameConsole_Apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Electronics/GameConsole_Apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Electronics/GameController_Apt_01_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Electronics/GameController_Apt_01_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Electronics/GameController_Apt_01_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Electronics/GameController_Apt_01_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Electronics/KeyBoard_Apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Electronics/KeyBoard_Apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Electronics/Monitor_Apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Electronics/Monitor_Apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Electronics/Mouse_apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Electronics/Mouse_apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Electronics/Speaker Sub.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Electronics/Speaker Sub.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Electronics/SS_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Electronics/SS_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Electronics/SS_Stand_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Electronics/SS_Stand_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Electronics/TV_Apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Electronics/TV_Apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Kitchen/Blender_Apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Kitchen/Blender_Apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Kitchen/Bowl_Apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Kitchen/Bowl_Apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Kitchen/Bowl_Apt_01_Stacked.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Kitchen/Bowl_Apt_01_Stacked.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Kitchen/CoffeeMaker_Apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Kitchen/CoffeeMaker_Apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Kitchen/DrinkingGlass_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Kitchen/DrinkingGlass_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Kitchen/DrinkingGlass_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Kitchen/DrinkingGlass_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Kitchen/Plate_Apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Kitchen/Plate_Apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Kitchen/Plate_Apt_01_Stacked.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Kitchen/Plate_Apt_01_Stacked.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Kitchen/Plate_Apt_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Kitchen/Plate_Apt_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Kitchen/Plate_Apt_02_Stacked.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Kitchen/Plate_Apt_02_Stacked.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Kitchen/Toaster_Apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Kitchen/Toaster_Apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Lighting/Lamp_BR_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Lighting/Lamp_BR_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Lighting/Lamp_Ceiling_Apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Lighting/Lamp_Ceiling_Apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Lighting/Lamp_Ceiling_Apt_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Lighting/Lamp_Ceiling_Apt_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Lighting/Lamp_Ceiling_Apt_03.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Lighting/Lamp_Ceiling_Apt_03.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Lighting/Lamp_Ceiling_Apt_04.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Lighting/Lamp_Ceiling_Apt_04.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Lighting/Lamp_Ceiling_Apt_05.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Lighting/Lamp_Ceiling_Apt_05.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Lighting/Lamp_Floor_Apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Lighting/Lamp_Floor_Apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Lighting/Lamp_Floor_Apt_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Lighting/Lamp_Floor_Apt_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Lighting/Lamp_Floor_Apt_03.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Lighting/Lamp_Floor_Apt_03.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Lighting/Lamp_Table_Apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Lighting/Lamp_Table_Apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Lighting/Lamp_Table_Apt_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Lighting/Lamp_Table_Apt_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Lighting/Lamp_Wall_Apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Lighting/Lamp_Wall_Apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Lighting/Lamp_Wall_Apt_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Lighting/Lamp_Wall_Apt_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Misc/CandelSetting_apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Misc/CandelSetting_apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Misc/Chess_Board_Base.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Misc/Chess_Board_Base.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Misc/MirrorPlate.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Misc/MirrorPlate.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Misc/MirrorPlate_Filled Variant.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Misc/MirrorPlate_Filled Variant.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Misc/Trash_apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Misc/Trash_apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Misc/Vase_Apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Misc/Vase_Apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Misc/Vase_Apt_03.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Misc/Vase_Apt_03.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Misc/Wall_Mirror_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Misc/Wall_Mirror_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Misc/Wall_Mirror_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Misc/Wall_Mirror_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Misc/WelcomeMat_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Misc/WelcomeMat_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Sculptures/Mech_apt_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Sculptures/Mech_apt_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Sculptures/Sculpture_apt_01_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Sculptures/Sculpture_apt_01_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Sculptures/Sculpture_apt_01_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Sculptures/Sculpture_apt_01_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Sculptures/Sculpture_apt_01_03.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Sculptures/Sculpture_apt_01_03.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Sculptures/Sculpture_apt_01_04.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Sculptures/Sculpture_apt_01_04.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Sculptures/Sculpture_apt_01_05.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Sculptures/Sculpture_apt_01_05.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Sculptures/Sculpture_apt_02_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Sculptures/Sculpture_apt_02_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Sculptures/Sculpture_apt_02_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Sculptures/Sculpture_apt_02_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Sculptures/Sculpture_apt_02_03.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Sculptures/Sculpture_apt_02_03.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Sculptures/Sculpture_apt_02_04.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Sculptures/Sculpture_apt_02_04.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Sculptures/Sculpture_apt_02_05.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Sculptures/Sculpture_apt_02_05.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Wine Liquor Beer and Glassware - Sample/CorkScrew_01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Wine Liquor Beer and Glassware - Sample/CorkScrew_01.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Wine Liquor Beer and Glassware - Sample/CorkScrew_02.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Wine Liquor Beer and Glassware - Sample/CorkScrew_02.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Wine Liquor Beer and Glassware - Sample/wine bottle 04_Low Poly.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Wine Liquor Beer and Glassware - Sample/wine bottle 04_Low Poly.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Wine Liquor Beer and Glassware - Sample/wine thin glass Red Wine.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Wine Liquor Beer and Glassware - Sample/wine thin glass Red Wine.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Wine Liquor Beer and Glassware - Sample/wine thin glass White Wine.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Wine Liquor Beer and Glassware - Sample/wine thin glass White Wine.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Wine Liquor Beer and Glassware - Sample/wine thin glass.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Props/Wine Liquor Beer and Glassware - Sample/wine thin glass.prefab>) | No detectada |
| [Assets/Brick Project Studio/Apartment Kit/_Prefabs/Structures/Structure 01.prefab](<Assets/Brick Project Studio/Apartment Kit/_Prefabs/Structures/Structure 01.prefab>) | No detectada |

</details>

<details>
<summary>Characters — 4 prefabs</summary>

| Ruta exacta | Referencia de escena |
|---|---|
| [Assets/Characters/Prefabs/Courier_Bruno.prefab](<Assets/Characters/Prefabs/Courier_Bruno.prefab>) | Sí |
| [Assets/Characters/Prefabs/Courier_Luna.prefab](<Assets/Characters/Prefabs/Courier_Luna.prefab>) | Sí |
| [Assets/Characters/Prefabs/Courier_Mateo.prefab](<Assets/Characters/Prefabs/Courier_Mateo.prefab>) | Sí |
| [Assets/Characters/Prefabs/Courier_Sara.prefab](<Assets/Characters/Prefabs/Courier_Sara.prefab>) | Sí |

</details>

<details>
<summary>DenysAlmaral — 32 prefabs</summary>

| Ruta exacta | Referencia de escena |
|---|---|
| [Assets/DenysAlmaral/CityPeople/Demo_Scenes/Lights&Cameras/Camera.prefab](<Assets/DenysAlmaral/CityPeople/Demo_Scenes/Lights&Cameras/Camera.prefab>) | No detectada |
| [Assets/DenysAlmaral/CityPeople/Demo_Scenes/Lights&Cameras/DLight.prefab](<Assets/DenysAlmaral/CityPeople/Demo_Scenes/Lights&Cameras/DLight.prefab>) | No detectada |
| [Assets/DenysAlmaral/CityPeople/Demo_Scenes/Scripts/exporterRefs.prefab](<Assets/DenysAlmaral/CityPeople/Demo_Scenes/Scripts/exporterRefs.prefab>) | No detectada |
| [Assets/DenysAlmaral/CityPeople/Prefabs/city/casual_Female_G.prefab](<Assets/DenysAlmaral/CityPeople/Prefabs/city/casual_Female_G.prefab>) | Sí |
| [Assets/DenysAlmaral/CityPeople/Prefabs/city/casual_Male_G.prefab](<Assets/DenysAlmaral/CityPeople/Prefabs/city/casual_Male_G.prefab>) | Sí |
| [Assets/DenysAlmaral/CityPeople/Prefabs/disabilities/prostheticLeg_girl.prefab](<Assets/DenysAlmaral/CityPeople/Prefabs/disabilities/prostheticLeg_girl.prefab>) | Sí |
| [Assets/DenysAlmaral/CityPeople/Prefabs/downtown/casual_Female_K.prefab](<Assets/DenysAlmaral/CityPeople/Prefabs/downtown/casual_Female_K.prefab>) | Sí |
| [Assets/DenysAlmaral/CityPeople/Prefabs/downtown/casual_Male_K.prefab](<Assets/DenysAlmaral/CityPeople/Prefabs/downtown/casual_Male_K.prefab>) | Sí |
| [Assets/DenysAlmaral/CityPeople/Prefabs/elder/elder_Female_A.prefab](<Assets/DenysAlmaral/CityPeople/Prefabs/elder/elder_Female_A.prefab>) | Sí |
| [Assets/DenysAlmaral/CityPeople/Prefabs/little_kids/little_boy_B.prefab](<Assets/DenysAlmaral/CityPeople/Prefabs/little_kids/little_boy_B.prefab>) | Sí |
| [Assets/DenysAlmaral/CityPeople/Prefabs/professions/Doctor_Male_B.prefab](<Assets/DenysAlmaral/CityPeople/Prefabs/professions/Doctor_Male_B.prefab>) | Sí |
| [Assets/DenysAlmaral/CityPeople/Prefabs/professions/police_Female_A.prefab](<Assets/DenysAlmaral/CityPeople/Prefabs/professions/police_Female_A.prefab>) | Sí |
| [Assets/DenysAlmaral/CityPeople/Prefabs/PROPS/christmas/xmas_santa_hat.prefab](<Assets/DenysAlmaral/CityPeople/Prefabs/PROPS/christmas/xmas_santa_hat.prefab>) | No detectada |
| [Assets/DenysAlmaral/CityPeople/Prefabs/PROPS/dummy props/backdrop.prefab](<Assets/DenysAlmaral/CityPeople/Prefabs/PROPS/dummy props/backdrop.prefab>) | No detectada |
| [Assets/DenysAlmaral/CityPeople/Prefabs/PROPS/dummy props/building_block_A.prefab](<Assets/DenysAlmaral/CityPeople/Prefabs/PROPS/dummy props/building_block_A.prefab>) | No detectada |
| [Assets/DenysAlmaral/CityPeople/Prefabs/PROPS/dummy props/building_block_B.prefab](<Assets/DenysAlmaral/CityPeople/Prefabs/PROPS/dummy props/building_block_B.prefab>) | No detectada |
| [Assets/DenysAlmaral/CityPeople/Prefabs/PROPS/dummy props/building_block_C.prefab](<Assets/DenysAlmaral/CityPeople/Prefabs/PROPS/dummy props/building_block_C.prefab>) | No detectada |
| [Assets/DenysAlmaral/CityPeople/Prefabs/PROPS/dummy props/building_block_D.prefab](<Assets/DenysAlmaral/CityPeople/Prefabs/PROPS/dummy props/building_block_D.prefab>) | No detectada |
| [Assets/DenysAlmaral/CityPeople/Prefabs/PROPS/dummy props/dprop_bicycle.prefab](<Assets/DenysAlmaral/CityPeople/Prefabs/PROPS/dummy props/dprop_bicycle.prefab>) | No detectada |
| [Assets/DenysAlmaral/CityPeople/Prefabs/PROPS/dummy props/dprop_chair.prefab](<Assets/DenysAlmaral/CityPeople/Prefabs/PROPS/dummy props/dprop_chair.prefab>) | No detectada |
| [Assets/DenysAlmaral/CityPeople/Prefabs/PROPS/dummy props/dprop_plantPot.prefab](<Assets/DenysAlmaral/CityPeople/Prefabs/PROPS/dummy props/dprop_plantPot.prefab>) | No detectada |
| [Assets/DenysAlmaral/CityPeople/Prefabs/PROPS/dummy props/dprop_roundTable.prefab](<Assets/DenysAlmaral/CityPeople/Prefabs/PROPS/dummy props/dprop_roundTable.prefab>) | No detectada |
| [Assets/DenysAlmaral/CityPeople/Prefabs/PROPS/dummy props/dprop_streetSign.prefab](<Assets/DenysAlmaral/CityPeople/Prefabs/PROPS/dummy props/dprop_streetSign.prefab>) | No detectada |
| [Assets/DenysAlmaral/CityPeople/Prefabs/PROPS/dummy props/dprop_trashBin.prefab](<Assets/DenysAlmaral/CityPeople/Prefabs/PROPS/dummy props/dprop_trashBin.prefab>) | No detectada |
| [Assets/DenysAlmaral/CityPeople/Prefabs/PROPS/dummy props/plane_floor.prefab](<Assets/DenysAlmaral/CityPeople/Prefabs/PROPS/dummy props/plane_floor.prefab>) | No detectada |
| [Assets/DenysAlmaral/CityPeople/Prefabs/tools/tool_drill.prefab](<Assets/DenysAlmaral/CityPeople/Prefabs/tools/tool_drill.prefab>) | No detectada |
| [Assets/DenysAlmaral/CityPeople/Prefabs/tools/tool_hammer.prefab](<Assets/DenysAlmaral/CityPeople/Prefabs/tools/tool_hammer.prefab>) | No detectada |
| [Assets/DenysAlmaral/CityPeople/Prefabs/tools/tool_handSaw.prefab](<Assets/DenysAlmaral/CityPeople/Prefabs/tools/tool_handSaw.prefab>) | No detectada |
| [Assets/DenysAlmaral/CityPeople/Prefabs/tools/tool_pipewrench.prefab](<Assets/DenysAlmaral/CityPeople/Prefabs/tools/tool_pipewrench.prefab>) | No detectada |
| [Assets/DenysAlmaral/CityPeople/Prefabs/tools/tool_screwdriver.prefab](<Assets/DenysAlmaral/CityPeople/Prefabs/tools/tool_screwdriver.prefab>) | No detectada |
| [Assets/DenysAlmaral/CityPeople/Prefabs/tools/tool_wrench.prefab](<Assets/DenysAlmaral/CityPeople/Prefabs/tools/tool_wrench.prefab>) | No detectada |
| [Assets/DenysAlmaral/CityPeople/Prefabs/worker_Male_constructor_B.prefab](<Assets/DenysAlmaral/CityPeople/Prefabs/worker_Male_constructor_B.prefab>) | Sí |

</details>

<details>
<summary>FreeForkLift — 6 prefabs</summary>

| Ruta exacta | Referencia de escena |
|---|---|
| [Assets/FreeForkLift/Prefabs/Directional Light.prefab](<Assets/FreeForkLift/Prefabs/Directional Light.prefab>) | No detectada |
| [Assets/FreeForkLift/Prefabs/Forklift.prefab](<Assets/FreeForkLift/Prefabs/Forklift.prefab>) | Sí |
| [Assets/FreeForkLift/Prefabs/Main Camera.prefab](<Assets/FreeForkLift/Prefabs/Main Camera.prefab>) | No detectada |
| [Assets/FreeForkLift/Prefabs/NewYearGifts_R.prefab](<Assets/FreeForkLift/Prefabs/NewYearGifts_R.prefab>) | No detectada |
| [Assets/FreeForkLift/Prefabs/NewYearGifts_W.prefab](<Assets/FreeForkLift/Prefabs/NewYearGifts_W.prefab>) | No detectada |
| [Assets/FreeForkLift/Prefabs/PalletEmpty.prefab](<Assets/FreeForkLift/Prefabs/PalletEmpty.prefab>) | No detectada |

</details>

<details>
<summary>Game Assets — 7 prefabs</summary>

| Ruta exacta | Referencia de escena |
|---|---|
| [Assets/Game Assets/Aegis77/Cardboard Boxes/Prefabs/Box 1.prefab](<Assets/Game Assets/Aegis77/Cardboard Boxes/Prefabs/Box 1.prefab>) | No detectada |
| [Assets/Game Assets/Aegis77/Cardboard Boxes/Prefabs/Box 2.prefab](<Assets/Game Assets/Aegis77/Cardboard Boxes/Prefabs/Box 2.prefab>) | No detectada |
| [Assets/Game Assets/Aegis77/Cardboard Boxes/Prefabs/Box 3.prefab](<Assets/Game Assets/Aegis77/Cardboard Boxes/Prefabs/Box 3.prefab>) | No detectada |
| [Assets/Game Assets/Aegis77/Cardboard Boxes/Prefabs/Box 4.prefab](<Assets/Game Assets/Aegis77/Cardboard Boxes/Prefabs/Box 4.prefab>) | No detectada |
| [Assets/Game Assets/Aegis77/Cardboard Boxes/Prefabs/Box 5.prefab](<Assets/Game Assets/Aegis77/Cardboard Boxes/Prefabs/Box 5.prefab>) | Sí |
| [Assets/Game Assets/Aegis77/Cardboard Boxes/Prefabs/Flattened Box.prefab](<Assets/Game Assets/Aegis77/Cardboard Boxes/Prefabs/Flattened Box.prefab>) | No detectada |
| [Assets/Game Assets/Aegis77/Cardboard Boxes/Prefabs/Tube.prefab](<Assets/Game Assets/Aegis77/Cardboard Boxes/Prefabs/Tube.prefab>) | No detectada |

</details>

<details>
<summary>LowpolyBakersHouse — 2 prefabs</summary>

| Ruta exacta | Referencia de escena |
|---|---|
| [Assets/LowpolyBakersHouse/Prefabs/Baker_house.prefab](<Assets/LowpolyBakersHouse/Prefabs/Baker_house.prefab>) | Sí |
| [Assets/LowpolyBakersHouse/Prefabs/Barrel.prefab](<Assets/LowpolyBakersHouse/Prefabs/Barrel.prefab>) | Sí |

</details>

<details>
<summary>Mirror — 115 prefabs</summary>

| Ruta exacta | Referencia de escena |
|---|---|
| [Assets/Mirror/Components/Profiling/Prefabs/BandwidthGraph.prefab](<Assets/Mirror/Components/Profiling/Prefabs/BandwidthGraph.prefab>) | No detectada |
| [Assets/Mirror/Components/Profiling/Prefabs/FPSMinMaxAvg.prefab](<Assets/Mirror/Components/Profiling/Prefabs/FPSMinMaxAvg.prefab>) | No detectada |
| [Assets/Mirror/Components/Profiling/Prefabs/GraphCanvas.prefab](<Assets/Mirror/Components/Profiling/Prefabs/GraphCanvas.prefab>) | No detectada |
| [Assets/Mirror/Components/Profiling/Prefabs/NetworkGraph.prefab](<Assets/Mirror/Components/Profiling/Prefabs/NetworkGraph.prefab>) | No detectada |
| [Assets/Mirror/Components/Profiling/Prefabs/PingGraph.prefab](<Assets/Mirror/Components/Profiling/Prefabs/PingGraph.prefab>) | No detectada |
| [Assets/Mirror/Examples/_Common/Controllers/FlyerController/FlyerControllerUI.prefab](<Assets/Mirror/Examples/_Common/Controllers/FlyerController/FlyerControllerUI.prefab>) | No detectada |
| [Assets/Mirror/Examples/_Common/Controllers/PlayerController/PlayerControllerUI.prefab](<Assets/Mirror/Examples/_Common/Controllers/PlayerController/PlayerControllerUI.prefab>) | No detectada |
| [Assets/Mirror/Examples/_Common/Controllers/PlayerControllerRB/PlayerControllerRBUI.prefab](<Assets/Mirror/Examples/_Common/Controllers/PlayerControllerRB/PlayerControllerRBUI.prefab>) | No detectada |
| [Assets/Mirror/Examples/_Common/Controllers/TankController/TankControllerUI.prefab](<Assets/Mirror/Examples/_Common/Controllers/TankController/TankControllerUI.prefab>) | No detectada |
| [Assets/Mirror/Examples/_Common/Controllers/TankController/TurretUI.prefab](<Assets/Mirror/Examples/_Common/Controllers/TankController/TurretUI.prefab>) | No detectada |
| [Assets/Mirror/Examples/_Common/Projectiles/TankProjectile/TankProjectile.prefab](<Assets/Mirror/Examples/_Common/Projectiles/TankProjectile/TankProjectile.prefab>) | No detectada |
| [Assets/Mirror/Examples/_Common/RobotKyle/Robot Kyle.prefab](<Assets/Mirror/Examples/_Common/RobotKyle/Robot Kyle.prefab>) | No detectada |
| [Assets/Mirror/Examples/_Common/Scripts/CanvasNetworkManagerHUD/CanvasNetworkManagerHUD.prefab](<Assets/Mirror/Examples/_Common/Scripts/CanvasNetworkManagerHUD/CanvasNetworkManagerHUD.prefab>) | No detectada |
| [Assets/Mirror/Examples/_Common/Scripts/PhysicsSimulator/PhysicsSimulator.prefab](<Assets/Mirror/Examples/_Common/Scripts/PhysicsSimulator/PhysicsSimulator.prefab>) | No detectada |
| [Assets/Mirror/Examples/_Common/TankModel/BasePrefab.prefab](<Assets/Mirror/Examples/_Common/TankModel/BasePrefab.prefab>) | No detectada |
| [Assets/Mirror/Examples/AdditiveLevels/Prefabs/Cube.prefab](<Assets/Mirror/Examples/AdditiveLevels/Prefabs/Cube.prefab>) | No detectada |
| [Assets/Mirror/Examples/AdditiveLevels/Prefabs/Plane.prefab](<Assets/Mirror/Examples/AdditiveLevels/Prefabs/Plane.prefab>) | No detectada |
| [Assets/Mirror/Examples/AdditiveLevels/Prefabs/PlayerReliable.prefab](<Assets/Mirror/Examples/AdditiveLevels/Prefabs/PlayerReliable.prefab>) | No detectada |
| [Assets/Mirror/Examples/AdditiveLevels/Prefabs/PlayerUnreliable.prefab](<Assets/Mirror/Examples/AdditiveLevels/Prefabs/PlayerUnreliable.prefab>) | No detectada |
| [Assets/Mirror/Examples/AdditiveLevels/Prefabs/Portal.prefab](<Assets/Mirror/Examples/AdditiveLevels/Prefabs/Portal.prefab>) | No detectada |
| [Assets/Mirror/Examples/AdditiveLevels/Prefabs/Sphere.prefab](<Assets/Mirror/Examples/AdditiveLevels/Prefabs/Sphere.prefab>) | No detectada |
| [Assets/Mirror/Examples/AdditiveLevels/Prefabs/StartPoint.prefab](<Assets/Mirror/Examples/AdditiveLevels/Prefabs/StartPoint.prefab>) | No detectada |
| [Assets/Mirror/Examples/AdditiveScenes/Prefabs/Capsule.prefab](<Assets/Mirror/Examples/AdditiveScenes/Prefabs/Capsule.prefab>) | No detectada |
| [Assets/Mirror/Examples/AdditiveScenes/Prefabs/Cube.prefab](<Assets/Mirror/Examples/AdditiveScenes/Prefabs/Cube.prefab>) | No detectada |
| [Assets/Mirror/Examples/AdditiveScenes/Prefabs/Cylinder.prefab](<Assets/Mirror/Examples/AdditiveScenes/Prefabs/Cylinder.prefab>) | No detectada |
| [Assets/Mirror/Examples/AdditiveScenes/Prefabs/PlayerReliable.prefab](<Assets/Mirror/Examples/AdditiveScenes/Prefabs/PlayerReliable.prefab>) | No detectada |
| [Assets/Mirror/Examples/AdditiveScenes/Prefabs/PlayerUnreliable.prefab](<Assets/Mirror/Examples/AdditiveScenes/Prefabs/PlayerUnreliable.prefab>) | No detectada |
| [Assets/Mirror/Examples/AdditiveScenes/Prefabs/Sphere.prefab](<Assets/Mirror/Examples/AdditiveScenes/Prefabs/Sphere.prefab>) | No detectada |
| [Assets/Mirror/Examples/AdditiveScenes/Prefabs/Tank.prefab](<Assets/Mirror/Examples/AdditiveScenes/Prefabs/Tank.prefab>) | No detectada |
| [Assets/Mirror/Examples/AdditiveScenes/Prefabs/Zone.prefab](<Assets/Mirror/Examples/AdditiveScenes/Prefabs/Zone.prefab>) | No detectada |
| [Assets/Mirror/Examples/AutoLANClientController/Prefabs/PlayerController.prefab](<Assets/Mirror/Examples/AutoLANClientController/Prefabs/PlayerController.prefab>) | No detectada |
| [Assets/Mirror/Examples/Basic/Prefabs/Player.prefab](<Assets/Mirror/Examples/Basic/Prefabs/Player.prefab>) | No detectada |
| [Assets/Mirror/Examples/Basic/Prefabs/PlayerUI.prefab](<Assets/Mirror/Examples/Basic/Prefabs/PlayerUI.prefab>) | No detectada |
| [Assets/Mirror/Examples/Benchmark/Prefabs/Monster.prefab](<Assets/Mirror/Examples/Benchmark/Prefabs/Monster.prefab>) | No detectada |
| [Assets/Mirror/Examples/Benchmark/Prefabs/Player.prefab](<Assets/Mirror/Examples/Benchmark/Prefabs/Player.prefab>) | No detectada |
| [Assets/Mirror/Examples/BenchmarkIdle/Npc.prefab](<Assets/Mirror/Examples/BenchmarkIdle/Npc.prefab>) | No detectada |
| [Assets/Mirror/Examples/BenchmarkIdle/Player.prefab](<Assets/Mirror/Examples/BenchmarkIdle/Player.prefab>) | No detectada |
| [Assets/Mirror/Examples/BenchmarkPrediction/PlayerSpectator.prefab](<Assets/Mirror/Examples/BenchmarkPrediction/PlayerSpectator.prefab>) | No detectada |
| [Assets/Mirror/Examples/BenchmarkPrediction/PredictedBall.prefab](<Assets/Mirror/Examples/BenchmarkPrediction/PredictedBall.prefab>) | No detectada |
| [Assets/Mirror/Examples/BenchmarkStinkySteak/Dependencies/netcode-benchmarker-util/Runtime/Prefabs/BaseGUIGame.prefab](<Assets/Mirror/Examples/BenchmarkStinkySteak/Dependencies/netcode-benchmarker-util/Runtime/Prefabs/BaseGUIGame.prefab>) | No detectada |
| [Assets/Mirror/Examples/BenchmarkStinkySteak/Prefabs/GUIGame.prefab](<Assets/Mirror/Examples/BenchmarkStinkySteak/Prefabs/GUIGame.prefab>) | No detectada |
| [Assets/Mirror/Examples/BenchmarkStinkySteak/Prefabs/NetworkManager.prefab](<Assets/Mirror/Examples/BenchmarkStinkySteak/Prefabs/NetworkManager.prefab>) | No detectada |
| [Assets/Mirror/Examples/BenchmarkStinkySteak/Prefabs/PlayerDummy.prefab](<Assets/Mirror/Examples/BenchmarkStinkySteak/Prefabs/PlayerDummy.prefab>) | No detectada |
| [Assets/Mirror/Examples/BenchmarkStinkySteak/Prefabs/SphereMoveAllAxis.prefab](<Assets/Mirror/Examples/BenchmarkStinkySteak/Prefabs/SphereMoveAllAxis.prefab>) | No detectada |
| [Assets/Mirror/Examples/BenchmarkStinkySteak/Prefabs/SphereMoveWander.prefab](<Assets/Mirror/Examples/BenchmarkStinkySteak/Prefabs/SphereMoveWander.prefab>) | No detectada |
| [Assets/Mirror/Examples/BenchmarkStinkySteak/Prefabs/SphereMoveY.prefab](<Assets/Mirror/Examples/BenchmarkStinkySteak/Prefabs/SphereMoveY.prefab>) | No detectada |
| [Assets/Mirror/Examples/Billiards/Ball/Red.prefab](<Assets/Mirror/Examples/Billiards/Ball/Red.prefab>) | No detectada |
| [Assets/Mirror/Examples/Billiards/Ball/White.prefab](<Assets/Mirror/Examples/Billiards/Ball/White.prefab>) | No detectada |
| [Assets/Mirror/Examples/Billiards/Player.prefab](<Assets/Mirror/Examples/Billiards/Player.prefab>) | No detectada |
| [Assets/Mirror/Examples/Billiards/Table/Billiard Table.prefab](<Assets/Mirror/Examples/Billiards/Table/Billiard Table.prefab>) | No detectada |
| [Assets/Mirror/Examples/BilliardsPredicted/Ball/RedPredicted.prefab](<Assets/Mirror/Examples/BilliardsPredicted/Ball/RedPredicted.prefab>) | No detectada |
| [Assets/Mirror/Examples/BilliardsPredicted/Ball/WhitePredicted.prefab](<Assets/Mirror/Examples/BilliardsPredicted/Ball/WhitePredicted.prefab>) | No detectada |
| [Assets/Mirror/Examples/BilliardsPredicted/Player/PlayerPredicted.prefab](<Assets/Mirror/Examples/BilliardsPredicted/Player/PlayerPredicted.prefab>) | No detectada |
| [Assets/Mirror/Examples/CCU/Monster.prefab](<Assets/Mirror/Examples/CCU/Monster.prefab>) | No detectada |
| [Assets/Mirror/Examples/CCU/Player.prefab](<Assets/Mirror/Examples/CCU/Player.prefab>) | No detectada |
| [Assets/Mirror/Examples/CharacterSelection/Prefabs/CharacterData.prefab](<Assets/Mirror/Examples/CharacterSelection/Prefabs/CharacterData.prefab>) | No detectada |
| [Assets/Mirror/Examples/CharacterSelection/Prefabs/Characters/CharacterAssault.prefab](<Assets/Mirror/Examples/CharacterSelection/Prefabs/Characters/CharacterAssault.prefab>) | No detectada |
| [Assets/Mirror/Examples/CharacterSelection/Prefabs/Characters/CharacterHeavy.prefab](<Assets/Mirror/Examples/CharacterSelection/Prefabs/Characters/CharacterHeavy.prefab>) | No detectada |
| [Assets/Mirror/Examples/CharacterSelection/Prefabs/Characters/CharacterMedic.prefab](<Assets/Mirror/Examples/CharacterSelection/Prefabs/Characters/CharacterMedic.prefab>) | No detectada |
| [Assets/Mirror/Examples/CharacterSelection/Prefabs/CharacterSelection.prefab](<Assets/Mirror/Examples/CharacterSelection/Prefabs/CharacterSelection.prefab>) | No detectada |
| [Assets/Mirror/Examples/CharacterSelection/Prefabs/PlayerEmpty.prefab](<Assets/Mirror/Examples/CharacterSelection/Prefabs/PlayerEmpty.prefab>) | No detectada |
| [Assets/Mirror/Examples/Chat/Prefabs/Player.prefab](<Assets/Mirror/Examples/Chat/Prefabs/Player.prefab>) | No detectada |
| [Assets/Mirror/Examples/CouchCoop/Prefabs/CouchPlayer.prefab](<Assets/Mirror/Examples/CouchCoop/Prefabs/CouchPlayer.prefab>) | No detectada |
| [Assets/Mirror/Examples/CouchCoop/Prefabs/CouchPlayerManager.prefab](<Assets/Mirror/Examples/CouchCoop/Prefabs/CouchPlayerManager.prefab>) | No detectada |
| [Assets/Mirror/Examples/Discovery/Prefabs/Player.prefab](<Assets/Mirror/Examples/Discovery/Prefabs/Player.prefab>) | No detectada |
| [Assets/Mirror/Examples/EdgegapLobby/Prefabs/LobbyUI.prefab](<Assets/Mirror/Examples/EdgegapLobby/Prefabs/LobbyUI.prefab>) | No detectada |
| [Assets/Mirror/Examples/EdgegapLobby/Prefabs/LobbyUIEntry.prefab](<Assets/Mirror/Examples/EdgegapLobby/Prefabs/LobbyUIEntry.prefab>) | No detectada |
| [Assets/Mirror/Examples/HexSpatialHash/Prefabs/Hex2DPlayer.prefab](<Assets/Mirror/Examples/HexSpatialHash/Prefabs/Hex2DPlayer.prefab>) | No detectada |
| [Assets/Mirror/Examples/HexSpatialHash/Prefabs/Hex3DPlayer.prefab](<Assets/Mirror/Examples/HexSpatialHash/Prefabs/Hex3DPlayer.prefab>) | No detectada |
| [Assets/Mirror/Examples/HexSpatialHash/Prefabs/SpawnPrefab.prefab](<Assets/Mirror/Examples/HexSpatialHash/Prefabs/SpawnPrefab.prefab>) | No detectada |
| [Assets/Mirror/Examples/MultipleAdditiveScenes/Prefabs/Icosphere.prefab](<Assets/Mirror/Examples/MultipleAdditiveScenes/Prefabs/Icosphere.prefab>) | No detectada |
| [Assets/Mirror/Examples/MultipleAdditiveScenes/Prefabs/PlayerReliable.prefab](<Assets/Mirror/Examples/MultipleAdditiveScenes/Prefabs/PlayerReliable.prefab>) | No detectada |
| [Assets/Mirror/Examples/MultipleAdditiveScenes/Prefabs/PlayerUnreliable.prefab](<Assets/Mirror/Examples/MultipleAdditiveScenes/Prefabs/PlayerUnreliable.prefab>) | No detectada |
| [Assets/Mirror/Examples/MultipleAdditiveScenes/Prefabs/Reward.prefab](<Assets/Mirror/Examples/MultipleAdditiveScenes/Prefabs/Reward.prefab>) | No detectada |
| [Assets/Mirror/Examples/MultipleMatches/Prefabs/CellGUI.prefab](<Assets/Mirror/Examples/MultipleMatches/Prefabs/CellGUI.prefab>) | No detectada |
| [Assets/Mirror/Examples/MultipleMatches/Prefabs/MatchController.prefab](<Assets/Mirror/Examples/MultipleMatches/Prefabs/MatchController.prefab>) | No detectada |
| [Assets/Mirror/Examples/MultipleMatches/Prefabs/MatchGUI.prefab](<Assets/Mirror/Examples/MultipleMatches/Prefabs/MatchGUI.prefab>) | No detectada |
| [Assets/Mirror/Examples/MultipleMatches/Prefabs/MatchPlayer.prefab](<Assets/Mirror/Examples/MultipleMatches/Prefabs/MatchPlayer.prefab>) | No detectada |
| [Assets/Mirror/Examples/MultipleMatches/Prefabs/PlayerGUI.prefab](<Assets/Mirror/Examples/MultipleMatches/Prefabs/PlayerGUI.prefab>) | No detectada |
| [Assets/Mirror/Examples/PickupsDropsChilds/Prefabs/Ball.prefab](<Assets/Mirror/Examples/PickupsDropsChilds/Prefabs/Ball.prefab>) | No detectada |
| [Assets/Mirror/Examples/PickupsDropsChilds/Prefabs/Bat.prefab](<Assets/Mirror/Examples/PickupsDropsChilds/Prefabs/Bat.prefab>) | No detectada |
| [Assets/Mirror/Examples/PickupsDropsChilds/Prefabs/Box.prefab](<Assets/Mirror/Examples/PickupsDropsChilds/Prefabs/Box.prefab>) | No detectada |
| [Assets/Mirror/Examples/PickupsDropsChilds/Prefabs/Custom Robot Kyle.prefab](<Assets/Mirror/Examples/PickupsDropsChilds/Prefabs/Custom Robot Kyle.prefab>) | No detectada |
| [Assets/Mirror/Examples/PickupsDropsChilds/Prefabs/Player.prefab](<Assets/Mirror/Examples/PickupsDropsChilds/Prefabs/Player.prefab>) | No detectada |
| [Assets/Mirror/Examples/PickupsDropsChilds/Prefabs/SceneObject.prefab](<Assets/Mirror/Examples/PickupsDropsChilds/Prefabs/SceneObject.prefab>) | No detectada |
| [Assets/Mirror/Examples/PlayerTest/PlayerHybrid.prefab](<Assets/Mirror/Examples/PlayerTest/PlayerHybrid.prefab>) | No detectada |
| [Assets/Mirror/Examples/PlayerTest/PlayerRBHybrid.prefab](<Assets/Mirror/Examples/PlayerTest/PlayerRBHybrid.prefab>) | No detectada |
| [Assets/Mirror/Examples/PlayerTest/PlayerRBReliable.prefab](<Assets/Mirror/Examples/PlayerTest/PlayerRBReliable.prefab>) | No detectada |
| [Assets/Mirror/Examples/PlayerTest/PlayerRBUnreliable.prefab](<Assets/Mirror/Examples/PlayerTest/PlayerRBUnreliable.prefab>) | No detectada |
| [Assets/Mirror/Examples/PlayerTest/PlayerReliable.prefab](<Assets/Mirror/Examples/PlayerTest/PlayerReliable.prefab>) | No detectada |
| [Assets/Mirror/Examples/PlayerTest/PlayerUnreliable.prefab](<Assets/Mirror/Examples/PlayerTest/PlayerUnreliable.prefab>) | No detectada |
| [Assets/Mirror/Examples/PlayerTest/TankHybrid.prefab](<Assets/Mirror/Examples/PlayerTest/TankHybrid.prefab>) | No detectada |
| [Assets/Mirror/Examples/PlayerTest/TankReliable.prefab](<Assets/Mirror/Examples/PlayerTest/TankReliable.prefab>) | No detectada |
| [Assets/Mirror/Examples/PlayerTest/TankUnreliable.prefab](<Assets/Mirror/Examples/PlayerTest/TankUnreliable.prefab>) | No detectada |
| [Assets/Mirror/Examples/Pong/Prefabs/Ball.prefab](<Assets/Mirror/Examples/Pong/Prefabs/Ball.prefab>) | No detectada |
| [Assets/Mirror/Examples/Pong/Prefabs/Racket.prefab](<Assets/Mirror/Examples/Pong/Prefabs/Racket.prefab>) | No detectada |
| [Assets/Mirror/Examples/RigidbodyBenchmark/Prefabs/Player Ball.prefab](<Assets/Mirror/Examples/RigidbodyBenchmark/Prefabs/Player Ball.prefab>) | No detectada |
| [Assets/Mirror/Examples/RigidbodyBenchmark/Prefabs/Server Ball.prefab](<Assets/Mirror/Examples/RigidbodyBenchmark/Prefabs/Server Ball.prefab>) | No detectada |
| [Assets/Mirror/Examples/RigidbodyPhysics/Prefabs/Player Ball.prefab](<Assets/Mirror/Examples/RigidbodyPhysics/Prefabs/Player Ball.prefab>) | No detectada |
| [Assets/Mirror/Examples/Room/Prefabs/GamePlayerReliable.prefab](<Assets/Mirror/Examples/Room/Prefabs/GamePlayerReliable.prefab>) | No detectada |
| [Assets/Mirror/Examples/Room/Prefabs/GamePlayerUnreliable.prefab](<Assets/Mirror/Examples/Room/Prefabs/GamePlayerUnreliable.prefab>) | No detectada |
| [Assets/Mirror/Examples/Room/Prefabs/Reward.prefab](<Assets/Mirror/Examples/Room/Prefabs/Reward.prefab>) | No detectada |
| [Assets/Mirror/Examples/Room/Prefabs/RoomPlayer.prefab](<Assets/Mirror/Examples/Room/Prefabs/RoomPlayer.prefab>) | No detectada |
| [Assets/Mirror/Examples/StackedPrediction/PlayerSpectator.prefab](<Assets/Mirror/Examples/StackedPrediction/PlayerSpectator.prefab>) | No detectada |
| [Assets/Mirror/Examples/StackedPrediction/PredictedCube.prefab](<Assets/Mirror/Examples/StackedPrediction/PredictedCube.prefab>) | No detectada |
| [Assets/Mirror/Examples/SyncDirection/Player.prefab](<Assets/Mirror/Examples/SyncDirection/Player.prefab>) | No detectada |
| [Assets/Mirror/Examples/Tanks/Prefabs/Projectile.prefab](<Assets/Mirror/Examples/Tanks/Prefabs/Projectile.prefab>) | No detectada |
| [Assets/Mirror/Examples/Tanks/Prefabs/Tank.prefab](<Assets/Mirror/Examples/Tanks/Prefabs/Tank.prefab>) | No detectada |
| [Assets/Mirror/Examples/TankTheftAuto/Prefabs/PlayerReliable.prefab](<Assets/Mirror/Examples/TankTheftAuto/Prefabs/PlayerReliable.prefab>) | No detectada |
| [Assets/Mirror/Examples/TankTheftAuto/Prefabs/PlayerUnreliable.prefab](<Assets/Mirror/Examples/TankTheftAuto/Prefabs/PlayerUnreliable.prefab>) | No detectada |
| [Assets/Mirror/Examples/TankTheftAuto/Prefabs/TankReliable.prefab](<Assets/Mirror/Examples/TankTheftAuto/Prefabs/TankReliable.prefab>) | No detectada |
| [Assets/Mirror/Examples/TankTheftAuto/Prefabs/TankUnreliable.prefab](<Assets/Mirror/Examples/TankTheftAuto/Prefabs/TankUnreliable.prefab>) | No detectada |
| [Assets/Mirror/Examples/TopDownShooter/Prefabs/DeathSplatter.prefab](<Assets/Mirror/Examples/TopDownShooter/Prefabs/DeathSplatter.prefab>) | No detectada |
| [Assets/Mirror/Examples/TopDownShooter/Prefabs/EnemyPrefab.prefab](<Assets/Mirror/Examples/TopDownShooter/Prefabs/EnemyPrefab.prefab>) | No detectada |
| [Assets/Mirror/Examples/TopDownShooter/Prefabs/PlayerPrefab.prefab](<Assets/Mirror/Examples/TopDownShooter/Prefabs/PlayerPrefab.prefab>) | No detectada |

</details>

<details>
<summary>Prefabs — 7 prefabs</summary>

| Ruta exacta | Referencia de escena |
|---|---|
| [Assets/Prefabs/Casa_Barrio_01.prefab](<Assets/Prefabs/Casa_Barrio_01.prefab>) | Sí |
| [Assets/Prefabs/Casa_Barrio_02.prefab](<Assets/Prefabs/Casa_Barrio_02.prefab>) | Sí |
| [Assets/Prefabs/Casa_Barrio_03.prefab](<Assets/Prefabs/Casa_Barrio_03.prefab>) | Sí |
| [Assets/Prefabs/Depot_Mensajeria.prefab](<Assets/Prefabs/Depot_Mensajeria.prefab>) | No detectada |
| [Assets/Prefabs/Edificio_Correo_Alterno.prefab](<Assets/Prefabs/Edificio_Correo_Alterno.prefab>) | No detectada |
| [Assets/Prefabs/Networking/RepartoRoomPlayer.prefab](<Assets/Prefabs/Networking/RepartoRoomPlayer.prefab>) | Sí |
| [Assets/Prefabs/ZonaIndustrial/Forklift_Parked.prefab](<Assets/Prefabs/ZonaIndustrial/Forklift_Parked.prefab>) | Sí |

</details>

<details>
<summary>RPG_FPS_game_assets_industrial — 134 prefabs</summary>

| Ruta exacta | Referencia de escena |
|---|---|
| [Assets/RPG_FPS_game_assets_industrial/Barrels/Barrel_v1/Barrel_v1_LD1.prefab](<Assets/RPG_FPS_game_assets_industrial/Barrels/Barrel_v1/Barrel_v1_LD1.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Barrels/Barrel_v1/Barrel_v1_LD2.prefab](<Assets/RPG_FPS_game_assets_industrial/Barrels/Barrel_v1/Barrel_v1_LD2.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Barrels/Barrel_v1/Barrel_v1_LD3.prefab](<Assets/RPG_FPS_game_assets_industrial/Barrels/Barrel_v1/Barrel_v1_LD3.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Barrels/Barrel_v2/Barrel_v2_quadro.prefab](<Assets/RPG_FPS_game_assets_industrial/Barrels/Barrel_v2/Barrel_v2_quadro.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Barrels/Barrel_v2/Barrel_v2_single.prefab](<Assets/RPG_FPS_game_assets_industrial/Barrels/Barrel_v2/Barrel_v2_single.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Barrels/Barrel_v3/Barrel_v3_quadro.prefab](<Assets/RPG_FPS_game_assets_industrial/Barrels/Barrel_v3/Barrel_v3_quadro.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Barrels/Barrel_v3/Barrel_v3_single.prefab](<Assets/RPG_FPS_game_assets_industrial/Barrels/Barrel_v3/Barrel_v3_single.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Boxes/Wooden_box_v1/Wooden_box_v1_LD1.prefab](<Assets/RPG_FPS_game_assets_industrial/Boxes/Wooden_box_v1/Wooden_box_v1_LD1.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Boxes/Wooden_box_v1/Wooden_box_v1_LD1square.prefab](<Assets/RPG_FPS_game_assets_industrial/Boxes/Wooden_box_v1/Wooden_box_v1_LD1square.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Boxes/Wooden_box_v1/Wooden_box_v1_LD2.prefab](<Assets/RPG_FPS_game_assets_industrial/Boxes/Wooden_box_v1/Wooden_box_v1_LD2.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Boxes/Wooden_box_v1/Wooden_box_v1_LD2square.prefab](<Assets/RPG_FPS_game_assets_industrial/Boxes/Wooden_box_v1/Wooden_box_v1_LD2square.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v1/Hangar_v1_full.prefab](<Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v1/Hangar_v1_full.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v1/Hangar_v1_half.prefab](<Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v1/Hangar_v1_half.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v2/Hangar_v2.prefab](<Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v2/Hangar_v2.prefab>) | Sí |
| [Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v2/Hangar_v2_1.prefab](<Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v2/Hangar_v2_1.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v2/Hangar_v2_2.prefab](<Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v2/Hangar_v2_2.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v2/Hangar_v2_3.prefab](<Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v2/Hangar_v2_3.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v2/Hangar_v2_4.prefab](<Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v2/Hangar_v2_4.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v2/Hangar_v2_5.prefab](<Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v2/Hangar_v2_5.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v2/Hangar_v2_6.prefab](<Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v2/Hangar_v2_6.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v2/Hangar_v2_7.prefab](<Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v2/Hangar_v2_7.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v2/Hangar_v2_basic.prefab](<Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v2/Hangar_v2_basic.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v2/Hangar_v2_outbuilding.prefab](<Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v2/Hangar_v2_outbuilding.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v2/Hangar_v2_outbuilding1.prefab](<Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v2/Hangar_v2_outbuilding1.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v2/Hangar_v2_outbuilding2.prefab](<Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v2/Hangar_v2_outbuilding2.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v2/Hangar_v2_outbuilding3.prefab](<Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v2/Hangar_v2_outbuilding3.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v3/Hangar_v3.prefab](<Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v3/Hangar_v3.prefab>) | Sí |
| [Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v3/Hangar_v3_basic.prefab](<Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v3/Hangar_v3_basic.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v3/Hangar_v3_outbuilding_1.prefab](<Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v3/Hangar_v3_outbuilding_1.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v3/Hangar_v3_outbuilding_2.prefab](<Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v3/Hangar_v3_outbuilding_2.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v4/Hangar_v4.prefab](<Assets/RPG_FPS_game_assets_industrial/Buildings/Industrial/Hangars/Hangar_v4/Hangar_v4.prefab>) | Sí |
| [Assets/RPG_FPS_game_assets_industrial/Containers/Cargo_container_v1/Cargo_container_v1_LD1close.prefab](<Assets/RPG_FPS_game_assets_industrial/Containers/Cargo_container_v1/Cargo_container_v1_LD1close.prefab>) | Sí |
| [Assets/RPG_FPS_game_assets_industrial/Containers/Cargo_container_v1/Cargo_container_v1_LD1doorL.prefab](<Assets/RPG_FPS_game_assets_industrial/Containers/Cargo_container_v1/Cargo_container_v1_LD1doorL.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Containers/Cargo_container_v1/Cargo_container_v1_LD1doorR.prefab](<Assets/RPG_FPS_game_assets_industrial/Containers/Cargo_container_v1/Cargo_container_v1_LD1doorR.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Containers/Cargo_container_v1/Cargo_container_v1_LD1open.prefab](<Assets/RPG_FPS_game_assets_industrial/Containers/Cargo_container_v1/Cargo_container_v1_LD1open.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Containers/Cargo_container_v1/Cargo_container_v1_LD1through.prefab](<Assets/RPG_FPS_game_assets_industrial/Containers/Cargo_container_v1/Cargo_container_v1_LD1through.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Containers/Cargo_container_v1/Cargo_container_v1_LD2close.prefab](<Assets/RPG_FPS_game_assets_industrial/Containers/Cargo_container_v1/Cargo_container_v1_LD2close.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Containers/Cargo_container_v1/Cargo_container_v1_LD2open.prefab](<Assets/RPG_FPS_game_assets_industrial/Containers/Cargo_container_v1/Cargo_container_v1_LD2open.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Containers/Cargo_container_v1/Cargo_container_v1_LD2through.prefab](<Assets/RPG_FPS_game_assets_industrial/Containers/Cargo_container_v1/Cargo_container_v1_LD2through.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Dumpsters/Dumpsters_v1/Dumpsters_v1_empty.prefab](<Assets/RPG_FPS_game_assets_industrial/Dumpsters/Dumpsters_v1/Dumpsters_v1_empty.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Dumpsters/Dumpsters_v1/Dumpsters_v1_garbadge.prefab](<Assets/RPG_FPS_game_assets_industrial/Dumpsters/Dumpsters_v1/Dumpsters_v1_garbadge.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/Concrete_fence_v1/Concrete_fence_v1_c1.prefab](<Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/Concrete_fence_v1/Concrete_fence_v1_c1.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/Concrete_fence_v1/Concrete_fence_v1_c2.prefab](<Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/Concrete_fence_v1/Concrete_fence_v1_c2.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/Concrete_fence_v1/Concrete_fence_v1_c3.prefab](<Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/Concrete_fence_v1/Concrete_fence_v1_c3.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/Concrete_fence_v1/Concrete_fence_v1_c4.prefab](<Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/Concrete_fence_v1/Concrete_fence_v1_c4.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/Concrete_fence_v1/Concrete_fence_v1_column.prefab](<Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/Concrete_fence_v1/Concrete_fence_v1_column.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/Concrete_fence_v1/Concrete_fence_v1_L1.prefab](<Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/Concrete_fence_v1/Concrete_fence_v1_L1.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/Concrete_fence_v1/Concrete_fence_v1_L2.prefab](<Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/Concrete_fence_v1/Concrete_fence_v1_L2.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/Concrete_fence_v1/Concrete_fence_v1_s1.prefab](<Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/Concrete_fence_v1/Concrete_fence_v1_s1.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/Concrete_fence_v1/Concrete_fence_v1_s2.prefab](<Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/Concrete_fence_v1/Concrete_fence_v1_s2.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/Concrete_fence_v1/Concrete_fence_v1_wall_set_v1.prefab](<Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/Concrete_fence_v1/Concrete_fence_v1_wall_set_v1.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/Concrete_fence_v1/Concrete_fence_v1_wall_set_v2.prefab](<Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/Concrete_fence_v1/Concrete_fence_v1_wall_set_v2.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/Concrete_fence_v2/Concrete_fence_v2_end.prefab](<Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/Concrete_fence_v2/Concrete_fence_v2_end.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/Concrete_fence_v2/Concrete_fence_v2_Gate.prefab](<Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/Concrete_fence_v2/Concrete_fence_v2_Gate.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/Concrete_fence_v2/Concrete_fence_v2_L.prefab](<Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/Concrete_fence_v2/Concrete_fence_v2_L.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/Concrete_fence_v2/Concrete_fence_v2_S.prefab](<Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/Concrete_fence_v2/Concrete_fence_v2_S.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/Concrete_fence_v2/Concrete_fence_v2_S_half.prefab](<Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/Concrete_fence_v2/Concrete_fence_v2_S_half.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/UNIConcrete_fences/UNIConcrete_fence_v1_c1.prefab](<Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/UNIConcrete_fences/UNIConcrete_fence_v1_c1.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/UNIConcrete_fences/UNIConcrete_fence_v1_c2.prefab](<Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/UNIConcrete_fences/UNIConcrete_fence_v1_c2.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/UNIConcrete_fences/UNIConcrete_fence_v1_end.prefab](<Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/UNIConcrete_fences/UNIConcrete_fence_v1_end.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/UNIConcrete_fences/UNIConcrete_fence_v1_L.prefab](<Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/UNIConcrete_fences/UNIConcrete_fence_v1_L.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/UNIConcrete_fences/UNIConcrete_fence_v1_s.prefab](<Assets/RPG_FPS_game_assets_industrial/Fences/Concrete_fences/UNIConcrete_fences/UNIConcrete_fence_v1_s.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Fences/Road_blocks/Road_block_v1/Road_block_v1.prefab](<Assets/RPG_FPS_game_assets_industrial/Fences/Road_blocks/Road_block_v1/Road_block_v1.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Oil_tanks/Oil_tank_v1/Oil_tank_v1.prefab](<Assets/RPG_FPS_game_assets_industrial/Oil_tanks/Oil_tank_v1/Oil_tank_v1.prefab>) | Sí |
| [Assets/RPG_FPS_game_assets_industrial/Oil_tanks/Oil_tank_v2/Oil_tank_v2.prefab](<Assets/RPG_FPS_game_assets_industrial/Oil_tanks/Oil_tank_v2/Oil_tank_v2.prefab>) | Sí |
| [Assets/RPG_FPS_game_assets_industrial/Other_props/Conditioners/Conditioner_v1/Conditioner_v1.prefab](<Assets/RPG_FPS_game_assets_industrial/Other_props/Conditioners/Conditioner_v1/Conditioner_v1.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Other_props/Electric_box/Electric_box_v1/Electric_box_v1.prefab](<Assets/RPG_FPS_game_assets_industrial/Other_props/Electric_box/Electric_box_v1/Electric_box_v1.prefab>) | Sí |
| [Assets/RPG_FPS_game_assets_industrial/Other_props/Electric_box/Electric_box_v2/Electric_box_v2.prefab](<Assets/RPG_FPS_game_assets_industrial/Other_props/Electric_box/Electric_box_v2/Electric_box_v2.prefab>) | Sí |
| [Assets/RPG_FPS_game_assets_industrial/Other_props/Electric_box/Electric_box_v3/Electric_box_v3.prefab](<Assets/RPG_FPS_game_assets_industrial/Other_props/Electric_box/Electric_box_v3/Electric_box_v3.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Other_props/Generators/Generator_v1/Generator_v1.prefab](<Assets/RPG_FPS_game_assets_industrial/Other_props/Generators/Generator_v1/Generator_v1.prefab>) | Sí |
| [Assets/RPG_FPS_game_assets_industrial/Other_props/Palets/Bags_on_pallet_v1/Bags_on_pallet_v1_1.prefab](<Assets/RPG_FPS_game_assets_industrial/Other_props/Palets/Bags_on_pallet_v1/Bags_on_pallet_v1_1.prefab>) | Sí |
| [Assets/RPG_FPS_game_assets_industrial/Other_props/Palets/Bags_on_pallet_v1/Bags_on_pallet_v1_2.prefab](<Assets/RPG_FPS_game_assets_industrial/Other_props/Palets/Bags_on_pallet_v1/Bags_on_pallet_v1_2.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Other_props/Palets/Palet_v1/Palet_v1_set.prefab](<Assets/RPG_FPS_game_assets_industrial/Other_props/Palets/Palet_v1/Palet_v1_set.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Other_props/Palets/Palet_v1/Palet_v1_single.prefab](<Assets/RPG_FPS_game_assets_industrial/Other_props/Palets/Palet_v1/Palet_v1_single.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Industrial_pipes/Industrial_pipe_v1/Industrial_pipe_v1.prefab](<Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Industrial_pipes/Industrial_pipe_v1/Industrial_pipe_v1.prefab>) | Sí |
| [Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_bend_d.prefab](<Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_bend_d.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_bend_d_H1.prefab](<Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_bend_d_H1.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_bend_d_H2.prefab](<Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_bend_d_H2.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_bend_s.prefab](<Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_bend_s.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_H_set_v1.prefab](<Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_H_set_v1.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_H_set_v2.prefab](<Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_H_set_v2.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_H_set_v3.prefab](<Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_H_set_v3.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_H_set_v4.prefab](<Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_H_set_v4.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_support.prefab](<Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_support.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_tile_d1.prefab](<Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_tile_d1.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_tile_d2.prefab](<Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_tile_d2.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_tile_s1.prefab](<Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_tile_s1.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_tile_s2.prefab](<Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_tile_s2.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_U_set_v1.prefab](<Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_U_set_v1.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_U_set_v2.prefab](<Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_U_set_v2.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_U_set_v3.prefab](<Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_U_set_v3.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_U_set_v4.prefab](<Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_U_set_v4.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_V_set_v1.prefab](<Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_V_set_v1.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_V_set_v2.prefab](<Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_V_set_v2.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_vent_1.prefab](<Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_vent_1.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_vent_2.prefab](<Assets/RPG_FPS_game_assets_industrial/Other_props/Pipes/Pipe_sets/Pipes_set_v1/Pipes_set_v1_vent_2.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Particles/Dust/Dust_v1/Dust_v1.prefab](<Assets/RPG_FPS_game_assets_industrial/Particles/Dust/Dust_v1/Dust_v1.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Particles/Smoke/Smoke_v1/Smoke_v1.prefab](<Assets/RPG_FPS_game_assets_industrial/Particles/Smoke/Smoke_v1/Smoke_v1.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Roads/Floor_elevation_sets/UNIFloor_elevation_set_v1/UNIConcrete_wall_v1_S_L_1.prefab](<Assets/RPG_FPS_game_assets_industrial/Roads/Floor_elevation_sets/UNIFloor_elevation_set_v1/UNIConcrete_wall_v1_S_L_1.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Roads/Floor_elevation_sets/UNIFloor_elevation_set_v1/UNIConcrete_wall_v1_S_L_2.prefab](<Assets/RPG_FPS_game_assets_industrial/Roads/Floor_elevation_sets/UNIFloor_elevation_set_v1/UNIConcrete_wall_v1_S_L_2.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Roads/Floor_elevation_sets/UNIFloor_elevation_set_v1/UNIConcrete_wall_v1_S_left.prefab](<Assets/RPG_FPS_game_assets_industrial/Roads/Floor_elevation_sets/UNIFloor_elevation_set_v1/UNIConcrete_wall_v1_S_left.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Roads/Floor_elevation_sets/UNIFloor_elevation_set_v1/UNIConcrete_wall_v1_S_middle.prefab](<Assets/RPG_FPS_game_assets_industrial/Roads/Floor_elevation_sets/UNIFloor_elevation_set_v1/UNIConcrete_wall_v1_S_middle.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Roads/Floor_elevation_sets/UNIFloor_elevation_set_v1/UNIConcrete_wall_v1_S_R_1.prefab](<Assets/RPG_FPS_game_assets_industrial/Roads/Floor_elevation_sets/UNIFloor_elevation_set_v1/UNIConcrete_wall_v1_S_R_1.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Roads/Floor_elevation_sets/UNIFloor_elevation_set_v1/UNIConcrete_wall_v1_S_R_2.prefab](<Assets/RPG_FPS_game_assets_industrial/Roads/Floor_elevation_sets/UNIFloor_elevation_set_v1/UNIConcrete_wall_v1_S_R_2.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Roads/Floor_elevation_sets/UNIFloor_elevation_set_v1/UNIConcrete_wall_v1_S_right.prefab](<Assets/RPG_FPS_game_assets_industrial/Roads/Floor_elevation_sets/UNIFloor_elevation_set_v1/UNIConcrete_wall_v1_S_right.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Roads/Floor_elevation_sets/UNIFloor_elevation_set_v1/UNIConcrete_wall_v1_S_single.prefab](<Assets/RPG_FPS_game_assets_industrial/Roads/Floor_elevation_sets/UNIFloor_elevation_set_v1/UNIConcrete_wall_v1_S_single.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Roads/Floor_elevation_sets/UNIFloor_elevation_set_v1/UNIConcrete_wall_v1_W_1.prefab](<Assets/RPG_FPS_game_assets_industrial/Roads/Floor_elevation_sets/UNIFloor_elevation_set_v1/UNIConcrete_wall_v1_W_1.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Roads/Floor_elevation_sets/UNIFloor_elevation_set_v1/UNIConcrete_wall_v1_W_2.prefab](<Assets/RPG_FPS_game_assets_industrial/Roads/Floor_elevation_sets/UNIFloor_elevation_set_v1/UNIConcrete_wall_v1_W_2.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Roads/Floor_elevation_sets/UNIFloor_elevation_set_v1/UNIConcrete_wall_v1_W_3.prefab](<Assets/RPG_FPS_game_assets_industrial/Roads/Floor_elevation_sets/UNIFloor_elevation_set_v1/UNIConcrete_wall_v1_W_3.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Roads/Floor_elevation_sets/UNIFloor_elevation_set_v1/UNIConcrete_wall_v1_W_end_1.prefab](<Assets/RPG_FPS_game_assets_industrial/Roads/Floor_elevation_sets/UNIFloor_elevation_set_v1/UNIConcrete_wall_v1_W_end_1.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Roads/Floor_elevation_sets/UNIFloor_elevation_set_v1/UNIConcrete_wall_v1_W_end_2.prefab](<Assets/RPG_FPS_game_assets_industrial/Roads/Floor_elevation_sets/UNIFloor_elevation_set_v1/UNIConcrete_wall_v1_W_end_2.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Roads/Floor_elevation_sets/UNIFloor_elevation_set_v1/UNIConcrete_wall_v1_W_end_3.prefab](<Assets/RPG_FPS_game_assets_industrial/Roads/Floor_elevation_sets/UNIFloor_elevation_set_v1/UNIConcrete_wall_v1_W_end_3.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Roads/Floor_elevation_sets/UNIFloor_elevation_set_v1/UNIConcrete_wall_v1_W_end_4.prefab](<Assets/RPG_FPS_game_assets_industrial/Roads/Floor_elevation_sets/UNIFloor_elevation_set_v1/UNIConcrete_wall_v1_W_end_4.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Roads/Floor_elevation_sets/UNIFloor_elevation_set_v1/UNIConcrete_wall_v1_W_tile_1.prefab](<Assets/RPG_FPS_game_assets_industrial/Roads/Floor_elevation_sets/UNIFloor_elevation_set_v1/UNIConcrete_wall_v1_W_tile_1.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Roads/Floor_elevation_sets/UNIFloor_elevation_set_v1/UNIConcrete_wall_v1_W_tile_2.prefab](<Assets/RPG_FPS_game_assets_industrial/Roads/Floor_elevation_sets/UNIFloor_elevation_set_v1/UNIConcrete_wall_v1_W_tile_2.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Roads/Road_sets/Road_set_v1/Road_set_v1_b_bend_1.prefab](<Assets/RPG_FPS_game_assets_industrial/Roads/Road_sets/Road_set_v1/Road_set_v1_b_bend_1.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Roads/Road_sets/Road_set_v1/Road_set_v1_b_bend_2.prefab](<Assets/RPG_FPS_game_assets_industrial/Roads/Road_sets/Road_set_v1/Road_set_v1_b_bend_2.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Roads/Road_sets/Road_set_v1/Road_set_v1_b_bend_3.prefab](<Assets/RPG_FPS_game_assets_industrial/Roads/Road_sets/Road_set_v1/Road_set_v1_b_bend_3.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Roads/Road_sets/Road_set_v1/Road_set_v1_b_floor.prefab](<Assets/RPG_FPS_game_assets_industrial/Roads/Road_sets/Road_set_v1/Road_set_v1_b_floor.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Roads/Road_sets/Road_set_v1/Road_set_v1_road_up_1m_HD.prefab](<Assets/RPG_FPS_game_assets_industrial/Roads/Road_sets/Road_set_v1/Road_set_v1_road_up_1m_HD.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Roads/Road_sets/Road_set_v1/Road_set_v1_road_up_1m_LD.prefab](<Assets/RPG_FPS_game_assets_industrial/Roads/Road_sets/Road_set_v1/Road_set_v1_road_up_1m_LD.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Roads/Road_sets/Road_set_v1/Road_set_v1_road_up_2m_HD.prefab](<Assets/RPG_FPS_game_assets_industrial/Roads/Road_sets/Road_set_v1/Road_set_v1_road_up_2m_HD.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Roads/Road_sets/Road_set_v1/Road_set_v1_road_up_2m_LD.prefab](<Assets/RPG_FPS_game_assets_industrial/Roads/Road_sets/Road_set_v1/Road_set_v1_road_up_2m_LD.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Roads/Road_sets/Road_set_v1/Road_set_v1_road_up_3m_HD.prefab](<Assets/RPG_FPS_game_assets_industrial/Roads/Road_sets/Road_set_v1/Road_set_v1_road_up_3m_HD.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Roads/Road_sets/Road_set_v1/Road_set_v1_road_up_3m_LD.prefab](<Assets/RPG_FPS_game_assets_industrial/Roads/Road_sets/Road_set_v1/Road_set_v1_road_up_3m_LD.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Roads/Road_sets/Road_set_v1/Road_set_v1_s_bend_1.prefab](<Assets/RPG_FPS_game_assets_industrial/Roads/Road_sets/Road_set_v1/Road_set_v1_s_bend_1.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Roads/Road_sets/Road_set_v1/Road_set_v1_s_bend_2.prefab](<Assets/RPG_FPS_game_assets_industrial/Roads/Road_sets/Road_set_v1/Road_set_v1_s_bend_2.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Roads/Road_sets/Road_set_v1/Road_set_v1_s_floor.prefab](<Assets/RPG_FPS_game_assets_industrial/Roads/Road_sets/Road_set_v1/Road_set_v1_s_floor.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Roads/Road_sets/Road_set_v1/Road_set_v1_s_road_up_1m_HD.prefab](<Assets/RPG_FPS_game_assets_industrial/Roads/Road_sets/Road_set_v1/Road_set_v1_s_road_up_1m_HD.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Roads/Road_sets/Road_set_v1/Road_set_v1_s_road_up_1m_LD.prefab](<Assets/RPG_FPS_game_assets_industrial/Roads/Road_sets/Road_set_v1/Road_set_v1_s_road_up_1m_LD.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Roads/Road_sets/Road_set_v1/Road_set_v1_s_road_up_2m_HD.prefab](<Assets/RPG_FPS_game_assets_industrial/Roads/Road_sets/Road_set_v1/Road_set_v1_s_road_up_2m_HD.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Roads/Road_sets/Road_set_v1/Road_set_v1_s_road_up_2m_LD.prefab](<Assets/RPG_FPS_game_assets_industrial/Roads/Road_sets/Road_set_v1/Road_set_v1_s_road_up_2m_LD.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Roads/Road_sets/Road_set_v1/Road_set_v1_s_tile_1.prefab](<Assets/RPG_FPS_game_assets_industrial/Roads/Road_sets/Road_set_v1/Road_set_v1_s_tile_1.prefab>) | No detectada |
| [Assets/RPG_FPS_game_assets_industrial/Roads/Road_sets/Road_set_v1/Road_set_v1_s_tile_2.prefab](<Assets/RPG_FPS_game_assets_industrial/Roads/Road_sets/Road_set_v1/Road_set_v1_s_tile_2.prefab>) | No detectada |

</details>

<details>
<summary>SciFi Warehouse Kit — 98 prefabs</summary>

| Ruta exacta | Referencia de escena |
|---|---|
| [Assets/SciFi Warehouse Kit/Prefabs/Props/Crates Barrels Pallets/Barrel.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Props/Crates Barrels Pallets/Barrel.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Props/Crates Barrels Pallets/Crate Long.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Props/Crates Barrels Pallets/Crate Long.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Props/Crates Barrels Pallets/Crate Short.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Props/Crates Barrels Pallets/Crate Short.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Props/Crates Barrels Pallets/Pallet Variations/Pallet Variation 01.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Props/Crates Barrels Pallets/Pallet Variations/Pallet Variation 01.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Props/Crates Barrels Pallets/Pallet Variations/Pallet Variation 02.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Props/Crates Barrels Pallets/Pallet Variations/Pallet Variation 02.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Props/Crates Barrels Pallets/Pallet Variations/Pallet Variation 03.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Props/Crates Barrels Pallets/Pallet Variations/Pallet Variation 03.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Props/Crates Barrels Pallets/Pallet Variations/Pallet Variation 04.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Props/Crates Barrels Pallets/Pallet Variations/Pallet Variation 04.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Props/Crates Barrels Pallets/Pallet Variations/Pallet Variation 05.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Props/Crates Barrels Pallets/Pallet Variations/Pallet Variation 05.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Props/Crates Barrels Pallets/Pallet Variations/Pallet Variation 06.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Props/Crates Barrels Pallets/Pallet Variations/Pallet Variation 06.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Props/Crates Barrels Pallets/Pallet Variations/Pallet Variation 07.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Props/Crates Barrels Pallets/Pallet Variations/Pallet Variation 07.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Props/Crates Barrels Pallets/Pallet Variations/Pallet Variation 08.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Props/Crates Barrels Pallets/Pallet Variations/Pallet Variation 08.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Props/Crates Barrels Pallets/Pallet Variations/Pallet Variation 09.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Props/Crates Barrels Pallets/Pallet Variations/Pallet Variation 09.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Props/Crates Barrels Pallets/Pallet.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Props/Crates Barrels Pallets/Pallet.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Props/Ducts/Duct Elbow 01.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Props/Ducts/Duct Elbow 01.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Props/Ducts/Duct Elbow 02.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Props/Ducts/Duct Elbow 02.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Props/Ducts/Duct Straight.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Props/Ducts/Duct Straight.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Props/Ducts/Duct Tee.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Props/Ducts/Duct Tee.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Props/Ducts/Duct Vent.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Props/Ducts/Duct Vent.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Props/Misc Props/Cart.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Props/Misc Props/Cart.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Props/Misc Props/Fire Extinguisher.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Props/Misc Props/Fire Extinguisher.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Props/Misc Props/Garbage Bin.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Props/Misc Props/Garbage Bin.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Props/Misc Props/Hanging Light.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Props/Misc Props/Hanging Light.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Props/Misc Props/Security Cam.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Props/Misc Props/Security Cam.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Props/Misc Props/Wall Light.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Props/Misc Props/Wall Light.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Props/Shelves/Shelf Variation 01.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Props/Shelves/Shelf Variation 01.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Props/Shelves/Shelf Variation 02.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Props/Shelves/Shelf Variation 02.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Props/Shelves/Shelf Variation 03.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Props/Shelves/Shelf Variation 03.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Props/Shelves/Shelf Variation 04.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Props/Shelves/Shelf Variation 04.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Props/Shelves/Shelf Variation 05.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Props/Shelves/Shelf Variation 05.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Props/Shelves/Shelf Variation 06.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Props/Shelves/Shelf Variation 06.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Props/Shelves/Shelves Empty.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Props/Shelves/Shelves Empty.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Catwalk/Catwalk Corner.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Catwalk/Catwalk Corner.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Catwalk/Catwalk Long Rails.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Catwalk/Catwalk Long Rails.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Catwalk/Catwalk Long.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Catwalk/Catwalk Long.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Catwalk/Catwalk Pillar 01.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Catwalk/Catwalk Pillar 01.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Catwalk/Catwalk Pillar 02.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Catwalk/Catwalk Pillar 02.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Catwalk/Catwalk Pillar 03.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Catwalk/Catwalk Pillar 03.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Catwalk/Catwalk Pillar Rails.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Catwalk/Catwalk Pillar Rails.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Catwalk/Catwalk Rails Long.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Catwalk/Catwalk Rails Long.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Catwalk/Catwalk Rails Short.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Catwalk/Catwalk Rails Short.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Catwalk/Catwalk Short.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Catwalk/Catwalk Short.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Catwalk/CatWalk Stairs Wide.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Catwalk/CatWalk Stairs Wide.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Catwalk/Catwalk Stairs.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Catwalk/Catwalk Stairs.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Catwalk/Short Stairs Wide.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Catwalk/Short Stairs Wide.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Catwalk/Short Stairs.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Catwalk/Short Stairs.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Ceiling/Ceiling Closed.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Ceiling/Ceiling Closed.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Ceiling/Ceiling Skylight.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Ceiling/Ceiling Skylight.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor 4-Way Lights.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor 4-Way Lights.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor 4-Way.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor 4-Way.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor Corner Lights.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor Corner Lights.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor Corner.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor Corner.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor Deadend Window.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor Deadend Window.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor Deadend.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor Deadend.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor Doors Lights.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor Doors Lights.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor Doors.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor Doors.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor Funnel.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor Funnel.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor Incline Full.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor Incline Full.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor Incline Half.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor Incline Half.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor Passthrough Lights.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor Passthrough Lights.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor Passthrough Windows.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor Passthrough Windows.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor Passthrough.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor Passthrough.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor Tee Lights.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor Tee Lights.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor Tee.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor Tee.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor Wide Corner Windows.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor Wide Corner Windows.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor Wide Corner.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor Wide Corner.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor Wide Windows.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor Wide Windows.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor Wide.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/Corridor Wide.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Floor/Floor Tile 01.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Floor/Floor Tile 01.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Floor/Floor Tile 02.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Floor/Floor Tile 02.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Floor/Floor Tile 03.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Floor/Floor Tile 03.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Floor/Floor Tile 04.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Floor/Floor Tile 04.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Pillars and Beams/Ceiling Support.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Pillars and Beams/Ceiling Support.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Pillars and Beams/Pillar.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Pillars and Beams/Pillar.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Pillars and Beams/Wall Support.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Pillars and Beams/Wall Support.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Structure Props/Exit Sign.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Structure Props/Exit Sign.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Structure Props/Fusebox 01.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Structure Props/Fusebox 01.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Structure Props/Fusebox 02.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Structure Props/Fusebox 02.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Structure Props/Pipes 01.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Structure Props/Pipes 01.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Structure Props/Pipes 02.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Structure Props/Pipes 02.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Structure Props/Pipes 03.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Structure Props/Pipes 03.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Structure Props/Pipes 04.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Structure Props/Pipes 04.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Structure Props/Pipes 05.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Structure Props/Pipes 05.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Structure Props/Pipes 06.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Structure Props/Pipes 06.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Structure Props/Sprinkler 01.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Structure Props/Sprinkler 01.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Structure Props/Sprinkler 02.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Structure Props/Sprinkler 02.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Structure Props/Sprinkler 03.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Structure Props/Sprinkler 03.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Structure Props/Sprinkler 04.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Structure Props/Sprinkler 04.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Structure Props/Sprinkler 05.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Structure Props/Sprinkler 05.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Structure Props/Sprinkler 06.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Structure Props/Sprinkler 06.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Walls/Wall BayDoor.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Walls/Wall BayDoor.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Walls/Wall Corner.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Walls/Wall Corner.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Walls/Wall Corridor.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Walls/Wall Corridor.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Walls/Wall Door 02.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Walls/Wall Door 02.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Walls/Wall Door.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Walls/Wall Door.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Walls/Wall DoorClosed.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Walls/Wall DoorClosed.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Walls/Wall Fan.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Walls/Wall Fan.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Walls/Wall Plain.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Walls/Wall Plain.prefab>) | No detectada |
| [Assets/SciFi Warehouse Kit/Prefabs/Structures/Walls/Wall Window.prefab](<Assets/SciFi Warehouse Kit/Prefabs/Structures/Walls/Wall Window.prefab>) | No detectada |

</details>

<details>
<summary>Simple Vehicle Pack — 17 prefabs</summary>

| Ruta exacta | Referencia de escena |
|---|---|
| [Assets/Simple Vehicle Pack/Prefabs/Bus_1.prefab](<Assets/Simple Vehicle Pack/Prefabs/Bus_1.prefab>) | No detectada |
| [Assets/Simple Vehicle Pack/Prefabs/Bus_2.prefab](<Assets/Simple Vehicle Pack/Prefabs/Bus_2.prefab>) | No detectada |
| [Assets/Simple Vehicle Pack/Prefabs/Car_1.prefab](<Assets/Simple Vehicle Pack/Prefabs/Car_1.prefab>) | Sí |
| [Assets/Simple Vehicle Pack/Prefabs/Car_2.prefab](<Assets/Simple Vehicle Pack/Prefabs/Car_2.prefab>) | Sí |
| [Assets/Simple Vehicle Pack/Prefabs/Car_3.prefab](<Assets/Simple Vehicle Pack/Prefabs/Car_3.prefab>) | Sí |
| [Assets/Simple Vehicle Pack/Prefabs/Car_4.prefab](<Assets/Simple Vehicle Pack/Prefabs/Car_4.prefab>) | Sí |
| [Assets/Simple Vehicle Pack/Prefabs/Mobile/Bus_1.prefab](<Assets/Simple Vehicle Pack/Prefabs/Mobile/Bus_1.prefab>) | No detectada |
| [Assets/Simple Vehicle Pack/Prefabs/Mobile/Bus_2.prefab](<Assets/Simple Vehicle Pack/Prefabs/Mobile/Bus_2.prefab>) | No detectada |
| [Assets/Simple Vehicle Pack/Prefabs/Mobile/Car_1.prefab](<Assets/Simple Vehicle Pack/Prefabs/Mobile/Car_1.prefab>) | No detectada |
| [Assets/Simple Vehicle Pack/Prefabs/Mobile/Car_2.prefab](<Assets/Simple Vehicle Pack/Prefabs/Mobile/Car_2.prefab>) | No detectada |
| [Assets/Simple Vehicle Pack/Prefabs/Mobile/Car_3.prefab](<Assets/Simple Vehicle Pack/Prefabs/Mobile/Car_3.prefab>) | No detectada |
| [Assets/Simple Vehicle Pack/Prefabs/Mobile/Car_4.prefab](<Assets/Simple Vehicle Pack/Prefabs/Mobile/Car_4.prefab>) | No detectada |
| [Assets/Simple Vehicle Pack/Prefabs/Mobile/Police_car.prefab](<Assets/Simple Vehicle Pack/Prefabs/Mobile/Police_car.prefab>) | No detectada |
| [Assets/Simple Vehicle Pack/Prefabs/Mobile/road_4.prefab](<Assets/Simple Vehicle Pack/Prefabs/Mobile/road_4.prefab>) | No detectada |
| [Assets/Simple Vehicle Pack/Prefabs/Mobile/Taxi.prefab](<Assets/Simple Vehicle Pack/Prefabs/Mobile/Taxi.prefab>) | No detectada |
| [Assets/Simple Vehicle Pack/Prefabs/Police_car.prefab](<Assets/Simple Vehicle Pack/Prefabs/Police_car.prefab>) | Sí |
| [Assets/Simple Vehicle Pack/Prefabs/Taxi.prefab](<Assets/Simple Vehicle Pack/Prefabs/Taxi.prefab>) | Sí |

</details>

<details>
<summary>SimpleNaturePack — 24 prefabs</summary>

| Ruta exacta | Referencia de escena |
|---|---|
| [Assets/SimpleNaturePack/Prefabs/Branch_01.prefab](<Assets/SimpleNaturePack/Prefabs/Branch_01.prefab>) | No detectada |
| [Assets/SimpleNaturePack/Prefabs/Bush_01.prefab](<Assets/SimpleNaturePack/Prefabs/Bush_01.prefab>) | Sí |
| [Assets/SimpleNaturePack/Prefabs/Bush_02.prefab](<Assets/SimpleNaturePack/Prefabs/Bush_02.prefab>) | Sí |
| [Assets/SimpleNaturePack/Prefabs/Bush_03.prefab](<Assets/SimpleNaturePack/Prefabs/Bush_03.prefab>) | No detectada |
| [Assets/SimpleNaturePack/Prefabs/Flowers_01.prefab](<Assets/SimpleNaturePack/Prefabs/Flowers_01.prefab>) | Sí |
| [Assets/SimpleNaturePack/Prefabs/Flowers_02.prefab](<Assets/SimpleNaturePack/Prefabs/Flowers_02.prefab>) | No detectada |
| [Assets/SimpleNaturePack/Prefabs/Grass_01.prefab](<Assets/SimpleNaturePack/Prefabs/Grass_01.prefab>) | No detectada |
| [Assets/SimpleNaturePack/Prefabs/Grass_02.prefab](<Assets/SimpleNaturePack/Prefabs/Grass_02.prefab>) | No detectada |
| [Assets/SimpleNaturePack/Prefabs/Ground_01.prefab](<Assets/SimpleNaturePack/Prefabs/Ground_01.prefab>) | No detectada |
| [Assets/SimpleNaturePack/Prefabs/Ground_02.prefab](<Assets/SimpleNaturePack/Prefabs/Ground_02.prefab>) | No detectada |
| [Assets/SimpleNaturePack/Prefabs/Ground_03.prefab](<Assets/SimpleNaturePack/Prefabs/Ground_03.prefab>) | No detectada |
| [Assets/SimpleNaturePack/Prefabs/Mushroom_01.prefab](<Assets/SimpleNaturePack/Prefabs/Mushroom_01.prefab>) | No detectada |
| [Assets/SimpleNaturePack/Prefabs/Mushroom_02.prefab](<Assets/SimpleNaturePack/Prefabs/Mushroom_02.prefab>) | No detectada |
| [Assets/SimpleNaturePack/Prefabs/Rock_01.prefab](<Assets/SimpleNaturePack/Prefabs/Rock_01.prefab>) | No detectada |
| [Assets/SimpleNaturePack/Prefabs/Rock_02.prefab](<Assets/SimpleNaturePack/Prefabs/Rock_02.prefab>) | No detectada |
| [Assets/SimpleNaturePack/Prefabs/Rock_03.prefab](<Assets/SimpleNaturePack/Prefabs/Rock_03.prefab>) | No detectada |
| [Assets/SimpleNaturePack/Prefabs/Rock_04.prefab](<Assets/SimpleNaturePack/Prefabs/Rock_04.prefab>) | No detectada |
| [Assets/SimpleNaturePack/Prefabs/Rock_05.prefab](<Assets/SimpleNaturePack/Prefabs/Rock_05.prefab>) | No detectada |
| [Assets/SimpleNaturePack/Prefabs/Stump_01.prefab](<Assets/SimpleNaturePack/Prefabs/Stump_01.prefab>) | No detectada |
| [Assets/SimpleNaturePack/Prefabs/Tree_01.prefab](<Assets/SimpleNaturePack/Prefabs/Tree_01.prefab>) | Sí |
| [Assets/SimpleNaturePack/Prefabs/Tree_02.prefab](<Assets/SimpleNaturePack/Prefabs/Tree_02.prefab>) | Sí |
| [Assets/SimpleNaturePack/Prefabs/Tree_03.prefab](<Assets/SimpleNaturePack/Prefabs/Tree_03.prefab>) | Sí |
| [Assets/SimpleNaturePack/Prefabs/Tree_04.prefab](<Assets/SimpleNaturePack/Prefabs/Tree_04.prefab>) | Sí |
| [Assets/SimpleNaturePack/Prefabs/Tree_05.prefab](<Assets/SimpleNaturePack/Prefabs/Tree_05.prefab>) | No detectada |

</details>

<details>
<summary>Synty — 7 prefabs</summary>

| Ruta exacta | Referencia de escena |
|---|---|
| [Assets/Synty/SimpleSky/Prefabs/Cloud_01.prefab](<Assets/Synty/SimpleSky/Prefabs/Cloud_01.prefab>) | No detectada |
| [Assets/Synty/SimpleSky/Prefabs/Cloud_02.prefab](<Assets/Synty/SimpleSky/Prefabs/Cloud_02.prefab>) | No detectada |
| [Assets/Synty/SimpleSky/Prefabs/Cloud_03.prefab](<Assets/Synty/SimpleSky/Prefabs/Cloud_03.prefab>) | No detectada |
| [Assets/Synty/SimpleSky/Prefabs/Cloud_04.prefab](<Assets/Synty/SimpleSky/Prefabs/Cloud_04.prefab>) | No detectada |
| [Assets/Synty/SimpleSky/Prefabs/Cloud_05.prefab](<Assets/Synty/SimpleSky/Prefabs/Cloud_05.prefab>) | No detectada |
| [Assets/Synty/SimpleSky/Prefabs/Cloud_06.prefab](<Assets/Synty/SimpleSky/Prefabs/Cloud_06.prefab>) | No detectada |
| [Assets/Synty/SimpleSky/Prefabs/SkyDome.prefab](<Assets/Synty/SimpleSky/Prefabs/SkyDome.prefab>) | No detectada |

</details>

<details>
<summary>Toon Gas Station — 47 prefabs</summary>

| Ruta exacta | Referencia de escena |
|---|---|
| [Assets/Toon Gas Station/Prefabs/Barrel_1F.prefab](<Assets/Toon Gas Station/Prefabs/Barrel_1F.prefab>) | No detectada |
| [Assets/Toon Gas Station/Prefabs/Barrel_1G.prefab](<Assets/Toon Gas Station/Prefabs/Barrel_1G.prefab>) | No detectada |
| [Assets/Toon Gas Station/Prefabs/Barrel_3B.prefab](<Assets/Toon Gas Station/Prefabs/Barrel_3B.prefab>) | No detectada |
| [Assets/Toon Gas Station/Prefabs/Bilboard_1E.prefab](<Assets/Toon Gas Station/Prefabs/Bilboard_1E.prefab>) | No detectada |
| [Assets/Toon Gas Station/Prefabs/Building_17E.prefab](<Assets/Toon Gas Station/Prefabs/Building_17E.prefab>) | No detectada |
| [Assets/Toon Gas Station/Prefabs/Building_7B.prefab](<Assets/Toon Gas Station/Prefabs/Building_7B.prefab>) | Sí |
| [Assets/Toon Gas Station/Prefabs/Building_7C.prefab](<Assets/Toon Gas Station/Prefabs/Building_7C.prefab>) | Sí |
| [Assets/Toon Gas Station/Prefabs/Car_14I.prefab](<Assets/Toon Gas Station/Prefabs/Car_14I.prefab>) | Sí |
| [Assets/Toon Gas Station/Prefabs/Car_18C.prefab](<Assets/Toon Gas Station/Prefabs/Car_18C.prefab>) | Sí |
| [Assets/Toon Gas Station/Prefabs/Car_21A.prefab](<Assets/Toon Gas Station/Prefabs/Car_21A.prefab>) | No detectada |
| [Assets/Toon Gas Station/Prefabs/Car_6G.prefab](<Assets/Toon Gas Station/Prefabs/Car_6G.prefab>) | Sí |
| [Assets/Toon Gas Station/Prefabs/Gas_Pump_1A.prefab](<Assets/Toon Gas Station/Prefabs/Gas_Pump_1A.prefab>) | No detectada |
| [Assets/Toon Gas Station/Prefabs/Gas_Station_1A.prefab](<Assets/Toon Gas Station/Prefabs/Gas_Station_1A.prefab>) | Sí |
| [Assets/Toon Gas Station/Prefabs/Gas_Station_2A.prefab](<Assets/Toon Gas Station/Prefabs/Gas_Station_2A.prefab>) | No detectada |
| [Assets/Toon Gas Station/Prefabs/Gas_Tank_1A.prefab](<Assets/Toon Gas Station/Prefabs/Gas_Tank_1A.prefab>) | No detectada |
| [Assets/Toon Gas Station/Prefabs/Gas_Tank_1B.prefab](<Assets/Toon Gas Station/Prefabs/Gas_Tank_1B.prefab>) | No detectada |
| [Assets/Toon Gas Station/Prefabs/Gas_Tank_2A.prefab](<Assets/Toon Gas Station/Prefabs/Gas_Tank_2A.prefab>) | No detectada |
| [Assets/Toon Gas Station/Prefabs/Parking_1B.prefab](<Assets/Toon Gas Station/Prefabs/Parking_1B.prefab>) | No detectada |
| [Assets/Toon Gas Station/Prefabs/Pavement_2J_2X2.prefab](<Assets/Toon Gas Station/Prefabs/Pavement_2J_2X2.prefab>) | No detectada |
| [Assets/Toon Gas Station/Prefabs/Pavement_2J_4X4.prefab](<Assets/Toon Gas Station/Prefabs/Pavement_2J_4X4.prefab>) | No detectada |
| [Assets/Toon Gas Station/Prefabs/Pavement_Rounded_2E_8X8.prefab](<Assets/Toon Gas Station/Prefabs/Pavement_Rounded_2E_8X8.prefab>) | No detectada |
| [Assets/Toon Gas Station/Prefabs/Pavement_Special_1A_12X12.prefab](<Assets/Toon Gas Station/Prefabs/Pavement_Special_1A_12X12.prefab>) | No detectada |
| [Assets/Toon Gas Station/Prefabs/Road_1A.prefab](<Assets/Toon Gas Station/Prefabs/Road_1A.prefab>) | No detectada |
| [Assets/Toon Gas Station/Prefabs/Road_1Z.prefab](<Assets/Toon Gas Station/Prefabs/Road_1Z.prefab>) | No detectada |
| [Assets/Toon Gas Station/Prefabs/Road_3W.prefab](<Assets/Toon Gas Station/Prefabs/Road_3W.prefab>) | No detectada |
| [Assets/Toon Gas Station/Prefabs/Road_3X.prefab](<Assets/Toon Gas Station/Prefabs/Road_3X.prefab>) | No detectada |
| [Assets/Toon Gas Station/Prefabs/Road_3Y.prefab](<Assets/Toon Gas Station/Prefabs/Road_3Y.prefab>) | No detectada |
| [Assets/Toon Gas Station/Prefabs/Rock_Cluster_1A.prefab](<Assets/Toon Gas Station/Prefabs/Rock_Cluster_1A.prefab>) | No detectada |
| [Assets/Toon Gas Station/Prefabs/Rock_Cluster_1B.prefab](<Assets/Toon Gas Station/Prefabs/Rock_Cluster_1B.prefab>) | No detectada |
| [Assets/Toon Gas Station/Prefabs/Rock_Cluster_1C.prefab](<Assets/Toon Gas Station/Prefabs/Rock_Cluster_1C.prefab>) | No detectada |
| [Assets/Toon Gas Station/Prefabs/Roundabout_2D.prefab](<Assets/Toon Gas Station/Prefabs/Roundabout_2D.prefab>) | No detectada |
| [Assets/Toon Gas Station/Prefabs/Streetlight_1C.prefab](<Assets/Toon Gas Station/Prefabs/Streetlight_1C.prefab>) | Sí |
| [Assets/Toon Gas Station/Prefabs/Streetsign_2J.prefab](<Assets/Toon Gas Station/Prefabs/Streetsign_2J.prefab>) | Sí |
| [Assets/Toon Gas Station/Prefabs/Streetsign_3D.prefab](<Assets/Toon Gas Station/Prefabs/Streetsign_3D.prefab>) | Sí |
| [Assets/Toon Gas Station/Prefabs/Streetsign_3E.prefab](<Assets/Toon Gas Station/Prefabs/Streetsign_3E.prefab>) | No detectada |
| [Assets/Toon Gas Station/Prefabs/Tree_6A.prefab](<Assets/Toon Gas Station/Prefabs/Tree_6A.prefab>) | Sí |
| [Assets/Toon Gas Station/Prefabs/Tree_6B.prefab](<Assets/Toon Gas Station/Prefabs/Tree_6B.prefab>) | Sí |
| [Assets/Toon Gas Station/Prefabs/Tree_6C.prefab](<Assets/Toon Gas Station/Prefabs/Tree_6C.prefab>) | No detectada |
| [Assets/Toon Gas Station/Prefabs/Tree_6D.prefab](<Assets/Toon Gas Station/Prefabs/Tree_6D.prefab>) | No detectada |
| [Assets/Toon Gas Station/Prefabs/Tree_7A.prefab](<Assets/Toon Gas Station/Prefabs/Tree_7A.prefab>) | No detectada |
| [Assets/Toon Gas Station/Prefabs/Tree_7B.prefab](<Assets/Toon Gas Station/Prefabs/Tree_7B.prefab>) | No detectada |
| [Assets/Toon Gas Station/Prefabs/Tree_7C.prefab](<Assets/Toon Gas Station/Prefabs/Tree_7C.prefab>) | No detectada |
| [Assets/Toon Gas Station/Prefabs/Tree_7D.prefab](<Assets/Toon Gas Station/Prefabs/Tree_7D.prefab>) | No detectada |
| [Assets/Toon Gas Station/Prefabs/Tree_7E.prefab](<Assets/Toon Gas Station/Prefabs/Tree_7E.prefab>) | No detectada |
| [Assets/Toon Gas Station/Prefabs/Tree_7F.prefab](<Assets/Toon Gas Station/Prefabs/Tree_7F.prefab>) | No detectada |
| [Assets/Toon Gas Station/Prefabs/Tree_7G.prefab](<Assets/Toon Gas Station/Prefabs/Tree_7G.prefab>) | No detectada |
| [Assets/Toon Gas Station/Prefabs/Trees_6A.prefab](<Assets/Toon Gas Station/Prefabs/Trees_6A.prefab>) | No detectada |

</details>

<details>
<summary>WarehousePack — 15 prefabs</summary>

| Ruta exacta | Referencia de escena |
|---|---|
| [Assets/WarehousePack/Prefabs/URP/AssembledCardboardBox.prefab](<Assets/WarehousePack/Prefabs/URP/AssembledCardboardBox.prefab>) | Sí |
| [Assets/WarehousePack/Prefabs/URP/BlankAFrameSign.prefab](<Assets/WarehousePack/Prefabs/URP/BlankAFrameSign.prefab>) | No detectada |
| [Assets/WarehousePack/Prefabs/URP/BoltlessShelvingUnit.prefab](<Assets/WarehousePack/Prefabs/URP/BoltlessShelvingUnit.prefab>) | No detectada |
| [Assets/WarehousePack/Prefabs/URP/DockBumper.prefab](<Assets/WarehousePack/Prefabs/URP/DockBumper.prefab>) | Sí |
| [Assets/WarehousePack/Prefabs/URP/EuroPallet.prefab](<Assets/WarehousePack/Prefabs/URP/EuroPallet.prefab>) | Sí |
| [Assets/WarehousePack/Prefabs/URP/FloorLineKit.prefab](<Assets/WarehousePack/Prefabs/URP/FloorLineKit.prefab>) | No detectada |
| [Assets/WarehousePack/Prefabs/URP/HandPalletJack.prefab](<Assets/WarehousePack/Prefabs/URP/HandPalletJack.prefab>) | Sí |
| [Assets/WarehousePack/Prefabs/URP/HighBayLight.prefab](<Assets/WarehousePack/Prefabs/URP/HighBayLight.prefab>) | Sí |
| [Assets/WarehousePack/Prefabs/URP/PackingTable.prefab](<Assets/WarehousePack/Prefabs/URP/PackingTable.prefab>) | Sí |
| [Assets/WarehousePack/Prefabs/URP/PalletRack_AddOnBay.prefab](<Assets/WarehousePack/Prefabs/URP/PalletRack_AddOnBay.prefab>) | Sí |
| [Assets/WarehousePack/Prefabs/URP/PalletRack_StartBay.prefab](<Assets/WarehousePack/Prefabs/URP/PalletRack_StartBay.prefab>) | Sí |
| [Assets/WarehousePack/Prefabs/URP/RackUprightPostProtector.prefab](<Assets/WarehousePack/Prefabs/URP/RackUprightPostProtector.prefab>) | No detectada |
| [Assets/WarehousePack/Prefabs/URP/SectionalOverheadDoor.prefab](<Assets/WarehousePack/Prefabs/URP/SectionalOverheadDoor.prefab>) | No detectada |
| [Assets/WarehousePack/Prefabs/URP/ShippedParcel.prefab](<Assets/WarehousePack/Prefabs/URP/ShippedParcel.prefab>) | Sí |
| [Assets/WarehousePack/Prefabs/URP/StackingTote.prefab](<Assets/WarehousePack/Prefabs/URP/StackingTote.prefab>) | Sí |

</details>

### D. Índice completo de scripts C# importados

Total: **653** archivos C#. Las responsabilidades de cada script propio están explicadas en la sección 4. Este índice adicional permite localizar también implementaciones internas, utilidades y ejemplos de los proveedores; no atribuye a cada archivo de terceros una función en el juego si no se ha verificado.

<details>
<summary>Brick Project Studio — 19 scripts</summary>

- [Assets/Brick Project Studio/_BPS Basic Assets/Common/Scripts and Animations/Doors/opencloseDoor.cs](<Assets/Brick Project Studio/_BPS Basic Assets/Common/Scripts and Animations/Doors/opencloseDoor.cs>)
- [Assets/Brick Project Studio/_BPS Basic Assets/Common/Scripts and Animations/Doors/opencloseDoor1.cs](<Assets/Brick Project Studio/_BPS Basic Assets/Common/Scripts and Animations/Doors/opencloseDoor1.cs>)
- [Assets/Brick Project Studio/_BPS Basic Assets/Common/Scripts and Animations/Doors/opencloseStallDoor.cs](<Assets/Brick Project Studio/_BPS Basic Assets/Common/Scripts and Animations/Doors/opencloseStallDoor.cs>)
- [Assets/Brick Project Studio/_BPS Basic Assets/Common/Scripts and Animations/Drawer/X Axis/Drawer_Pull_X.cs](<Assets/Brick Project Studio/_BPS Basic Assets/Common/Scripts and Animations/Drawer/X Axis/Drawer_Pull_X.cs>)
- [Assets/Brick Project Studio/_BPS Basic Assets/Common/Scripts and Animations/Drawer/Z Axis/Drawer_Pull_Z.cs](<Assets/Brick Project Studio/_BPS Basic Assets/Common/Scripts and Animations/Drawer/Z Axis/Drawer_Pull_Z.cs>)
- [Assets/Brick Project Studio/_BPS Basic Assets/Common/Scripts and Animations/First Person Player/MouseLook.cs](<Assets/Brick Project Studio/_BPS Basic Assets/Common/Scripts and Animations/First Person Player/MouseLook.cs>)
- [Assets/Brick Project Studio/_BPS Basic Assets/Common/Scripts and Animations/First Person Player/PlayerMovement.cs](<Assets/Brick Project Studio/_BPS Basic Assets/Common/Scripts and Animations/First Person Player/PlayerMovement.cs>)
- [Assets/Brick Project Studio/_BPS Basic Assets/Common/Scripts and Animations/First Person Player/SceneSwitchGen.cs](<Assets/Brick Project Studio/_BPS Basic Assets/Common/Scripts and Animations/First Person Player/SceneSwitchGen.cs>)
- [Assets/Brick Project Studio/_BPS Basic Assets/Common/Scripts and Animations/Windows/opencloseWindow.cs](<Assets/Brick Project Studio/_BPS Basic Assets/Common/Scripts and Animations/Windows/opencloseWindow.cs>)
- [Assets/Brick Project Studio/_BPS Basic Assets/Common/Scripts and Animations/Windows/opencloseWindow1.cs](<Assets/Brick Project Studio/_BPS Basic Assets/Common/Scripts and Animations/Windows/opencloseWindow1.cs>)
- [Assets/Brick Project Studio/Apartment Kit/Common/Scripts & Animation/Closet/ClosetopencloseDoor.cs](<Assets/Brick Project Studio/Apartment Kit/Common/Scripts & Animation/Closet/ClosetopencloseDoor.cs>)
- [Assets/Brick Project Studio/Apartment Kit/Common/Scripts & Animation/OvenOpen/OvenFlip.cs](<Assets/Brick Project Studio/Apartment Kit/Common/Scripts & Animation/OvenOpen/OvenFlip.cs>)
- [Assets/Brick Project Studio/Apartment Kit/Common/Scripts & Animation/Slide/BRGlassDoor.cs](<Assets/Brick Project Studio/Apartment Kit/Common/Scripts & Animation/Slide/BRGlassDoor.cs>)
- [Assets/Brick Project Studio/Apartment Kit/Common/Scripts & Animation/Slide/opencloseSlide.cs](<Assets/Brick Project Studio/Apartment Kit/Common/Scripts & Animation/Slide/opencloseSlide.cs>)
- [Assets/Brick Project Studio/Apartment Kit/Common/Scripts & Animation/TableFlip/TableFlipL.cs](<Assets/Brick Project Studio/Apartment Kit/Common/Scripts & Animation/TableFlip/TableFlipL.cs>)
- [Assets/Brick Project Studio/Apartment Kit/Common/Scripts & Animation/TableFlip/TableFlipR.cs](<Assets/Brick Project Studio/Apartment Kit/Common/Scripts & Animation/TableFlip/TableFlipR.cs>)
- [Assets/Brick Project Studio/Apartment Kit/Common/Scripts & Animation/Windows/opencloseWindowApt.cs](<Assets/Brick Project Studio/Apartment Kit/Common/Scripts & Animation/Windows/opencloseWindowApt.cs>)
- [Assets/Brick Project Studio/Apartment Kit/Common/Scripts & Animation/Z Axis -1/Drawer_Pull_Zopp.cs](<Assets/Brick Project Studio/Apartment Kit/Common/Scripts & Animation/Z Axis -1/Drawer_Pull_Zopp.cs>)
- [Assets/Brick Project Studio/Apartment Kit/Scenes/Quitgame.cs](<Assets/Brick Project Studio/Apartment Kit/Scenes/Quitgame.cs>)

</details>

<details>
<summary>DenysAlmaral — 4 scripts</summary>

- [Assets/DenysAlmaral/CityPeople/Demo_Scenes/Scripts/PackageExporterRefs.cs](<Assets/DenysAlmaral/CityPeople/Demo_Scenes/Scripts/PackageExporterRefs.cs>)
- [Assets/DenysAlmaral/CityPeople/Demo_Scenes/Scripts-construction/SwapAndToolController.cs](<Assets/DenysAlmaral/CityPeople/Demo_Scenes/Scripts-construction/SwapAndToolController.cs>)
- [Assets/DenysAlmaral/CityPeople/Demo_Scenes/Scripts-construction/ToolConfig.cs](<Assets/DenysAlmaral/CityPeople/Demo_Scenes/Scripts-construction/ToolConfig.cs>)
- [Assets/DenysAlmaral/CityPeople/Scripts/CityPeople.cs](<Assets/DenysAlmaral/CityPeople/Scripts/CityPeople.cs>)

</details>

<details>
<summary>Editor — 11 scripts</summary>

- [Assets/Editor/AddZonaIndustrialSky.cs](<Assets/Editor/AddZonaIndustrialSky.cs>)
- [Assets/Editor/BuildBarrioExpansion.cs](<Assets/Editor/BuildBarrioExpansion.cs>)
- [Assets/Editor/BuildBarrioPopulation.cs](<Assets/Editor/BuildBarrioPopulation.cs>)
- [Assets/Editor/BuildMenuLobbyScene.cs](<Assets/Editor/BuildMenuLobbyScene.cs>)
- [Assets/Editor/BuildPlayableCharactersSetup.cs](<Assets/Editor/BuildPlayableCharactersSetup.cs>)
- [Assets/Editor/BuildZonaIndustrialScene.cs](<Assets/Editor/BuildZonaIndustrialScene.cs>)
- [Assets/Editor/ConfigureMirrorMultiplayer.cs](<Assets/Editor/ConfigureMirrorMultiplayer.cs>)
- [Assets/Editor/IndustrializeZonaIndustrialScene.cs](<Assets/Editor/IndustrializeZonaIndustrialScene.cs>)
- [Assets/Editor/MirrorAutoDefine.cs](<Assets/Editor/MirrorAutoDefine.cs>)
- [Assets/Editor/PolishZonaIndustrialScene.cs](<Assets/Editor/PolishZonaIndustrialScene.cs>)
- [Assets/Editor/Tests/DeliveryScoringTests.cs](<Assets/Editor/Tests/DeliveryScoringTests.cs>)

</details>

<details>
<summary>Firebase — 12 scripts</summary>

- [Assets/Firebase/FirebaseApp/Internal/AssemblyInfo.cs](<Assets/Firebase/FirebaseApp/Internal/AssemblyInfo.cs>)
- [Assets/Firebase/FirebaseApp/Internal/FirebaseInterops.cs](<Assets/Firebase/FirebaseApp/Internal/FirebaseInterops.cs>)
- [Assets/Firebase/FirebaseApp/Internal/HttpHelpers.cs](<Assets/Firebase/FirebaseApp/Internal/HttpHelpers.cs>)
- [Assets/Firebase/FirebaseFunctions/FirebaseFunctions.cs](<Assets/Firebase/FirebaseFunctions/FirebaseFunctions.cs>)
- [Assets/Firebase/FirebaseFunctions/FunctionsErrorCodes.cs](<Assets/Firebase/FirebaseFunctions/FunctionsErrorCodes.cs>)
- [Assets/Firebase/FirebaseFunctions/FunctionsException.cs](<Assets/Firebase/FirebaseFunctions/FunctionsException.cs>)
- [Assets/Firebase/FirebaseFunctions/HttpsCallableOptions.cs](<Assets/Firebase/FirebaseFunctions/HttpsCallableOptions.cs>)
- [Assets/Firebase/FirebaseFunctions/HttpsCallableReference.cs](<Assets/Firebase/FirebaseFunctions/HttpsCallableReference.cs>)
- [Assets/Firebase/FirebaseFunctions/HttpsCallableResult.cs](<Assets/Firebase/FirebaseFunctions/HttpsCallableResult.cs>)
- [Assets/Firebase/FirebaseFunctions/Internal/FunctionsErrorParser.cs](<Assets/Firebase/FirebaseFunctions/Internal/FunctionsErrorParser.cs>)
- [Assets/Firebase/FirebaseFunctions/Internal/FunctionsSerializer.cs](<Assets/Firebase/FirebaseFunctions/Internal/FunctionsSerializer.cs>)
- [Assets/Firebase/FirebaseFunctions/StreamResponse.cs](<Assets/Firebase/FirebaseFunctions/StreamResponse.cs>)

</details>

<details>
<summary>FreeForkLift — 5 scripts</summary>

- [Assets/FreeForkLift/Scripts/ForkController.cs](<Assets/FreeForkLift/Scripts/ForkController.cs>)
- [Assets/FreeForkLift/Scripts/Input/VehicleInputActions.cs](<Assets/FreeForkLift/Scripts/Input/VehicleInputActions.cs>)
- [Assets/FreeForkLift/Scripts/NewCarController.cs](<Assets/FreeForkLift/Scripts/NewCarController.cs>)
- [Assets/FreeForkLift/Scripts/NewCarUserControl.cs](<Assets/FreeForkLift/Scripts/NewCarUserControl.cs>)
- [Assets/FreeForkLift/Scripts/Reset.cs](<Assets/FreeForkLift/Scripts/Reset.cs>)

</details>

<details>
<summary>Mirror — 564 scripts</summary>

- [Assets/Mirror/Authenticators/BasicAuthenticator.cs](<Assets/Mirror/Authenticators/BasicAuthenticator.cs>)
- [Assets/Mirror/Authenticators/DeviceAuthenticator.cs](<Assets/Mirror/Authenticators/DeviceAuthenticator.cs>)
- [Assets/Mirror/Authenticators/TimeoutAuthenticator.cs](<Assets/Mirror/Authenticators/TimeoutAuthenticator.cs>)
- [Assets/Mirror/CompilerSymbols/PreprocessorDefine.cs](<Assets/Mirror/CompilerSymbols/PreprocessorDefine.cs>)
- [Assets/Mirror/Components/AssemblyInfo.cs](<Assets/Mirror/Components/AssemblyInfo.cs>)
- [Assets/Mirror/Components/Discovery/NetworkDiscovery.cs](<Assets/Mirror/Components/Discovery/NetworkDiscovery.cs>)
- [Assets/Mirror/Components/Discovery/NetworkDiscoveryBase.cs](<Assets/Mirror/Components/Discovery/NetworkDiscoveryBase.cs>)
- [Assets/Mirror/Components/Discovery/NetworkDiscoveryHUD.cs](<Assets/Mirror/Components/Discovery/NetworkDiscoveryHUD.cs>)
- [Assets/Mirror/Components/Discovery/ServerRequest.cs](<Assets/Mirror/Components/Discovery/ServerRequest.cs>)
- [Assets/Mirror/Components/Discovery/ServerResponse.cs](<Assets/Mirror/Components/Discovery/ServerResponse.cs>)
- [Assets/Mirror/Components/GUIConsole.cs](<Assets/Mirror/Components/GUIConsole.cs>)
- [Assets/Mirror/Components/InterestManagement/Distance/DistanceInterestManagement.cs](<Assets/Mirror/Components/InterestManagement/Distance/DistanceInterestManagement.cs>)
- [Assets/Mirror/Components/InterestManagement/Distance/DistanceInterestManagementCustomRange.cs](<Assets/Mirror/Components/InterestManagement/Distance/DistanceInterestManagementCustomRange.cs>)
- [Assets/Mirror/Components/InterestManagement/Match/MatchInterestManagement.cs](<Assets/Mirror/Components/InterestManagement/Match/MatchInterestManagement.cs>)
- [Assets/Mirror/Components/InterestManagement/Match/NetworkMatch.cs](<Assets/Mirror/Components/InterestManagement/Match/NetworkMatch.cs>)
- [Assets/Mirror/Components/InterestManagement/Scene/SceneInterestManagement.cs](<Assets/Mirror/Components/InterestManagement/Scene/SceneInterestManagement.cs>)
- [Assets/Mirror/Components/InterestManagement/SceneDistance/SceneDistanceInterestManagement.cs](<Assets/Mirror/Components/InterestManagement/SceneDistance/SceneDistanceInterestManagement.cs>)
- [Assets/Mirror/Components/InterestManagement/SpatialHashing/Grid2D.cs](<Assets/Mirror/Components/InterestManagement/SpatialHashing/Grid2D.cs>)
- [Assets/Mirror/Components/InterestManagement/SpatialHashing/Grid3D.cs](<Assets/Mirror/Components/InterestManagement/SpatialHashing/Grid3D.cs>)
- [Assets/Mirror/Components/InterestManagement/SpatialHashing/HexGrid2D.cs](<Assets/Mirror/Components/InterestManagement/SpatialHashing/HexGrid2D.cs>)
- [Assets/Mirror/Components/InterestManagement/SpatialHashing/HexGrid3D.cs](<Assets/Mirror/Components/InterestManagement/SpatialHashing/HexGrid3D.cs>)
- [Assets/Mirror/Components/InterestManagement/SpatialHashing/HexSpatialHash2DInterestManagement.cs](<Assets/Mirror/Components/InterestManagement/SpatialHashing/HexSpatialHash2DInterestManagement.cs>)
- [Assets/Mirror/Components/InterestManagement/SpatialHashing/HexSpatialHash3DInterestManagement.cs](<Assets/Mirror/Components/InterestManagement/SpatialHashing/HexSpatialHash3DInterestManagement.cs>)
- [Assets/Mirror/Components/InterestManagement/SpatialHashing/SpatialHashing3DInterestManagement.cs](<Assets/Mirror/Components/InterestManagement/SpatialHashing/SpatialHashing3DInterestManagement.cs>)
- [Assets/Mirror/Components/InterestManagement/SpatialHashing/SpatialHashingInterestManagement.cs](<Assets/Mirror/Components/InterestManagement/SpatialHashing/SpatialHashingInterestManagement.cs>)
- [Assets/Mirror/Components/InterestManagement/Team/NetworkTeam.cs](<Assets/Mirror/Components/InterestManagement/Team/NetworkTeam.cs>)
- [Assets/Mirror/Components/InterestManagement/Team/TeamInterestManagement.cs](<Assets/Mirror/Components/InterestManagement/Team/TeamInterestManagement.cs>)
- [Assets/Mirror/Components/LagCompensation/HistoryCollider.cs](<Assets/Mirror/Components/LagCompensation/HistoryCollider.cs>)
- [Assets/Mirror/Components/LagCompensation/LagCompensator.cs](<Assets/Mirror/Components/LagCompensation/LagCompensator.cs>)
- [Assets/Mirror/Components/NetworkAnimator.cs](<Assets/Mirror/Components/NetworkAnimator.cs>)
- [Assets/Mirror/Components/NetworkDiagnosticsDebugger.cs](<Assets/Mirror/Components/NetworkDiagnosticsDebugger.cs>)
- [Assets/Mirror/Components/NetworkLobbyManager.cs](<Assets/Mirror/Components/NetworkLobbyManager.cs>)
- [Assets/Mirror/Components/NetworkLobbyPlayer.cs](<Assets/Mirror/Components/NetworkLobbyPlayer.cs>)
- [Assets/Mirror/Components/NetworkPingDisplay.cs](<Assets/Mirror/Components/NetworkPingDisplay.cs>)
- [Assets/Mirror/Components/NetworkRigidbody/NetworkRigidbodyReliable.cs](<Assets/Mirror/Components/NetworkRigidbody/NetworkRigidbodyReliable.cs>)
- [Assets/Mirror/Components/NetworkRigidbody/NetworkRigidbodyReliable2D.cs](<Assets/Mirror/Components/NetworkRigidbody/NetworkRigidbodyReliable2D.cs>)
- [Assets/Mirror/Components/NetworkRigidbody/NetworkRigidbodyUnreliable.cs](<Assets/Mirror/Components/NetworkRigidbody/NetworkRigidbodyUnreliable.cs>)
- [Assets/Mirror/Components/NetworkRigidbody/NetworkRigidbodyUnreliable2D.cs](<Assets/Mirror/Components/NetworkRigidbody/NetworkRigidbodyUnreliable2D.cs>)
- [Assets/Mirror/Components/NetworkRoomManager.cs](<Assets/Mirror/Components/NetworkRoomManager.cs>)
- [Assets/Mirror/Components/NetworkRoomPlayer.cs](<Assets/Mirror/Components/NetworkRoomPlayer.cs>)
- [Assets/Mirror/Components/NetworkStatistics.cs](<Assets/Mirror/Components/NetworkStatistics.cs>)
- [Assets/Mirror/Components/NetworkTransform/NetworkTransformBase.cs](<Assets/Mirror/Components/NetworkTransform/NetworkTransformBase.cs>)
- [Assets/Mirror/Components/NetworkTransform/NetworkTransformHybrid.cs](<Assets/Mirror/Components/NetworkTransform/NetworkTransformHybrid.cs>)
- [Assets/Mirror/Components/NetworkTransform/NetworkTransformReliable.cs](<Assets/Mirror/Components/NetworkTransform/NetworkTransformReliable.cs>)
- [Assets/Mirror/Components/NetworkTransform/NetworkTransformUnreliable.cs](<Assets/Mirror/Components/NetworkTransform/NetworkTransformUnreliable.cs>)
- [Assets/Mirror/Components/NetworkTransform/TransformSnapshot.cs](<Assets/Mirror/Components/NetworkTransform/TransformSnapshot.cs>)
- [Assets/Mirror/Components/NetworkTransform/TransformSyncData.cs](<Assets/Mirror/Components/NetworkTransform/TransformSyncData.cs>)
- [Assets/Mirror/Components/PredictedRigidbody/PredictedRigidbody.cs](<Assets/Mirror/Components/PredictedRigidbody/PredictedRigidbody.cs>)
- [Assets/Mirror/Components/PredictedRigidbody/PredictedRigidbodyPhysicsGhost.cs](<Assets/Mirror/Components/PredictedRigidbody/PredictedRigidbodyPhysicsGhost.cs>)
- [Assets/Mirror/Components/PredictedRigidbody/PredictedRigidbodyRemoteGhost.cs](<Assets/Mirror/Components/PredictedRigidbody/PredictedRigidbodyRemoteGhost.cs>)
- [Assets/Mirror/Components/PredictedRigidbody/PredictedSyncData.cs](<Assets/Mirror/Components/PredictedRigidbody/PredictedSyncData.cs>)
- [Assets/Mirror/Components/PredictedRigidbody/PredictionUtils.cs](<Assets/Mirror/Components/PredictedRigidbody/PredictionUtils.cs>)
- [Assets/Mirror/Components/PredictedRigidbody/RigidbodyState.cs](<Assets/Mirror/Components/PredictedRigidbody/RigidbodyState.cs>)
- [Assets/Mirror/Components/Profiling/BaseUIGraph.cs](<Assets/Mirror/Components/Profiling/BaseUIGraph.cs>)
- [Assets/Mirror/Components/Profiling/FpsMinMaxAvgGraph.cs](<Assets/Mirror/Components/Profiling/FpsMinMaxAvgGraph.cs>)
- [Assets/Mirror/Components/Profiling/NetworkBandwidthGraph.cs](<Assets/Mirror/Components/Profiling/NetworkBandwidthGraph.cs>)
- [Assets/Mirror/Components/Profiling/NetworkPingGraph.cs](<Assets/Mirror/Components/Profiling/NetworkPingGraph.cs>)
- [Assets/Mirror/Components/Profiling/NetworkRuntimeProfiler.cs](<Assets/Mirror/Components/Profiling/NetworkRuntimeProfiler.cs>)
- [Assets/Mirror/Components/Profiling/ToggleHotkey.cs](<Assets/Mirror/Components/Profiling/ToggleHotkey.cs>)
- [Assets/Mirror/Components/RemoteStatistics.cs](<Assets/Mirror/Components/RemoteStatistics.cs>)
- [Assets/Mirror/Core/AssemblyInfo.cs](<Assets/Mirror/Core/AssemblyInfo.cs>)
- [Assets/Mirror/Core/Attributes.cs](<Assets/Mirror/Core/Attributes.cs>)
- [Assets/Mirror/Core/Batching/Batcher.cs](<Assets/Mirror/Core/Batching/Batcher.cs>)
- [Assets/Mirror/Core/Batching/Unbatcher.cs](<Assets/Mirror/Core/Batching/Unbatcher.cs>)
- [Assets/Mirror/Core/ConnectionQuality.cs](<Assets/Mirror/Core/ConnectionQuality.cs>)
- [Assets/Mirror/Core/HostMode.cs](<Assets/Mirror/Core/HostMode.cs>)
- [Assets/Mirror/Core/InterestManagement.cs](<Assets/Mirror/Core/InterestManagement.cs>)
- [Assets/Mirror/Core/InterestManagementBase.cs](<Assets/Mirror/Core/InterestManagementBase.cs>)
- [Assets/Mirror/Core/LagCompensation/Capture.cs](<Assets/Mirror/Core/LagCompensation/Capture.cs>)
- [Assets/Mirror/Core/LagCompensation/HistoryBounds.cs](<Assets/Mirror/Core/LagCompensation/HistoryBounds.cs>)
- [Assets/Mirror/Core/LagCompensation/LagCompensation.cs](<Assets/Mirror/Core/LagCompensation/LagCompensation.cs>)
- [Assets/Mirror/Core/LagCompensation/LagCompensationSettings.cs](<Assets/Mirror/Core/LagCompensation/LagCompensationSettings.cs>)
- [Assets/Mirror/Core/LagCompensation/MinMaxBounds.cs](<Assets/Mirror/Core/LagCompensation/MinMaxBounds.cs>)
- [Assets/Mirror/Core/LocalConnectionToClient.cs](<Assets/Mirror/Core/LocalConnectionToClient.cs>)
- [Assets/Mirror/Core/LocalConnectionToServer.cs](<Assets/Mirror/Core/LocalConnectionToServer.cs>)
- [Assets/Mirror/Core/Messages.cs](<Assets/Mirror/Core/Messages.cs>)
- [Assets/Mirror/Core/NetworkAuthenticator.cs](<Assets/Mirror/Core/NetworkAuthenticator.cs>)
- [Assets/Mirror/Core/NetworkBehaviour.cs](<Assets/Mirror/Core/NetworkBehaviour.cs>)
- [Assets/Mirror/Core/NetworkBehaviourHybrid.cs](<Assets/Mirror/Core/NetworkBehaviourHybrid.cs>)
- [Assets/Mirror/Core/NetworkBehaviourSyncVar.cs](<Assets/Mirror/Core/NetworkBehaviourSyncVar.cs>)
- [Assets/Mirror/Core/NetworkClient.cs](<Assets/Mirror/Core/NetworkClient.cs>)
- [Assets/Mirror/Core/NetworkClient_TimeInterpolation.cs](<Assets/Mirror/Core/NetworkClient_TimeInterpolation.cs>)
- [Assets/Mirror/Core/NetworkConnection.cs](<Assets/Mirror/Core/NetworkConnection.cs>)
- [Assets/Mirror/Core/NetworkConnectionToClient.cs](<Assets/Mirror/Core/NetworkConnectionToClient.cs>)
- [Assets/Mirror/Core/NetworkConnectionToServer.cs](<Assets/Mirror/Core/NetworkConnectionToServer.cs>)
- [Assets/Mirror/Core/NetworkDiagnostics.cs](<Assets/Mirror/Core/NetworkDiagnostics.cs>)
- [Assets/Mirror/Core/NetworkIdentity.cs](<Assets/Mirror/Core/NetworkIdentity.cs>)
- [Assets/Mirror/Core/NetworkLoop.cs](<Assets/Mirror/Core/NetworkLoop.cs>)
- [Assets/Mirror/Core/NetworkManager.cs](<Assets/Mirror/Core/NetworkManager.cs>)
- [Assets/Mirror/Core/NetworkManagerHUD.cs](<Assets/Mirror/Core/NetworkManagerHUD.cs>)
- [Assets/Mirror/Core/NetworkMessage.cs](<Assets/Mirror/Core/NetworkMessage.cs>)
- [Assets/Mirror/Core/NetworkMessages.cs](<Assets/Mirror/Core/NetworkMessages.cs>)
- [Assets/Mirror/Core/NetworkReader.cs](<Assets/Mirror/Core/NetworkReader.cs>)
- [Assets/Mirror/Core/NetworkReaderExtensions.cs](<Assets/Mirror/Core/NetworkReaderExtensions.cs>)
- [Assets/Mirror/Core/NetworkReaderPool.cs](<Assets/Mirror/Core/NetworkReaderPool.cs>)
- [Assets/Mirror/Core/NetworkReaderPooled.cs](<Assets/Mirror/Core/NetworkReaderPooled.cs>)
- [Assets/Mirror/Core/NetworkServer.cs](<Assets/Mirror/Core/NetworkServer.cs>)
- [Assets/Mirror/Core/NetworkStartPosition.cs](<Assets/Mirror/Core/NetworkStartPosition.cs>)
- [Assets/Mirror/Core/NetworkTime.cs](<Assets/Mirror/Core/NetworkTime.cs>)
- [Assets/Mirror/Core/NetworkWriter.cs](<Assets/Mirror/Core/NetworkWriter.cs>)
- [Assets/Mirror/Core/NetworkWriterExtensions.cs](<Assets/Mirror/Core/NetworkWriterExtensions.cs>)
- [Assets/Mirror/Core/NetworkWriterPool.cs](<Assets/Mirror/Core/NetworkWriterPool.cs>)
- [Assets/Mirror/Core/NetworkWriterPooled.cs](<Assets/Mirror/Core/NetworkWriterPooled.cs>)
- [Assets/Mirror/Core/PortTransport.cs](<Assets/Mirror/Core/PortTransport.cs>)
- [Assets/Mirror/Core/Prediction/Prediction.cs](<Assets/Mirror/Core/Prediction/Prediction.cs>)
- [Assets/Mirror/Core/RemoteCalls.cs](<Assets/Mirror/Core/RemoteCalls.cs>)
- [Assets/Mirror/Core/SnapshotInterpolation/Snapshot.cs](<Assets/Mirror/Core/SnapshotInterpolation/Snapshot.cs>)
- [Assets/Mirror/Core/SnapshotInterpolation/SnapshotInterpolation.cs](<Assets/Mirror/Core/SnapshotInterpolation/SnapshotInterpolation.cs>)
- [Assets/Mirror/Core/SnapshotInterpolation/SnapshotInterpolationSettings.cs](<Assets/Mirror/Core/SnapshotInterpolation/SnapshotInterpolationSettings.cs>)
- [Assets/Mirror/Core/SnapshotInterpolation/TimeSnapshot.cs](<Assets/Mirror/Core/SnapshotInterpolation/TimeSnapshot.cs>)
- [Assets/Mirror/Core/SyncDictionary.cs](<Assets/Mirror/Core/SyncDictionary.cs>)
- [Assets/Mirror/Core/SyncList.cs](<Assets/Mirror/Core/SyncList.cs>)
- [Assets/Mirror/Core/SyncObject.cs](<Assets/Mirror/Core/SyncObject.cs>)
- [Assets/Mirror/Core/SyncSet.cs](<Assets/Mirror/Core/SyncSet.cs>)
- [Assets/Mirror/Core/Threading/ConcurrentNetworkWriterPool.cs](<Assets/Mirror/Core/Threading/ConcurrentNetworkWriterPool.cs>)
- [Assets/Mirror/Core/Threading/ConcurrentNetworkWriterPooled.cs](<Assets/Mirror/Core/Threading/ConcurrentNetworkWriterPooled.cs>)
- [Assets/Mirror/Core/Threading/ConcurrentPool.cs](<Assets/Mirror/Core/Threading/ConcurrentPool.cs>)
- [Assets/Mirror/Core/Threading/ThreadLog.cs](<Assets/Mirror/Core/Threading/ThreadLog.cs>)
- [Assets/Mirror/Core/Threading/WorkerThread.cs](<Assets/Mirror/Core/Threading/WorkerThread.cs>)
- [Assets/Mirror/Core/Tools/AccurateInterval.cs](<Assets/Mirror/Core/Tools/AccurateInterval.cs>)
- [Assets/Mirror/Core/Tools/Compression.cs](<Assets/Mirror/Core/Tools/Compression.cs>)
- [Assets/Mirror/Core/Tools/DeltaCompression.cs](<Assets/Mirror/Core/Tools/DeltaCompression.cs>)
- [Assets/Mirror/Core/Tools/ExponentialMovingAverage.cs](<Assets/Mirror/Core/Tools/ExponentialMovingAverage.cs>)
- [Assets/Mirror/Core/Tools/Extensions.cs](<Assets/Mirror/Core/Tools/Extensions.cs>)
- [Assets/Mirror/Core/Tools/Half.cs](<Assets/Mirror/Core/Tools/Half.cs>)
- [Assets/Mirror/Core/Tools/Mathd.cs](<Assets/Mirror/Core/Tools/Mathd.cs>)
- [Assets/Mirror/Core/Tools/Pool.cs](<Assets/Mirror/Core/Tools/Pool.cs>)
- [Assets/Mirror/Core/Tools/TimeSample.cs](<Assets/Mirror/Core/Tools/TimeSample.cs>)
- [Assets/Mirror/Core/Tools/Utils.cs](<Assets/Mirror/Core/Tools/Utils.cs>)
- [Assets/Mirror/Core/Tools/Vector3Long.cs](<Assets/Mirror/Core/Tools/Vector3Long.cs>)
- [Assets/Mirror/Core/Tools/Vector4Long.cs](<Assets/Mirror/Core/Tools/Vector4Long.cs>)
- [Assets/Mirror/Core/Transport.cs](<Assets/Mirror/Core/Transport.cs>)
- [Assets/Mirror/Core/TransportError.cs](<Assets/Mirror/Core/TransportError.cs>)
- [Assets/Mirror/Core/WeaverFuse.cs](<Assets/Mirror/Core/WeaverFuse.cs>)
- [Assets/Mirror/Editor/AndroidManifestHelper.cs](<Assets/Mirror/Editor/AndroidManifestHelper.cs>)
- [Assets/Mirror/Editor/EditorHelper.cs](<Assets/Mirror/Editor/EditorHelper.cs>)
- [Assets/Mirror/Editor/InspectorHelper.cs](<Assets/Mirror/Editor/InspectorHelper.cs>)
- [Assets/Mirror/Editor/LagCompensatorInspector.cs](<Assets/Mirror/Editor/LagCompensatorInspector.cs>)
- [Assets/Mirror/Editor/NetworkBehaviourInspector.cs](<Assets/Mirror/Editor/NetworkBehaviourInspector.cs>)
- [Assets/Mirror/Editor/NetworkInformationPreview.cs](<Assets/Mirror/Editor/NetworkInformationPreview.cs>)
- [Assets/Mirror/Editor/NetworkManagerEditor.cs](<Assets/Mirror/Editor/NetworkManagerEditor.cs>)
- [Assets/Mirror/Editor/NetworkScenePostProcess.cs](<Assets/Mirror/Editor/NetworkScenePostProcess.cs>)
- [Assets/Mirror/Editor/ReadOnlyDrawer.cs](<Assets/Mirror/Editor/ReadOnlyDrawer.cs>)
- [Assets/Mirror/Editor/SceneDrawer.cs](<Assets/Mirror/Editor/SceneDrawer.cs>)
- [Assets/Mirror/Editor/SyncObjectCollectionsDrawer.cs](<Assets/Mirror/Editor/SyncObjectCollectionsDrawer.cs>)
- [Assets/Mirror/Editor/SyncVarAttributeDrawer.cs](<Assets/Mirror/Editor/SyncVarAttributeDrawer.cs>)
- [Assets/Mirror/Editor/Weaver/AssemblyInfo.cs](<Assets/Mirror/Editor/Weaver/AssemblyInfo.cs>)
- [Assets/Mirror/Editor/Weaver/EntryPoint/CompilationFinishedHook.cs](<Assets/Mirror/Editor/Weaver/EntryPoint/CompilationFinishedHook.cs>)
- [Assets/Mirror/Editor/Weaver/EntryPoint/CompilationFinishedLogger.cs](<Assets/Mirror/Editor/Weaver/EntryPoint/CompilationFinishedLogger.cs>)
- [Assets/Mirror/Editor/Weaver/EntryPoint/EnterPlayModeHook.cs](<Assets/Mirror/Editor/Weaver/EntryPoint/EnterPlayModeHook.cs>)
- [Assets/Mirror/Editor/Weaver/EntryPointILPostProcessor/CompiledAssemblyFromFile.cs](<Assets/Mirror/Editor/Weaver/EntryPointILPostProcessor/CompiledAssemblyFromFile.cs>)
- [Assets/Mirror/Editor/Weaver/EntryPointILPostProcessor/ILPostProcessorAssemblyResolver.cs](<Assets/Mirror/Editor/Weaver/EntryPointILPostProcessor/ILPostProcessorAssemblyResolver.cs>)
- [Assets/Mirror/Editor/Weaver/EntryPointILPostProcessor/ILPostProcessorFromFile.cs](<Assets/Mirror/Editor/Weaver/EntryPointILPostProcessor/ILPostProcessorFromFile.cs>)
- [Assets/Mirror/Editor/Weaver/EntryPointILPostProcessor/ILPostProcessorHook.cs](<Assets/Mirror/Editor/Weaver/EntryPointILPostProcessor/ILPostProcessorHook.cs>)
- [Assets/Mirror/Editor/Weaver/EntryPointILPostProcessor/ILPostProcessorLogger.cs](<Assets/Mirror/Editor/Weaver/EntryPointILPostProcessor/ILPostProcessorLogger.cs>)
- [Assets/Mirror/Editor/Weaver/EntryPointILPostProcessor/ILPostProcessorReflectionImporter.cs](<Assets/Mirror/Editor/Weaver/EntryPointILPostProcessor/ILPostProcessorReflectionImporter.cs>)
- [Assets/Mirror/Editor/Weaver/EntryPointILPostProcessor/ILPostProcessorReflectionImporterProvider.cs](<Assets/Mirror/Editor/Weaver/EntryPointILPostProcessor/ILPostProcessorReflectionImporterProvider.cs>)
- [Assets/Mirror/Editor/Weaver/Extensions.cs](<Assets/Mirror/Editor/Weaver/Extensions.cs>)
- [Assets/Mirror/Editor/Weaver/Helpers.cs](<Assets/Mirror/Editor/Weaver/Helpers.cs>)
- [Assets/Mirror/Editor/Weaver/Logger.cs](<Assets/Mirror/Editor/Weaver/Logger.cs>)
- [Assets/Mirror/Editor/Weaver/Processors/CommandProcessor.cs](<Assets/Mirror/Editor/Weaver/Processors/CommandProcessor.cs>)
- [Assets/Mirror/Editor/Weaver/Processors/MethodProcessor.cs](<Assets/Mirror/Editor/Weaver/Processors/MethodProcessor.cs>)
- [Assets/Mirror/Editor/Weaver/Processors/MonoBehaviourProcessor.cs](<Assets/Mirror/Editor/Weaver/Processors/MonoBehaviourProcessor.cs>)
- [Assets/Mirror/Editor/Weaver/Processors/NetworkBehaviourProcessor.cs](<Assets/Mirror/Editor/Weaver/Processors/NetworkBehaviourProcessor.cs>)
- [Assets/Mirror/Editor/Weaver/Processors/ReaderWriterProcessor.cs](<Assets/Mirror/Editor/Weaver/Processors/ReaderWriterProcessor.cs>)
- [Assets/Mirror/Editor/Weaver/Processors/RpcProcessor.cs](<Assets/Mirror/Editor/Weaver/Processors/RpcProcessor.cs>)
- [Assets/Mirror/Editor/Weaver/Processors/ServerClientAttributeProcessor.cs](<Assets/Mirror/Editor/Weaver/Processors/ServerClientAttributeProcessor.cs>)
- [Assets/Mirror/Editor/Weaver/Processors/SyncObjectInitializer.cs](<Assets/Mirror/Editor/Weaver/Processors/SyncObjectInitializer.cs>)
- [Assets/Mirror/Editor/Weaver/Processors/SyncObjectProcessor.cs](<Assets/Mirror/Editor/Weaver/Processors/SyncObjectProcessor.cs>)
- [Assets/Mirror/Editor/Weaver/Processors/SyncVarAttributeAccessReplacer.cs](<Assets/Mirror/Editor/Weaver/Processors/SyncVarAttributeAccessReplacer.cs>)
- [Assets/Mirror/Editor/Weaver/Processors/SyncVarAttributeProcessor.cs](<Assets/Mirror/Editor/Weaver/Processors/SyncVarAttributeProcessor.cs>)
- [Assets/Mirror/Editor/Weaver/Processors/TargetRpcProcessor.cs](<Assets/Mirror/Editor/Weaver/Processors/TargetRpcProcessor.cs>)
- [Assets/Mirror/Editor/Weaver/Readers.cs](<Assets/Mirror/Editor/Weaver/Readers.cs>)
- [Assets/Mirror/Editor/Weaver/Resolvers.cs](<Assets/Mirror/Editor/Weaver/Resolvers.cs>)
- [Assets/Mirror/Editor/Weaver/SyncVarAccessLists.cs](<Assets/Mirror/Editor/Weaver/SyncVarAccessLists.cs>)
- [Assets/Mirror/Editor/Weaver/TypeReferenceComparer.cs](<Assets/Mirror/Editor/Weaver/TypeReferenceComparer.cs>)
- [Assets/Mirror/Editor/Weaver/Weaver.cs](<Assets/Mirror/Editor/Weaver/Weaver.cs>)
- [Assets/Mirror/Editor/Weaver/WeaverExceptions.cs](<Assets/Mirror/Editor/Weaver/WeaverExceptions.cs>)
- [Assets/Mirror/Editor/Weaver/WeaverTypes.cs](<Assets/Mirror/Editor/Weaver/WeaverTypes.cs>)
- [Assets/Mirror/Editor/Weaver/Writers.cs](<Assets/Mirror/Editor/Weaver/Writers.cs>)
- [Assets/Mirror/Editor/Welcome.cs](<Assets/Mirror/Editor/Welcome.cs>)
- [Assets/Mirror/Examples/_Common/Controllers/ControllerUIBase.cs](<Assets/Mirror/Examples/_Common/Controllers/ControllerUIBase.cs>)
- [Assets/Mirror/Examples/_Common/Controllers/FlyerController/FlyerControllerBase.cs](<Assets/Mirror/Examples/_Common/Controllers/FlyerController/FlyerControllerBase.cs>)
- [Assets/Mirror/Examples/_Common/Controllers/FlyerController/FlyerControllerReliable.cs](<Assets/Mirror/Examples/_Common/Controllers/FlyerController/FlyerControllerReliable.cs>)
- [Assets/Mirror/Examples/_Common/Controllers/FlyerController/FlyerControllerUI.cs](<Assets/Mirror/Examples/_Common/Controllers/FlyerController/FlyerControllerUI.cs>)
- [Assets/Mirror/Examples/_Common/Controllers/FlyerController/FlyerControllerUnreliable.cs](<Assets/Mirror/Examples/_Common/Controllers/FlyerController/FlyerControllerUnreliable.cs>)
- [Assets/Mirror/Examples/_Common/Controllers/PlayerController/PlayerControllerBase.cs](<Assets/Mirror/Examples/_Common/Controllers/PlayerController/PlayerControllerBase.cs>)
- [Assets/Mirror/Examples/_Common/Controllers/PlayerController/PlayerControllerHybrid.cs](<Assets/Mirror/Examples/_Common/Controllers/PlayerController/PlayerControllerHybrid.cs>)
- [Assets/Mirror/Examples/_Common/Controllers/PlayerController/PlayerControllerReliable.cs](<Assets/Mirror/Examples/_Common/Controllers/PlayerController/PlayerControllerReliable.cs>)
- [Assets/Mirror/Examples/_Common/Controllers/PlayerController/PlayerControllerUI.cs](<Assets/Mirror/Examples/_Common/Controllers/PlayerController/PlayerControllerUI.cs>)
- [Assets/Mirror/Examples/_Common/Controllers/PlayerController/PlayerControllerUnreliable.cs](<Assets/Mirror/Examples/_Common/Controllers/PlayerController/PlayerControllerUnreliable.cs>)
- [Assets/Mirror/Examples/_Common/Controllers/PlayerControllerRB/PlayerControllerRBBase.cs](<Assets/Mirror/Examples/_Common/Controllers/PlayerControllerRB/PlayerControllerRBBase.cs>)
- [Assets/Mirror/Examples/_Common/Controllers/PlayerControllerRB/PlayerControllerRBHybrid.cs](<Assets/Mirror/Examples/_Common/Controllers/PlayerControllerRB/PlayerControllerRBHybrid.cs>)
- [Assets/Mirror/Examples/_Common/Controllers/PlayerControllerRB/PlayerControllerRBReliable.cs](<Assets/Mirror/Examples/_Common/Controllers/PlayerControllerRB/PlayerControllerRBReliable.cs>)
- [Assets/Mirror/Examples/_Common/Controllers/PlayerControllerRB/PlayerControllerRBUI.cs](<Assets/Mirror/Examples/_Common/Controllers/PlayerControllerRB/PlayerControllerRBUI.cs>)
- [Assets/Mirror/Examples/_Common/Controllers/PlayerControllerRB/PlayerControllerRBUnreliable.cs](<Assets/Mirror/Examples/_Common/Controllers/PlayerControllerRB/PlayerControllerRBUnreliable.cs>)
- [Assets/Mirror/Examples/_Common/Controllers/TankController/TankControllerBase.cs](<Assets/Mirror/Examples/_Common/Controllers/TankController/TankControllerBase.cs>)
- [Assets/Mirror/Examples/_Common/Controllers/TankController/TankControllerHybrid.cs](<Assets/Mirror/Examples/_Common/Controllers/TankController/TankControllerHybrid.cs>)
- [Assets/Mirror/Examples/_Common/Controllers/TankController/TankControllerReliable.cs](<Assets/Mirror/Examples/_Common/Controllers/TankController/TankControllerReliable.cs>)
- [Assets/Mirror/Examples/_Common/Controllers/TankController/TankControllerUI.cs](<Assets/Mirror/Examples/_Common/Controllers/TankController/TankControllerUI.cs>)
- [Assets/Mirror/Examples/_Common/Controllers/TankController/TankControllerUnreliable.cs](<Assets/Mirror/Examples/_Common/Controllers/TankController/TankControllerUnreliable.cs>)
- [Assets/Mirror/Examples/_Common/Controllers/TankController/TankHealth.cs](<Assets/Mirror/Examples/_Common/Controllers/TankController/TankHealth.cs>)
- [Assets/Mirror/Examples/_Common/Controllers/TankController/TankTurretBase.cs](<Assets/Mirror/Examples/_Common/Controllers/TankController/TankTurretBase.cs>)
- [Assets/Mirror/Examples/_Common/Controllers/TankController/TankTurretHybrid.cs](<Assets/Mirror/Examples/_Common/Controllers/TankController/TankTurretHybrid.cs>)
- [Assets/Mirror/Examples/_Common/Controllers/TankController/TankTurretReliable.cs](<Assets/Mirror/Examples/_Common/Controllers/TankController/TankTurretReliable.cs>)
- [Assets/Mirror/Examples/_Common/Controllers/TankController/TankTurretUnreliable.cs](<Assets/Mirror/Examples/_Common/Controllers/TankController/TankTurretUnreliable.cs>)
- [Assets/Mirror/Examples/_Common/Controllers/TankController/TurretUI.cs](<Assets/Mirror/Examples/_Common/Controllers/TankController/TurretUI.cs>)
- [Assets/Mirror/Examples/_Common/Projectiles/TankProjectile/TankProjectile.cs](<Assets/Mirror/Examples/_Common/Projectiles/TankProjectile/TankProjectile.cs>)
- [Assets/Mirror/Examples/_Common/Scripts/CanvasNetworkManagerHUD/CanvasNetworkManagerHUD.cs](<Assets/Mirror/Examples/_Common/Scripts/CanvasNetworkManagerHUD/CanvasNetworkManagerHUD.cs>)
- [Assets/Mirror/Examples/_Common/Scripts/FaceCamera.cs](<Assets/Mirror/Examples/_Common/Scripts/FaceCamera.cs>)
- [Assets/Mirror/Examples/_Common/Scripts/FPS.cs](<Assets/Mirror/Examples/_Common/Scripts/FPS.cs>)
- [Assets/Mirror/Examples/_Common/Scripts/PerlinNoise.cs](<Assets/Mirror/Examples/_Common/Scripts/PerlinNoise.cs>)
- [Assets/Mirror/Examples/_Common/Scripts/PhysicsSimulator/PhysicsSimulator.cs](<Assets/Mirror/Examples/_Common/Scripts/PhysicsSimulator/PhysicsSimulator.cs>)
- [Assets/Mirror/Examples/_Common/Scripts/PlayerCamera.cs](<Assets/Mirror/Examples/_Common/Scripts/PlayerCamera.cs>)
- [Assets/Mirror/Examples/_Common/Scripts/RandomColor.cs](<Assets/Mirror/Examples/_Common/Scripts/RandomColor.cs>)
- [Assets/Mirror/Examples/_Common/Scripts/Respawn.cs](<Assets/Mirror/Examples/_Common/Scripts/Respawn.cs>)
- [Assets/Mirror/Examples/AdditiveLevels/Scripts/AdditiveLevelsNetworkManager.cs](<Assets/Mirror/Examples/AdditiveLevels/Scripts/AdditiveLevelsNetworkManager.cs>)
- [Assets/Mirror/Examples/AdditiveLevels/Scripts/FadeInOut.cs](<Assets/Mirror/Examples/AdditiveLevels/Scripts/FadeInOut.cs>)
- [Assets/Mirror/Examples/AdditiveLevels/Scripts/LookAtMainCamera.cs](<Assets/Mirror/Examples/AdditiveLevels/Scripts/LookAtMainCamera.cs>)
- [Assets/Mirror/Examples/AdditiveLevels/Scripts/Portal.cs](<Assets/Mirror/Examples/AdditiveLevels/Scripts/Portal.cs>)
- [Assets/Mirror/Examples/AdditiveScenes/Scripts/AdditiveNetworkManager.cs](<Assets/Mirror/Examples/AdditiveScenes/Scripts/AdditiveNetworkManager.cs>)
- [Assets/Mirror/Examples/AdditiveScenes/Scripts/ShootingTankBehaviour.cs](<Assets/Mirror/Examples/AdditiveScenes/Scripts/ShootingTankBehaviour.cs>)
- [Assets/Mirror/Examples/AdditiveScenes/Scripts/ZoneHandler.cs](<Assets/Mirror/Examples/AdditiveScenes/Scripts/ZoneHandler.cs>)
- [Assets/Mirror/Examples/AutoLANClientController/Scripts/AutoLANNetworkDiscovery.cs](<Assets/Mirror/Examples/AutoLANClientController/Scripts/AutoLANNetworkDiscovery.cs>)
- [Assets/Mirror/Examples/AutoLANClientController/Scripts/AutoLANNetworkManager.cs](<Assets/Mirror/Examples/AutoLANClientController/Scripts/AutoLANNetworkManager.cs>)
- [Assets/Mirror/Examples/AutoLANClientController/Scripts/CanvasHUD.cs](<Assets/Mirror/Examples/AutoLANClientController/Scripts/CanvasHUD.cs>)
- [Assets/Mirror/Examples/AutoLANClientController/Scripts/NetworkSceneScript.cs](<Assets/Mirror/Examples/AutoLANClientController/Scripts/NetworkSceneScript.cs>)
- [Assets/Mirror/Examples/Basic/Scripts/BasicNetManager.cs](<Assets/Mirror/Examples/Basic/Scripts/BasicNetManager.cs>)
- [Assets/Mirror/Examples/Basic/Scripts/CanvasUI.cs](<Assets/Mirror/Examples/Basic/Scripts/CanvasUI.cs>)
- [Assets/Mirror/Examples/Basic/Scripts/Player.cs](<Assets/Mirror/Examples/Basic/Scripts/Player.cs>)
- [Assets/Mirror/Examples/Basic/Scripts/PlayerUI.cs](<Assets/Mirror/Examples/Basic/Scripts/PlayerUI.cs>)
- [Assets/Mirror/Examples/Benchmark/Scripts/BenchmarkNetworkManager.cs](<Assets/Mirror/Examples/Benchmark/Scripts/BenchmarkNetworkManager.cs>)
- [Assets/Mirror/Examples/Benchmark/Scripts/MonsterMovement.cs](<Assets/Mirror/Examples/Benchmark/Scripts/MonsterMovement.cs>)
- [Assets/Mirror/Examples/Benchmark/Scripts/PlayerMovement.cs](<Assets/Mirror/Examples/Benchmark/Scripts/PlayerMovement.cs>)
- [Assets/Mirror/Examples/BenchmarkIdle/BenchmarkIdleNetworkManager.cs](<Assets/Mirror/Examples/BenchmarkIdle/BenchmarkIdleNetworkManager.cs>)
- [Assets/Mirror/Examples/BenchmarkIdle/Npc.cs](<Assets/Mirror/Examples/BenchmarkIdle/Npc.cs>)
- [Assets/Mirror/Examples/BenchmarkIdle/Player.cs](<Assets/Mirror/Examples/BenchmarkIdle/Player.cs>)
- [Assets/Mirror/Examples/BenchmarkPrediction/NetworkManagerPredictionBenchmark.cs](<Assets/Mirror/Examples/BenchmarkPrediction/NetworkManagerPredictionBenchmark.cs>)
- [Assets/Mirror/Examples/BenchmarkPrediction/RandomForce.cs](<Assets/Mirror/Examples/BenchmarkPrediction/RandomForce.cs>)
- [Assets/Mirror/Examples/BenchmarkStinkySteak/Dependencies/netcode-benchmarker-util/Runtime/Scripts/BehaviourConfig.cs](<Assets/Mirror/Examples/BenchmarkStinkySteak/Dependencies/netcode-benchmarker-util/Runtime/Scripts/BehaviourConfig.cs>)
- [Assets/Mirror/Examples/BenchmarkStinkySteak/Dependencies/netcode-benchmarker-util/Runtime/Scripts/BehaviourWrapper/IMoveWrapper.cs](<Assets/Mirror/Examples/BenchmarkStinkySteak/Dependencies/netcode-benchmarker-util/Runtime/Scripts/BehaviourWrapper/IMoveWrapper.cs>)
- [Assets/Mirror/Examples/BenchmarkStinkySteak/Dependencies/netcode-benchmarker-util/Runtime/Scripts/BehaviourWrapper/SinMoveYWrapper.cs](<Assets/Mirror/Examples/BenchmarkStinkySteak/Dependencies/netcode-benchmarker-util/Runtime/Scripts/BehaviourWrapper/SinMoveYWrapper.cs>)
- [Assets/Mirror/Examples/BenchmarkStinkySteak/Dependencies/netcode-benchmarker-util/Runtime/Scripts/BehaviourWrapper/SinRandomMoveWrapper.cs](<Assets/Mirror/Examples/BenchmarkStinkySteak/Dependencies/netcode-benchmarker-util/Runtime/Scripts/BehaviourWrapper/SinRandomMoveWrapper.cs>)
- [Assets/Mirror/Examples/BenchmarkStinkySteak/Dependencies/netcode-benchmarker-util/Runtime/Scripts/BehaviourWrapper/WanderMoveWrapper.cs](<Assets/Mirror/Examples/BenchmarkStinkySteak/Dependencies/netcode-benchmarker-util/Runtime/Scripts/BehaviourWrapper/WanderMoveWrapper.cs>)
- [Assets/Mirror/Examples/BenchmarkStinkySteak/Dependencies/netcode-benchmarker-util/Runtime/Scripts/RandomVector3.cs](<Assets/Mirror/Examples/BenchmarkStinkySteak/Dependencies/netcode-benchmarker-util/Runtime/Scripts/RandomVector3.cs>)
- [Assets/Mirror/Examples/BenchmarkStinkySteak/Dependencies/netcode-benchmarker-util/Runtime/Scripts/UI/BaseGUIGame.cs](<Assets/Mirror/Examples/BenchmarkStinkySteak/Dependencies/netcode-benchmarker-util/Runtime/Scripts/UI/BaseGUIGame.cs>)
- [Assets/Mirror/Examples/BenchmarkStinkySteak/Dependencies/Unity-Simulation-Timer/Runtime/PauseableSimulationTimer.cs](<Assets/Mirror/Examples/BenchmarkStinkySteak/Dependencies/Unity-Simulation-Timer/Runtime/PauseableSimulationTimer.cs>)
- [Assets/Mirror/Examples/BenchmarkStinkySteak/Dependencies/Unity-Simulation-Timer/Runtime/SimulationTimer.cs](<Assets/Mirror/Examples/BenchmarkStinkySteak/Dependencies/Unity-Simulation-Timer/Runtime/SimulationTimer.cs>)
- [Assets/Mirror/Examples/BenchmarkStinkySteak/Scripts/GUIGame.cs](<Assets/Mirror/Examples/BenchmarkStinkySteak/Scripts/GUIGame.cs>)
- [Assets/Mirror/Examples/BenchmarkStinkySteak/Scripts/SineMoveRandomBehaviour.cs](<Assets/Mirror/Examples/BenchmarkStinkySteak/Scripts/SineMoveRandomBehaviour.cs>)
- [Assets/Mirror/Examples/BenchmarkStinkySteak/Scripts/SineMoveYBehaviour.cs](<Assets/Mirror/Examples/BenchmarkStinkySteak/Scripts/SineMoveYBehaviour.cs>)
- [Assets/Mirror/Examples/BenchmarkStinkySteak/Scripts/WanderMoveBehaviour.cs](<Assets/Mirror/Examples/BenchmarkStinkySteak/Scripts/WanderMoveBehaviour.cs>)
- [Assets/Mirror/Examples/Billiards/Ball/RedBall.cs](<Assets/Mirror/Examples/Billiards/Ball/RedBall.cs>)
- [Assets/Mirror/Examples/Billiards/Ball/WhiteBall.cs](<Assets/Mirror/Examples/Billiards/Ball/WhiteBall.cs>)
- [Assets/Mirror/Examples/BilliardsPredicted/Ball/Pockets.cs](<Assets/Mirror/Examples/BilliardsPredicted/Ball/Pockets.cs>)
- [Assets/Mirror/Examples/BilliardsPredicted/Ball/RedBallPredicted.cs](<Assets/Mirror/Examples/BilliardsPredicted/Ball/RedBallPredicted.cs>)
- [Assets/Mirror/Examples/BilliardsPredicted/Ball/WhiteBallPredicted.cs](<Assets/Mirror/Examples/BilliardsPredicted/Ball/WhiteBallPredicted.cs>)
- [Assets/Mirror/Examples/BilliardsPredicted/Player/PlayerPredicted.cs](<Assets/Mirror/Examples/BilliardsPredicted/Player/PlayerPredicted.cs>)
- [Assets/Mirror/Examples/CCU/CCUNetworkManager.cs](<Assets/Mirror/Examples/CCU/CCUNetworkManager.cs>)
- [Assets/Mirror/Examples/CCU/Monster.cs](<Assets/Mirror/Examples/CCU/Monster.cs>)
- [Assets/Mirror/Examples/CCU/Player.cs](<Assets/Mirror/Examples/CCU/Player.cs>)
- [Assets/Mirror/Examples/CharacterSelection/Scripts/CanvasReferencer.cs](<Assets/Mirror/Examples/CharacterSelection/Scripts/CanvasReferencer.cs>)
- [Assets/Mirror/Examples/CharacterSelection/Scripts/CharacterData.cs](<Assets/Mirror/Examples/CharacterSelection/Scripts/CharacterData.cs>)
- [Assets/Mirror/Examples/CharacterSelection/Scripts/CharacterSelection.cs](<Assets/Mirror/Examples/CharacterSelection/Scripts/CharacterSelection.cs>)
- [Assets/Mirror/Examples/CharacterSelection/Scripts/NetworkManagerCharacterSelection.cs](<Assets/Mirror/Examples/CharacterSelection/Scripts/NetworkManagerCharacterSelection.cs>)
- [Assets/Mirror/Examples/CharacterSelection/Scripts/PlayerEmpty.cs](<Assets/Mirror/Examples/CharacterSelection/Scripts/PlayerEmpty.cs>)
- [Assets/Mirror/Examples/CharacterSelection/Scripts/SceneCamera.cs](<Assets/Mirror/Examples/CharacterSelection/Scripts/SceneCamera.cs>)
- [Assets/Mirror/Examples/CharacterSelection/Scripts/SceneReferencer.cs](<Assets/Mirror/Examples/CharacterSelection/Scripts/SceneReferencer.cs>)
- [Assets/Mirror/Examples/CharacterSelection/Scripts/ScriptAnimations.cs](<Assets/Mirror/Examples/CharacterSelection/Scripts/ScriptAnimations.cs>)
- [Assets/Mirror/Examples/CharacterSelection/Scripts/StaticVariables.cs](<Assets/Mirror/Examples/CharacterSelection/Scripts/StaticVariables.cs>)
- [Assets/Mirror/Examples/Chat/Scripts/ChatAuthenticator.cs](<Assets/Mirror/Examples/Chat/Scripts/ChatAuthenticator.cs>)
- [Assets/Mirror/Examples/Chat/Scripts/ChatNetworkManager.cs](<Assets/Mirror/Examples/Chat/Scripts/ChatNetworkManager.cs>)
- [Assets/Mirror/Examples/Chat/Scripts/ChatUI.cs](<Assets/Mirror/Examples/Chat/Scripts/ChatUI.cs>)
- [Assets/Mirror/Examples/Chat/Scripts/LoginUI.cs](<Assets/Mirror/Examples/Chat/Scripts/LoginUI.cs>)
- [Assets/Mirror/Examples/Chat/Scripts/Player.cs](<Assets/Mirror/Examples/Chat/Scripts/Player.cs>)
- [Assets/Mirror/Examples/CouchCoop/Scripts/CameraViewForAll.cs](<Assets/Mirror/Examples/CouchCoop/Scripts/CameraViewForAll.cs>)
- [Assets/Mirror/Examples/CouchCoop/Scripts/CanvasScript.cs](<Assets/Mirror/Examples/CouchCoop/Scripts/CanvasScript.cs>)
- [Assets/Mirror/Examples/CouchCoop/Scripts/CouchPlayer.cs](<Assets/Mirror/Examples/CouchCoop/Scripts/CouchPlayer.cs>)
- [Assets/Mirror/Examples/CouchCoop/Scripts/CouchPlayerManager.cs](<Assets/Mirror/Examples/CouchCoop/Scripts/CouchPlayerManager.cs>)
- [Assets/Mirror/Examples/CouchCoop/Scripts/MovingPlatform.cs](<Assets/Mirror/Examples/CouchCoop/Scripts/MovingPlatform.cs>)
- [Assets/Mirror/Examples/CouchCoop/Scripts/PlatformMovement.cs](<Assets/Mirror/Examples/CouchCoop/Scripts/PlatformMovement.cs>)
- [Assets/Mirror/Examples/EdgegapLobby/Scripts/UILobbyCreate.cs](<Assets/Mirror/Examples/EdgegapLobby/Scripts/UILobbyCreate.cs>)
- [Assets/Mirror/Examples/EdgegapLobby/Scripts/UILobbyEntry.cs](<Assets/Mirror/Examples/EdgegapLobby/Scripts/UILobbyEntry.cs>)
- [Assets/Mirror/Examples/EdgegapLobby/Scripts/UILobbyList.cs](<Assets/Mirror/Examples/EdgegapLobby/Scripts/UILobbyList.cs>)
- [Assets/Mirror/Examples/EdgegapLobby/Scripts/UILobbyStatus.cs](<Assets/Mirror/Examples/EdgegapLobby/Scripts/UILobbyStatus.cs>)
- [Assets/Mirror/Examples/HexSpatialHash/Scripts/Hex2DNetworkManager.cs](<Assets/Mirror/Examples/HexSpatialHash/Scripts/Hex2DNetworkManager.cs>)
- [Assets/Mirror/Examples/HexSpatialHash/Scripts/Hex2DPlayer.cs](<Assets/Mirror/Examples/HexSpatialHash/Scripts/Hex2DPlayer.cs>)
- [Assets/Mirror/Examples/HexSpatialHash/Scripts/Hex2DPlayerCamera.cs](<Assets/Mirror/Examples/HexSpatialHash/Scripts/Hex2DPlayerCamera.cs>)
- [Assets/Mirror/Examples/HexSpatialHash/Scripts/Hex3DNetworkManager.cs](<Assets/Mirror/Examples/HexSpatialHash/Scripts/Hex3DNetworkManager.cs>)
- [Assets/Mirror/Examples/HexSpatialHash/Scripts/Hex3DPlayer.cs](<Assets/Mirror/Examples/HexSpatialHash/Scripts/Hex3DPlayer.cs>)
- [Assets/Mirror/Examples/LagCompensation/Capture2D.cs](<Assets/Mirror/Examples/LagCompensation/Capture2D.cs>)
- [Assets/Mirror/Examples/LagCompensation/ClientCube.cs](<Assets/Mirror/Examples/LagCompensation/ClientCube.cs>)
- [Assets/Mirror/Examples/LagCompensation/ServerCube.cs](<Assets/Mirror/Examples/LagCompensation/ServerCube.cs>)
- [Assets/Mirror/Examples/LagCompensation/Snapshot3D.cs](<Assets/Mirror/Examples/LagCompensation/Snapshot3D.cs>)
- [Assets/Mirror/Examples/MultipleAdditiveScenes/Scripts/MultiSceneNetManager.cs](<Assets/Mirror/Examples/MultipleAdditiveScenes/Scripts/MultiSceneNetManager.cs>)
- [Assets/Mirror/Examples/MultipleAdditiveScenes/Scripts/PhysicsCollision.cs](<Assets/Mirror/Examples/MultipleAdditiveScenes/Scripts/PhysicsCollision.cs>)
- [Assets/Mirror/Examples/MultipleAdditiveScenes/Scripts/PlayerScore.cs](<Assets/Mirror/Examples/MultipleAdditiveScenes/Scripts/PlayerScore.cs>)
- [Assets/Mirror/Examples/MultipleAdditiveScenes/Scripts/Reward.cs](<Assets/Mirror/Examples/MultipleAdditiveScenes/Scripts/Reward.cs>)
- [Assets/Mirror/Examples/MultipleAdditiveScenes/Scripts/Spawner.cs](<Assets/Mirror/Examples/MultipleAdditiveScenes/Scripts/Spawner.cs>)
- [Assets/Mirror/Examples/MultipleMatches/Scripts/CanvasController.cs](<Assets/Mirror/Examples/MultipleMatches/Scripts/CanvasController.cs>)
- [Assets/Mirror/Examples/MultipleMatches/Scripts/CellGUI.cs](<Assets/Mirror/Examples/MultipleMatches/Scripts/CellGUI.cs>)
- [Assets/Mirror/Examples/MultipleMatches/Scripts/MatchController.cs](<Assets/Mirror/Examples/MultipleMatches/Scripts/MatchController.cs>)
- [Assets/Mirror/Examples/MultipleMatches/Scripts/MatchGUI.cs](<Assets/Mirror/Examples/MultipleMatches/Scripts/MatchGUI.cs>)
- [Assets/Mirror/Examples/MultipleMatches/Scripts/MatchMessages.cs](<Assets/Mirror/Examples/MultipleMatches/Scripts/MatchMessages.cs>)
- [Assets/Mirror/Examples/MultipleMatches/Scripts/MatchNetworkManager.cs](<Assets/Mirror/Examples/MultipleMatches/Scripts/MatchNetworkManager.cs>)
- [Assets/Mirror/Examples/MultipleMatches/Scripts/PlayerGUI.cs](<Assets/Mirror/Examples/MultipleMatches/Scripts/PlayerGUI.cs>)
- [Assets/Mirror/Examples/MultipleMatches/Scripts/RoomGUI.cs](<Assets/Mirror/Examples/MultipleMatches/Scripts/RoomGUI.cs>)
- [Assets/Mirror/Examples/PickupsDropsChilds/Scripts/Enumerations.cs](<Assets/Mirror/Examples/PickupsDropsChilds/Scripts/Enumerations.cs>)
- [Assets/Mirror/Examples/PickupsDropsChilds/Scripts/Interfaces/EquippedBall.cs](<Assets/Mirror/Examples/PickupsDropsChilds/Scripts/Interfaces/EquippedBall.cs>)
- [Assets/Mirror/Examples/PickupsDropsChilds/Scripts/Interfaces/EquippedBat.cs](<Assets/Mirror/Examples/PickupsDropsChilds/Scripts/Interfaces/EquippedBat.cs>)
- [Assets/Mirror/Examples/PickupsDropsChilds/Scripts/Interfaces/EquippedBox.cs](<Assets/Mirror/Examples/PickupsDropsChilds/Scripts/Interfaces/EquippedBox.cs>)
- [Assets/Mirror/Examples/PickupsDropsChilds/Scripts/Interfaces/IEquipped.cs](<Assets/Mirror/Examples/PickupsDropsChilds/Scripts/Interfaces/IEquipped.cs>)
- [Assets/Mirror/Examples/PickupsDropsChilds/Scripts/PickupsDropsChilds.cs](<Assets/Mirror/Examples/PickupsDropsChilds/Scripts/PickupsDropsChilds.cs>)
- [Assets/Mirror/Examples/PickupsDropsChilds/Scripts/SceneObject.cs](<Assets/Mirror/Examples/PickupsDropsChilds/Scripts/SceneObject.cs>)
- [Assets/Mirror/Examples/PlayerTest/PlayerTestNetMan.cs](<Assets/Mirror/Examples/PlayerTest/PlayerTestNetMan.cs>)
- [Assets/Mirror/Examples/Pong/Scripts/Ball.cs](<Assets/Mirror/Examples/Pong/Scripts/Ball.cs>)
- [Assets/Mirror/Examples/Pong/Scripts/NetworkManagerPong.cs](<Assets/Mirror/Examples/Pong/Scripts/NetworkManagerPong.cs>)
- [Assets/Mirror/Examples/Pong/Scripts/Player.cs](<Assets/Mirror/Examples/Pong/Scripts/Player.cs>)
- [Assets/Mirror/Examples/RigidbodyBenchmark/Scripts/AddForce.cs](<Assets/Mirror/Examples/RigidbodyBenchmark/Scripts/AddForce.cs>)
- [Assets/Mirror/Examples/RigidbodyBenchmark/Scripts/AutoForce.cs](<Assets/Mirror/Examples/RigidbodyBenchmark/Scripts/AutoForce.cs>)
- [Assets/Mirror/Examples/RigidbodyBenchmark/Scripts/RigidbodyBenchmarkNetworkManager.cs](<Assets/Mirror/Examples/RigidbodyBenchmark/Scripts/RigidbodyBenchmarkNetworkManager.cs>)
- [Assets/Mirror/Examples/RigidbodyPhysics/Scripts/AddForce.cs](<Assets/Mirror/Examples/RigidbodyPhysics/Scripts/AddForce.cs>)
- [Assets/Mirror/Examples/Room/Scripts/NetworkRoomManagerExt.cs](<Assets/Mirror/Examples/Room/Scripts/NetworkRoomManagerExt.cs>)
- [Assets/Mirror/Examples/Room/Scripts/NetworkRoomPlayerExt.cs](<Assets/Mirror/Examples/Room/Scripts/NetworkRoomPlayerExt.cs>)
- [Assets/Mirror/Examples/Room/Scripts/PlayerScore.cs](<Assets/Mirror/Examples/Room/Scripts/PlayerScore.cs>)
- [Assets/Mirror/Examples/Room/Scripts/Reward.cs](<Assets/Mirror/Examples/Room/Scripts/Reward.cs>)
- [Assets/Mirror/Examples/Room/Scripts/Spawner.cs](<Assets/Mirror/Examples/Room/Scripts/Spawner.cs>)
- [Assets/Mirror/Examples/Snapshot Interpolation/ClientCube.cs](<Assets/Mirror/Examples/Snapshot Interpolation/ClientCube.cs>)
- [Assets/Mirror/Examples/Snapshot Interpolation/ServerCube.cs](<Assets/Mirror/Examples/Snapshot Interpolation/ServerCube.cs>)
- [Assets/Mirror/Examples/Snapshot Interpolation/Snapshot3D.cs](<Assets/Mirror/Examples/Snapshot Interpolation/Snapshot3D.cs>)
- [Assets/Mirror/Examples/StackedPrediction/NetworkManagerStackedPrediction.cs](<Assets/Mirror/Examples/StackedPrediction/NetworkManagerStackedPrediction.cs>)
- [Assets/Mirror/Examples/StackedPrediction/PlayerForce.cs](<Assets/Mirror/Examples/StackedPrediction/PlayerForce.cs>)
- [Assets/Mirror/Examples/SyncDirection/Player.cs](<Assets/Mirror/Examples/SyncDirection/Player.cs>)
- [Assets/Mirror/Examples/Tanks/Scripts/Box.cs](<Assets/Mirror/Examples/Tanks/Scripts/Box.cs>)
- [Assets/Mirror/Examples/Tanks/Scripts/Projectile.cs](<Assets/Mirror/Examples/Tanks/Scripts/Projectile.cs>)
- [Assets/Mirror/Examples/Tanks/Scripts/Tank.cs](<Assets/Mirror/Examples/Tanks/Scripts/Tank.cs>)
- [Assets/Mirror/Examples/TankTheftAuto/Scripts/TankAuthority.cs](<Assets/Mirror/Examples/TankTheftAuto/Scripts/TankAuthority.cs>)
- [Assets/Mirror/Examples/TankTheftAuto/Scripts/TankTheftAutoNetMan.cs](<Assets/Mirror/Examples/TankTheftAuto/Scripts/TankTheftAutoNetMan.cs>)
- [Assets/Mirror/Examples/TopDownShooter/Scripts/CameraTopDown.cs](<Assets/Mirror/Examples/TopDownShooter/Scripts/CameraTopDown.cs>)
- [Assets/Mirror/Examples/TopDownShooter/Scripts/CanvasHUD.cs](<Assets/Mirror/Examples/TopDownShooter/Scripts/CanvasHUD.cs>)
- [Assets/Mirror/Examples/TopDownShooter/Scripts/CanvasTopDown.cs](<Assets/Mirror/Examples/TopDownShooter/Scripts/CanvasTopDown.cs>)
- [Assets/Mirror/Examples/TopDownShooter/Scripts/EnemyTopDown.cs](<Assets/Mirror/Examples/TopDownShooter/Scripts/EnemyTopDown.cs>)
- [Assets/Mirror/Examples/TopDownShooter/Scripts/NetworkTopDown.cs](<Assets/Mirror/Examples/TopDownShooter/Scripts/NetworkTopDown.cs>)
- [Assets/Mirror/Examples/TopDownShooter/Scripts/PlayerTopDown.cs](<Assets/Mirror/Examples/TopDownShooter/Scripts/PlayerTopDown.cs>)
- [Assets/Mirror/Examples/TopDownShooter/Scripts/RespawnPortal.cs](<Assets/Mirror/Examples/TopDownShooter/Scripts/RespawnPortal.cs>)
- [Assets/Mirror/Hosting/Edgegap/Dependencies/HttpEncoder.cs](<Assets/Mirror/Hosting/Edgegap/Dependencies/HttpEncoder.cs>)
- [Assets/Mirror/Hosting/Edgegap/Dependencies/HttpUtility.cs](<Assets/Mirror/Hosting/Edgegap/Dependencies/HttpUtility.cs>)
- [Assets/Mirror/Hosting/Edgegap/Editor/Api/EdgegapApiBase.cs](<Assets/Mirror/Hosting/Edgegap/Editor/Api/EdgegapApiBase.cs>)
- [Assets/Mirror/Hosting/Edgegap/Editor/Api/EdgegapAppApi.cs](<Assets/Mirror/Hosting/Edgegap/Editor/Api/EdgegapAppApi.cs>)
- [Assets/Mirror/Hosting/Edgegap/Editor/Api/EdgegapDeploymentsApi.cs](<Assets/Mirror/Hosting/Edgegap/Editor/Api/EdgegapDeploymentsApi.cs>)
- [Assets/Mirror/Hosting/Edgegap/Editor/Api/EdgegapIpApi.cs](<Assets/Mirror/Hosting/Edgegap/Editor/Api/EdgegapIpApi.cs>)
- [Assets/Mirror/Hosting/Edgegap/Editor/Api/EdgegapWizardApi.cs](<Assets/Mirror/Hosting/Edgegap/Editor/Api/EdgegapWizardApi.cs>)
- [Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/AppPortsData.cs](<Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/AppPortsData.cs>)
- [Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/DeploymentPortsData.cs](<Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/DeploymentPortsData.cs>)
- [Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/LocationData.cs](<Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/LocationData.cs>)
- [Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/ProtocolType.cs](<Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/ProtocolType.cs>)
- [Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/Requests/CreateAppRequest.cs](<Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/Requests/CreateAppRequest.cs>)
- [Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/Requests/CreateAppVersionRequest.cs](<Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/Requests/CreateAppVersionRequest.cs>)
- [Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/Requests/CreateDeploymentRequest.cs](<Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/Requests/CreateDeploymentRequest.cs>)
- [Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/Requests/UpdateAppVersionRequest.cs](<Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/Requests/UpdateAppVersionRequest.cs>)
- [Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/Results/CreateDeploymentResult.cs](<Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/Results/CreateDeploymentResult.cs>)
- [Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/Results/EdgegapErrorResult.cs](<Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/Results/EdgegapErrorResult.cs>)
- [Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/Results/EdgegapHttpResult.cs](<Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/Results/EdgegapHttpResult.cs>)
- [Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/Results/GetAppsResult.cs](<Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/Results/GetAppsResult.cs>)
- [Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/Results/GetAppVersionsResult.cs](<Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/Results/GetAppVersionsResult.cs>)
- [Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/Results/GetCreateAppResult.cs](<Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/Results/GetCreateAppResult.cs>)
- [Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/Results/GetDeploymentResult.cs](<Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/Results/GetDeploymentResult.cs>)
- [Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/Results/GetDeploymentsResult.cs](<Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/Results/GetDeploymentsResult.cs>)
- [Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/Results/GetDeploymentStatusResult.cs](<Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/Results/GetDeploymentStatusResult.cs>)
- [Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/Results/GetRegistryCredentialsResult.cs](<Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/Results/GetRegistryCredentialsResult.cs>)
- [Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/Results/GetYourPublicIpResult.cs](<Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/Results/GetYourPublicIpResult.cs>)
- [Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/Results/StopActiveDeploymentResult.cs](<Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/Results/StopActiveDeploymentResult.cs>)
- [Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/Results/UpsertAppVersionResult.cs](<Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/Results/UpsertAppVersionResult.cs>)
- [Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/SessionData.cs](<Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/SessionData.cs>)
- [Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/VersionData.cs](<Assets/Mirror/Hosting/Edgegap/Editor/Api/Models/VersionData.cs>)
- [Assets/Mirror/Hosting/Edgegap/Editor/ButtonShaker.cs](<Assets/Mirror/Hosting/Edgegap/Editor/ButtonShaker.cs>)
- [Assets/Mirror/Hosting/Edgegap/Editor/CustomPopupContent.cs](<Assets/Mirror/Hosting/Edgegap/Editor/CustomPopupContent.cs>)
- [Assets/Mirror/Hosting/Edgegap/Editor/EdgegapBuildUtils.cs](<Assets/Mirror/Hosting/Edgegap/Editor/EdgegapBuildUtils.cs>)
- [Assets/Mirror/Hosting/Edgegap/Editor/EdgegapServerDataManager.cs](<Assets/Mirror/Hosting/Edgegap/Editor/EdgegapServerDataManager.cs>)
- [Assets/Mirror/Hosting/Edgegap/Editor/EdgegapWindowMetadata.cs](<Assets/Mirror/Hosting/Edgegap/Editor/EdgegapWindowMetadata.cs>)
- [Assets/Mirror/Hosting/Edgegap/Editor/EdgegapWindowV2.cs](<Assets/Mirror/Hosting/Edgegap/Editor/EdgegapWindowV2.cs>)
- [Assets/Mirror/Hosting/Edgegap/Editor/GithubRelease.cs](<Assets/Mirror/Hosting/Edgegap/Editor/GithubRelease.cs>)
- [Assets/Mirror/Hosting/Edgegap/Editor/PackageJSON.cs](<Assets/Mirror/Hosting/Edgegap/Editor/PackageJSON.cs>)
- [Assets/Mirror/Hosting/Edgegap/Enums/ApiEnvironment.cs](<Assets/Mirror/Hosting/Edgegap/Enums/ApiEnvironment.cs>)
- [Assets/Mirror/Hosting/Edgegap/Enums/ServerStatus.cs](<Assets/Mirror/Hosting/Edgegap/Enums/ServerStatus.cs>)
- [Assets/Mirror/Hosting/Edgegap/Enums/ToolState.cs](<Assets/Mirror/Hosting/Edgegap/Enums/ToolState.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/AppVersionUpdatePatchData.cs](<Assets/Mirror/Hosting/Edgegap/Models/AppVersionUpdatePatchData.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/DeployPostData.cs](<Assets/Mirror/Hosting/Edgegap/Models/DeployPostData.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/ApiModelContainercrashdata.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/ApiModelContainercrashdata.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/ApiModelContainerlogs.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/ApiModelContainerlogs.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/AppCreation.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/AppCreation.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/Application.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/Application.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/ApplicationPatch.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/ApplicationPatch.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/ApplicationPost.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/ApplicationPost.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/Applications.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/Applications.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/AppVersion.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/AppVersion.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/AppVersionCreateSessionConfig.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/AppVersionCreateSessionConfig.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/AppVersionEnv.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/AppVersionEnv.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/AppVersionPort.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/AppVersionPort.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/AppVersionProbe.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/AppVersionProbe.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/AppVersions.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/AppVersions.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/AppVersionUpdate.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/AppVersionUpdate.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/AppVersionUpdateSessionConfig.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/AppVersionUpdateSessionConfig.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/AppVersionWhitelistEntry.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/AppVersionWhitelistEntry.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/AppVersionWhitelistEntryPayload.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/AppVersionWhitelistEntryPayload.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/AppVersionWhitelistEntrySuccess.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/AppVersionWhitelistEntrySuccess.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/AppVersionWhitelistResponse.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/AppVersionWhitelistResponse.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/BaseModel.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/BaseModel.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/BulkSessionDelete.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/BulkSessionDelete.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/BulkSessionPost.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/BulkSessionPost.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/ComponentCredentials.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/ComponentCredentials.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/ContainerLogStorageModel.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/ContainerLogStorageModel.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/CustomBulkSessionModel.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/CustomBulkSessionModel.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/CustomBulkSessionsModel.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/CustomBulkSessionsModel.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/CustomSessionDeleteModel.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/CustomSessionDeleteModel.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/CustomSessionModel.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/CustomSessionModel.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/Delete.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/Delete.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/DeployEnvModel.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/DeployEnvModel.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/Deployment.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/Deployment.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/DeploymentLocation.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/DeploymentLocation.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/Deployments.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/Deployments.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/DeploymentSessionContext.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/DeploymentSessionContext.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/DeployModel.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/DeployModel.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/Error.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/Error.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/GeoIpListModel.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/GeoIpListModel.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/Location.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/Location.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/LocationModel.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/LocationModel.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/Locations.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/Locations.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerComponentCreate.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerComponentCreate.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerComponentEnvListResponse.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerComponentEnvListResponse.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerComponentEnvsCreate.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerComponentEnvsCreate.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerComponentEnvsResponse.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerComponentEnvsResponse.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerComponentEnvsUpdate.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerComponentEnvsUpdate.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerComponentListResponse.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerComponentListResponse.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerComponentResponse.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerComponentResponse.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerComponentUpdate.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerComponentUpdate.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerCreate.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerCreate.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerListResponse.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerListResponse.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerManagedReleaseCreate.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerManagedReleaseCreate.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerManagedReleaseResponse.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerManagedReleaseResponse.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerManagedReleaseUpdate.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerManagedReleaseUpdate.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerReleaseConfigCreate.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerReleaseConfigCreate.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerReleaseConfigResponse.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerReleaseConfigResponse.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerReleaseConfigUpdate.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerReleaseConfigUpdate.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerReleaseCreate.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerReleaseCreate.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerReleaseCreateBase.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerReleaseCreateBase.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerReleaseResponse.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerReleaseResponse.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerReleaseResponseBase.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerReleaseResponseBase.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerReleaseUpdate.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerReleaseUpdate.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerReleaseUpdateBase.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerReleaseUpdateBase.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerResponse.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerResponse.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerUpdate.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/MatchmakerUpdate.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/MetricsModel.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/MetricsModel.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/MetricsResponse.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/MetricsResponse.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/Monitor.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/Monitor.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/NetworkMetricsModel.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/NetworkMetricsModel.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/Pagination.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/Pagination.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/Paginator.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/Paginator.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/PatchSessionModel.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/PatchSessionModel.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/PortMapping.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/PortMapping.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/Request.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/Request.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/SelectorEnvModel.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/SelectorEnvModel.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/SelectorModel.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/SelectorModel.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/SessionContext.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/SessionContext.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/SessionDelete.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/SessionDelete.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/SessionGet.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/SessionGet.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/SessionModel.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/SessionModel.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/SessionRequest.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/SessionRequest.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/Sessions.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/Sessions.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/SessionUser.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/SessionUser.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/SessionUserContext.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/SessionUserContext.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/StaticSites.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/StaticSites.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/StaticSitesList.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/StaticSitesList.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/Status.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/Status.cs>)
- [Assets/Mirror/Hosting/Edgegap/Models/SDK/TotalMetricsModel.cs](<Assets/Mirror/Hosting/Edgegap/Models/SDK/TotalMetricsModel.cs>)
- [Assets/Mirror/Hosting/Edgegap/Newtonsoft_Package_Patch.cs](<Assets/Mirror/Hosting/Edgegap/Newtonsoft_Package_Patch.cs>)
- [Assets/Mirror/Transports/Edgegap/EdgegapLobby/EdgegapLobbyKcpTransport.cs](<Assets/Mirror/Transports/Edgegap/EdgegapLobby/EdgegapLobbyKcpTransport.cs>)
- [Assets/Mirror/Transports/Edgegap/EdgegapLobby/LobbyApi.cs](<Assets/Mirror/Transports/Edgegap/EdgegapLobby/LobbyApi.cs>)
- [Assets/Mirror/Transports/Edgegap/EdgegapLobby/LobbyServiceCreateDialogue.cs](<Assets/Mirror/Transports/Edgegap/EdgegapLobby/LobbyServiceCreateDialogue.cs>)
- [Assets/Mirror/Transports/Edgegap/EdgegapLobby/LobbyTransportInspector.cs](<Assets/Mirror/Transports/Edgegap/EdgegapLobby/LobbyTransportInspector.cs>)
- [Assets/Mirror/Transports/Edgegap/EdgegapLobby/Models/ListLobbiesResponse.cs](<Assets/Mirror/Transports/Edgegap/EdgegapLobby/Models/ListLobbiesResponse.cs>)
- [Assets/Mirror/Transports/Edgegap/EdgegapLobby/Models/Lobby.cs](<Assets/Mirror/Transports/Edgegap/EdgegapLobby/Models/Lobby.cs>)
- [Assets/Mirror/Transports/Edgegap/EdgegapLobby/Models/LobbyBrief.cs](<Assets/Mirror/Transports/Edgegap/EdgegapLobby/Models/LobbyBrief.cs>)
- [Assets/Mirror/Transports/Edgegap/EdgegapLobby/Models/LobbyCreateRequest.cs](<Assets/Mirror/Transports/Edgegap/EdgegapLobby/Models/LobbyCreateRequest.cs>)
- [Assets/Mirror/Transports/Edgegap/EdgegapLobby/Models/LobbyIdRequest.cs](<Assets/Mirror/Transports/Edgegap/EdgegapLobby/Models/LobbyIdRequest.cs>)
- [Assets/Mirror/Transports/Edgegap/EdgegapLobby/Models/LobbyJoinOrLeaveRequest.cs](<Assets/Mirror/Transports/Edgegap/EdgegapLobby/Models/LobbyJoinOrLeaveRequest.cs>)
- [Assets/Mirror/Transports/Edgegap/EdgegapLobby/Models/LobbyUpdateRequest.cs](<Assets/Mirror/Transports/Edgegap/EdgegapLobby/Models/LobbyUpdateRequest.cs>)
- [Assets/Mirror/Transports/Edgegap/EdgegapRelay/EdgegapKcpClient.cs](<Assets/Mirror/Transports/Edgegap/EdgegapRelay/EdgegapKcpClient.cs>)
- [Assets/Mirror/Transports/Edgegap/EdgegapRelay/EdgegapKcpServer.cs](<Assets/Mirror/Transports/Edgegap/EdgegapRelay/EdgegapKcpServer.cs>)
- [Assets/Mirror/Transports/Edgegap/EdgegapRelay/EdgegapKcpTransport.cs](<Assets/Mirror/Transports/Edgegap/EdgegapRelay/EdgegapKcpTransport.cs>)
- [Assets/Mirror/Transports/Edgegap/EdgegapRelay/Protocol.cs](<Assets/Mirror/Transports/Edgegap/EdgegapRelay/Protocol.cs>)
- [Assets/Mirror/Transports/Edgegap/EdgegapRelay/RelayCredentialsFromArgs.cs](<Assets/Mirror/Transports/Edgegap/EdgegapRelay/RelayCredentialsFromArgs.cs>)
- [Assets/Mirror/Transports/Encryption/Editor/EncryptionTransportInspector.cs](<Assets/Mirror/Transports/Encryption/Editor/EncryptionTransportInspector.cs>)
- [Assets/Mirror/Transports/Encryption/EncryptedConnection.cs](<Assets/Mirror/Transports/Encryption/EncryptedConnection.cs>)
- [Assets/Mirror/Transports/Encryption/EncryptionCredentials.cs](<Assets/Mirror/Transports/Encryption/EncryptionCredentials.cs>)
- [Assets/Mirror/Transports/Encryption/EncryptionTransport.cs](<Assets/Mirror/Transports/Encryption/EncryptionTransport.cs>)
- [Assets/Mirror/Transports/Encryption/PubKeyInfo.cs](<Assets/Mirror/Transports/Encryption/PubKeyInfo.cs>)
- [Assets/Mirror/Transports/Encryption/ThreadedEncryptionKcpTransport.cs](<Assets/Mirror/Transports/Encryption/ThreadedEncryptionKcpTransport.cs>)
- [Assets/Mirror/Transports/KCP/kcp2k/empty/KcpServerNonAlloc.cs](<Assets/Mirror/Transports/KCP/kcp2k/empty/KcpServerNonAlloc.cs>)
- [Assets/Mirror/Transports/KCP/kcp2k/highlevel/Common.cs](<Assets/Mirror/Transports/KCP/kcp2k/highlevel/Common.cs>)
- [Assets/Mirror/Transports/KCP/kcp2k/highlevel/ErrorCode.cs](<Assets/Mirror/Transports/KCP/kcp2k/highlevel/ErrorCode.cs>)
- [Assets/Mirror/Transports/KCP/kcp2k/highlevel/Extensions.cs](<Assets/Mirror/Transports/KCP/kcp2k/highlevel/Extensions.cs>)
- [Assets/Mirror/Transports/KCP/kcp2k/highlevel/KcpChannel.cs](<Assets/Mirror/Transports/KCP/kcp2k/highlevel/KcpChannel.cs>)
- [Assets/Mirror/Transports/KCP/kcp2k/highlevel/KcpClient.cs](<Assets/Mirror/Transports/KCP/kcp2k/highlevel/KcpClient.cs>)
- [Assets/Mirror/Transports/KCP/kcp2k/highlevel/KcpConfig.cs](<Assets/Mirror/Transports/KCP/kcp2k/highlevel/KcpConfig.cs>)
- [Assets/Mirror/Transports/KCP/kcp2k/highlevel/KcpHeader.cs](<Assets/Mirror/Transports/KCP/kcp2k/highlevel/KcpHeader.cs>)
- [Assets/Mirror/Transports/KCP/kcp2k/highlevel/KcpPeer.cs](<Assets/Mirror/Transports/KCP/kcp2k/highlevel/KcpPeer.cs>)
- [Assets/Mirror/Transports/KCP/kcp2k/highlevel/KcpServer.cs](<Assets/Mirror/Transports/KCP/kcp2k/highlevel/KcpServer.cs>)
- [Assets/Mirror/Transports/KCP/kcp2k/highlevel/KcpServerConnection.cs](<Assets/Mirror/Transports/KCP/kcp2k/highlevel/KcpServerConnection.cs>)
- [Assets/Mirror/Transports/KCP/kcp2k/highlevel/KcpState.cs](<Assets/Mirror/Transports/KCP/kcp2k/highlevel/KcpState.cs>)
- [Assets/Mirror/Transports/KCP/kcp2k/highlevel/Log.cs](<Assets/Mirror/Transports/KCP/kcp2k/highlevel/Log.cs>)
- [Assets/Mirror/Transports/KCP/kcp2k/kcp/AckItem.cs](<Assets/Mirror/Transports/KCP/kcp2k/kcp/AckItem.cs>)
- [Assets/Mirror/Transports/KCP/kcp2k/kcp/AssemblyInfo.cs](<Assets/Mirror/Transports/KCP/kcp2k/kcp/AssemblyInfo.cs>)
- [Assets/Mirror/Transports/KCP/kcp2k/kcp/Kcp.cs](<Assets/Mirror/Transports/KCP/kcp2k/kcp/Kcp.cs>)
- [Assets/Mirror/Transports/KCP/kcp2k/kcp/Pool.cs](<Assets/Mirror/Transports/KCP/kcp2k/kcp/Pool.cs>)
- [Assets/Mirror/Transports/KCP/kcp2k/kcp/Segment.cs](<Assets/Mirror/Transports/KCP/kcp2k/kcp/Segment.cs>)
- [Assets/Mirror/Transports/KCP/kcp2k/kcp/Utils.cs](<Assets/Mirror/Transports/KCP/kcp2k/kcp/Utils.cs>)
- [Assets/Mirror/Transports/KCP/KcpTransport.cs](<Assets/Mirror/Transports/KCP/KcpTransport.cs>)
- [Assets/Mirror/Transports/KCP/ThreadedKcpTransport.cs](<Assets/Mirror/Transports/KCP/ThreadedKcpTransport.cs>)
- [Assets/Mirror/Transports/Latency/LatencySimulation.cs](<Assets/Mirror/Transports/Latency/LatencySimulation.cs>)
- [Assets/Mirror/Transports/Middleware/MiddlewareTransport.cs](<Assets/Mirror/Transports/Middleware/MiddlewareTransport.cs>)
- [Assets/Mirror/Transports/Multiplex/MultiplexTransport.cs](<Assets/Mirror/Transports/Multiplex/MultiplexTransport.cs>)
- [Assets/Mirror/Transports/SimpleWeb/Editor/ClientWebsocketSettingsDrawer.cs](<Assets/Mirror/Transports/SimpleWeb/Editor/ClientWebsocketSettingsDrawer.cs>)
- [Assets/Mirror/Transports/SimpleWeb/SimpleWeb/AssemblyInfo.cs](<Assets/Mirror/Transports/SimpleWeb/SimpleWeb/AssemblyInfo.cs>)
- [Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Client/ClientWebsocketSettings.cs](<Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Client/ClientWebsocketSettings.cs>)
- [Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Client/SimpleWebClient.cs](<Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Client/SimpleWebClient.cs>)
- [Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Client/StandAlone/ClientHandshake.cs](<Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Client/StandAlone/ClientHandshake.cs>)
- [Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Client/StandAlone/ClientSslHelper.cs](<Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Client/StandAlone/ClientSslHelper.cs>)
- [Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Client/StandAlone/WebSocketClientStandAlone.cs](<Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Client/StandAlone/WebSocketClientStandAlone.cs>)
- [Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Client/Webgl/SimpleWebJSLib.cs](<Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Client/Webgl/SimpleWebJSLib.cs>)
- [Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Client/Webgl/WebSocketClientWebGl.cs](<Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Client/Webgl/WebSocketClientWebGl.cs>)
- [Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Common/BufferPool.cs](<Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Common/BufferPool.cs>)
- [Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Common/Connection.cs](<Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Common/Connection.cs>)
- [Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Common/Constants.cs](<Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Common/Constants.cs>)
- [Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Common/EventType.cs](<Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Common/EventType.cs>)
- [Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Common/Log.cs](<Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Common/Log.cs>)
- [Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Common/Message.cs](<Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Common/Message.cs>)
- [Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Common/MessageProcessor.cs](<Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Common/MessageProcessor.cs>)
- [Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Common/ReadHelper.cs](<Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Common/ReadHelper.cs>)
- [Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Common/ReceiveLoop.cs](<Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Common/ReceiveLoop.cs>)
- [Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Common/Request.cs](<Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Common/Request.cs>)
- [Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Common/SendLoop.cs](<Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Common/SendLoop.cs>)
- [Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Common/TcpConfig.cs](<Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Common/TcpConfig.cs>)
- [Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Common/Utils.cs](<Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Common/Utils.cs>)
- [Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Server/ServerHandshake.cs](<Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Server/ServerHandshake.cs>)
- [Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Server/ServerSslHelper.cs](<Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Server/ServerSslHelper.cs>)
- [Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Server/SimpleWebServer.cs](<Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Server/SimpleWebServer.cs>)
- [Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Server/WebSocketServer.cs](<Assets/Mirror/Transports/SimpleWeb/SimpleWeb/Server/WebSocketServer.cs>)
- [Assets/Mirror/Transports/SimpleWeb/SimpleWeb/SslConfigLoader.cs](<Assets/Mirror/Transports/SimpleWeb/SimpleWeb/SslConfigLoader.cs>)
- [Assets/Mirror/Transports/SimpleWeb/SimpleWebTransport.cs](<Assets/Mirror/Transports/SimpleWeb/SimpleWebTransport.cs>)
- [Assets/Mirror/Transports/Telepathy/Telepathy/Client.cs](<Assets/Mirror/Transports/Telepathy/Telepathy/Client.cs>)
- [Assets/Mirror/Transports/Telepathy/Telepathy/Common.cs](<Assets/Mirror/Transports/Telepathy/Telepathy/Common.cs>)
- [Assets/Mirror/Transports/Telepathy/Telepathy/ConnectionState.cs](<Assets/Mirror/Transports/Telepathy/Telepathy/ConnectionState.cs>)
- [Assets/Mirror/Transports/Telepathy/Telepathy/EventType.cs](<Assets/Mirror/Transports/Telepathy/Telepathy/EventType.cs>)
- [Assets/Mirror/Transports/Telepathy/Telepathy/Log.cs](<Assets/Mirror/Transports/Telepathy/Telepathy/Log.cs>)
- [Assets/Mirror/Transports/Telepathy/Telepathy/MagnificentReceivePipe.cs](<Assets/Mirror/Transports/Telepathy/Telepathy/MagnificentReceivePipe.cs>)
- [Assets/Mirror/Transports/Telepathy/Telepathy/MagnificentSendPipe.cs](<Assets/Mirror/Transports/Telepathy/Telepathy/MagnificentSendPipe.cs>)
- [Assets/Mirror/Transports/Telepathy/Telepathy/NetworkStreamExtensions.cs](<Assets/Mirror/Transports/Telepathy/Telepathy/NetworkStreamExtensions.cs>)
- [Assets/Mirror/Transports/Telepathy/Telepathy/Pool.cs](<Assets/Mirror/Transports/Telepathy/Telepathy/Pool.cs>)
- [Assets/Mirror/Transports/Telepathy/Telepathy/Server.cs](<Assets/Mirror/Transports/Telepathy/Telepathy/Server.cs>)
- [Assets/Mirror/Transports/Telepathy/Telepathy/ThreadFunctions.cs](<Assets/Mirror/Transports/Telepathy/Telepathy/ThreadFunctions.cs>)
- [Assets/Mirror/Transports/Telepathy/Telepathy/Utils.cs](<Assets/Mirror/Transports/Telepathy/Telepathy/Utils.cs>)
- [Assets/Mirror/Transports/Telepathy/TelepathyTransport.cs](<Assets/Mirror/Transports/Telepathy/TelepathyTransport.cs>)
- [Assets/Mirror/Transports/Threaded/ThreadedTransport.cs](<Assets/Mirror/Transports/Threaded/ThreadedTransport.cs>)

</details>

<details>
<summary>SciFi Warehouse Kit — 5 scripts</summary>

- [Assets/SciFi Warehouse Kit/Demo/Scripts/LightFlicker.cs](<Assets/SciFi Warehouse Kit/Demo/Scripts/LightFlicker.cs>)
- [Assets/SciFi Warehouse Kit/Demo/Scripts/MouseComponent.cs](<Assets/SciFi Warehouse Kit/Demo/Scripts/MouseComponent.cs>)
- [Assets/SciFi Warehouse Kit/Demo/Scripts/PlayerMovement.cs](<Assets/SciFi Warehouse Kit/Demo/Scripts/PlayerMovement.cs>)
- [Assets/SciFi Warehouse Kit/Demo/Scripts/PlayRandomSound.cs](<Assets/SciFi Warehouse Kit/Demo/Scripts/PlayRandomSound.cs>)
- [Assets/SciFi Warehouse Kit/Demo/Scripts/PushPhysics.cs](<Assets/SciFi Warehouse Kit/Demo/Scripts/PushPhysics.cs>)

</details>

<details>
<summary>Scripts — 24 scripts</summary>

- [Assets/Scripts/Characters/CourierCharacterController.cs](<Assets/Scripts/Characters/CourierCharacterController.cs>)
- [Assets/Scripts/Characters/CourierThirdPersonCamera.cs](<Assets/Scripts/Characters/CourierThirdPersonCamera.cs>)
- [Assets/Scripts/Characters/PlayableCharacterProfile.cs](<Assets/Scripts/Characters/PlayableCharacterProfile.cs>)
- [Assets/Scripts/Characters/PlayableCharacterSpawnZone.cs](<Assets/Scripts/Characters/PlayableCharacterSpawnZone.cs>)
- [Assets/Scripts/CityPeopleSidewalkWalker.cs](<Assets/Scripts/CityPeopleSidewalkWalker.cs>)
- [Assets/Scripts/Gameplay/BarrioTrafficVehicle.cs](<Assets/Scripts/Gameplay/BarrioTrafficVehicle.cs>)
- [Assets/Scripts/Gameplay/CourierPackageInteractor.cs](<Assets/Scripts/Gameplay/CourierPackageInteractor.cs>)
- [Assets/Scripts/Gameplay/DeliveryGuideVisual.cs](<Assets/Scripts/Gameplay/DeliveryGuideVisual.cs>)
- [Assets/Scripts/Gameplay/DeliveryOrderManager.cs](<Assets/Scripts/Gameplay/DeliveryOrderManager.cs>)
- [Assets/Scripts/Gameplay/DeliveryPoint.cs](<Assets/Scripts/Gameplay/DeliveryPoint.cs>)
- [Assets/Scripts/Gameplay/DeliveryScoringCalculator.cs](<Assets/Scripts/Gameplay/DeliveryScoringCalculator.cs>)
- [Assets/Scripts/Gameplay/PackageInteractable.cs](<Assets/Scripts/Gameplay/PackageInteractable.cs>)
- [Assets/Scripts/Gameplay/ScenarioAutoAdvance.cs](<Assets/Scripts/Gameplay/ScenarioAutoAdvance.cs>)
- [Assets/Scripts/Networking/RepartoNetworkCourier.cs](<Assets/Scripts/Networking/RepartoNetworkCourier.cs>)
- [Assets/Scripts/Networking/RepartoNetworkManager.cs](<Assets/Scripts/Networking/RepartoNetworkManager.cs>)
- [Assets/Scripts/Networking/RepartoRoomPlayer.cs](<Assets/Scripts/Networking/RepartoRoomPlayer.cs>)
- [Assets/Scripts/Persistence/FirebasePersistenceService.cs](<Assets/Scripts/Persistence/FirebasePersistenceService.cs>)
- [Assets/Scripts/Persistence/PersistenceBootstrap.cs](<Assets/Scripts/Persistence/PersistenceBootstrap.cs>)
- [Assets/Scripts/Persistence/RoundResultsCoordinator.cs](<Assets/Scripts/Persistence/RoundResultsCoordinator.cs>)
- [Assets/Scripts/Persistence/RoundSnapshot.cs](<Assets/Scripts/Persistence/RoundSnapshot.cs>)
- [Assets/Scripts/UI/ArcadeButtonFX.cs](<Assets/Scripts/UI/ArcadeButtonFX.cs>)
- [Assets/Scripts/UI/LobbyDataModels.cs](<Assets/Scripts/UI/LobbyDataModels.cs>)
- [Assets/Scripts/UI/MenuLobbyUIController.cs](<Assets/Scripts/UI/MenuLobbyUIController.cs>)
- [Assets/Scripts/UI/MirrorLobbyAdapter.cs](<Assets/Scripts/UI/MirrorLobbyAdapter.cs>)

</details>

<details>
<summary>ScriptTemplates — 1 scripts</summary>

- [Assets/ScriptTemplates/Editor/MoveToAssetsFolder.cs](<Assets/ScriptTemplates/Editor/MoveToAssetsFolder.cs>)

</details>

<details>
<summary>Synty — 6 scripts</summary>

- [Assets/Synty/PolygonGeneric/Shaders/InterfaceOverrides/Editor/polygonShader_UI.cs](<Assets/Synty/PolygonGeneric/Shaders/InterfaceOverrides/Editor/polygonShader_UI.cs>)
- [Assets/Synty/PolygonGeneric/Shaders/InterfaceOverrides/Editor/PolygonShaderGUI.cs](<Assets/Synty/PolygonGeneric/Shaders/InterfaceOverrides/Editor/PolygonShaderGUI.cs>)
- [Assets/Synty/PolygonGeneric/Shaders/InterfaceOverrides/Editor/polygonShaderTransparent_UI.cs](<Assets/Synty/PolygonGeneric/Shaders/InterfaceOverrides/Editor/polygonShaderTransparent_UI.cs>)
- [Assets/Synty/PolygonGeneric/Shaders/InterfaceOverrides/Editor/PolygonTransparencyShaderGUI.cs](<Assets/Synty/PolygonGeneric/Shaders/InterfaceOverrides/Editor/PolygonTransparencyShaderGUI.cs>)
- [Assets/Synty/SyntyPackageHelper/Editor/SyntyPackageHelper.cs](<Assets/Synty/SyntyPackageHelper/Editor/SyntyPackageHelper.cs>)
- [Assets/Synty/SyntyPackageHelper/Editor/SyntyPackageHelperConfig.cs](<Assets/Synty/SyntyPackageHelper/Editor/SyntyPackageHelperConfig.cs>)

</details>

<details>
<summary>TutorialInfo — 2 scripts</summary>

- [Assets/TutorialInfo/Scripts/Editor/ReadmeEditor.cs](<Assets/TutorialInfo/Scripts/Editor/ReadmeEditor.cs>)
- [Assets/TutorialInfo/Scripts/Readme.cs](<Assets/TutorialInfo/Scripts/Readme.cs>)

</details>

