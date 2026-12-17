# Actualización de Persistencia Firebase y Menú de Salida en Build

**Proyecto:** `Proyecto_U2` (Reparto a contrarreloj)  
**Motor:** Unity `6000.3.26f1`  
**Proyecto Firebase:** `reparto-a-contrarreloj` (Cloud Firestore + Authentication Anónimo)  
**Fecha:** 16 de diciembre de 2026

---

## 1. Resumen de lo implementado

En esta actualización se rediseñó el flujo de guardado en **Firebase Cloud Firestore** y el control de salida de la partida para cumplir tres objetivos clave:

1. **Guardado incremental tras cada entrega y al finalizar la escena**, evitando que se pierda el progreso si la partida termina antes de que el reloj de 10 minutos llegue a cero.
2. **Menú de pausa y salida funcional desde la Build** (`ESC` / botón en pantalla / botones de fin de ronda / cierre de ventana), asegurando que todos los datos acumulados hasta ese instante se sincronicen antes de volver al menú o cerrar el ejecutable.
3. **Solución al bloqueo de conexión en escritorio (LevelDB `LOCK`)**, permitiendo ejecutar la Build junto con Unity Editor o múltiples ventanas cooperativas (Mirror) en la misma PC sin bloquear el envío de datos a Firestore.

---

## 2. Flujo de guardado: por entrega y por cierre de escena

### 2.1. Emisión de eventos de progreso y cierre (`DeliveryOrderManager.cs`)
- **Después de cada entrega (`RoundProgressUpdated`):**
  - En cuanto un pedido se entrega en `Deliver(...)` (y en los clientes de Mirror apenas se replica el nuevo valor de `delivered`), se genera un `RoundSnapshot` con `isCompleted = false`.
- **Al finalizar o abandonar la escena (`RoundCompleted` / `FinalizeSceneIfNeeded`):**
  - Se genera un `RoundSnapshot` definitivo con `isCompleted = true` en cualquiera de estos casos:
    1. El cronómetro de la ronda llega a `0`.
    2. El escenario avanza automáticamente al siguiente mapa (`ScenarioAutoAdvance.cs`, de `Barrio` a `ZonaIndustrial`).
    3. El jugador elige **Volver al Menú** o **Salir del Juego** desde el menú `ESC`.
    4. La escena se descarga (`SceneManager.sceneUnloaded` / `OnDestroy`) o se cierra la aplicación (`OnApplicationQuit` / `Application.wantsToQuit`).

### 2.2. Transacción incremental sin duplicar estadísticas (`FirebasePersistenceService.cs`)
Todas las entregas ocurridas dentro de una misma ronda comparten el mismo `matchId` en `players/{uid}/matchResults/{matchId}`:

- **Primera entrega de la escena:** crea el documento con `status: "in_progress"` y `startedAt`, e incrementa `matchesPlayed` una única vez.
- **Siguientes entregas:** actualizan el mismo documento `matchId` calculando únicamente los **deltas** respecto a lo último guardado en Firestore:
  - `deltaDeliveries = result.deliveries - previousDeliveries`
  - `deltaTimeBonus = normalizedBonus - previousBonus`
  - De esta forma, `deliveriesTotal` y `timeBonusTotal` en `players/{uid}` nunca se cuentan doble, mientras que `bestScore*` y `fastestDelivery*Seconds` se actualizan en tiempo real.
- **Cierre de la escena:** cambia `status` a `"completed"`, registra `finishedAt` con timestamp del servidor y consolida el récord de menor tiempo promedio (`bestAvgTime*Seconds`).

### 2.3. Cola local sin pérdida ni condiciones de carrera (`RoundResultsCoordinator.cs`)
- Los snapshots se respaldan primero en disco (`%USERPROFILE%/AppData/LocalLow/DefaultCompany/Proyecto_U2/pending-rounds.json`).
- Si el jugador realiza una nueva entrega o cierra la escena mientras Firebase todavía está enviando la entrega anterior, el coordinador **fusiona y actualiza** la entrada en cola para ese `matchId` y envía el estado más reciente inmediatamente después.
- Incluye confirmación de escritura en red (`WaitForPendingWritesAsync`), lectura directa desde servidor (`Source.Server`) y **reintento automático cada 5 segundos** en caso de fallo temporal de conexión.

---

## 3. Menú de salida en la Build y sincronización previa al cierre

Se creó el controlador persistente `Assets/Scripts/UI/GameplayExitController.cs` (instanciado automáticamente por `PersistenceBootstrap` con `DontDestroyOnLoad`, sin necesidad de editar manualmente las escenas):

- **Formas de abrirlo en partida (`Barrio` y `ZonaIndustrial`):**
  - Tecla **`ESC`** en teclado o botón **`Start`** en mando.
  - Botón rápido **`ESC • SALIR`** ubicado en la esquina superior derecha del HUD.
  - Botones **`VOLVER AL MENÚ`** y **`SALIR DEL JUEGO`** integrados directamente en el cartel de **Fin de Ronda**.
- **Comportamiento al abrir el menú:**
  - Libera y muestra el cursor del ratón.
  - Bloquea temporalmente el movimiento del personaje, salto, rotación de cámara, cambio de personaje e interacción con cajas.
  - Muestra en pantalla las entregas y puntos acumulados hasta ese momento.
- **Secuencia segura al salir o volver al menú:**
  1. Si el jugador lleva una caja cargada, la suelta limpiamente (en local o mediante comando Mirror) para no bloquear pedidos cooperativos.
  2. Ejecuta `FinalizeSceneIfNeeded()` para sellar el progreso logrado hasta ese instante.
  3. Ejecuta `FlushPendingBeforeExitCoroutine()` esperando la sincronización con Firebase (con respaldo garantizado en `pending-rounds.json` si no hubiera internet).
  4. Cierra ordenadamente la sesión de Mirror (`StopHost` / `StopClient`) evitando duplicados de `NetworkManager`, y vuelve a `MenuLobby` o cierra el ejecutable (`Application.Quit()`).
- **Protección ante cierre forzado (`Alt+F4` / botón `X` de la ventana):**
  - Intercepta `Application.wantsToQuit`, sella el progreso en disco y sincroniza los envíos pendientes con Firebase antes de permitir que Windows cierre el proceso.

---

## 4. Corrección del bloqueo de conexión Firebase en Windows (LevelDB `LOCK`)

### Causa detectada
El SDK de escritorio de Firestore (`FirebaseCppFirestore.dll`) utiliza por defecto una caché local LevelDB en:
`%LOCALAPPDATA%\firestore\__FIRAPP_DEFAULT\reparto-a-contrarreloj\main\LOCK`

Cuando **Unity Editor** estaba abierto, retenía el bloqueo exclusivo de ese archivo `LOCK`. Al abrir simultáneamente la **Build (`Proyecto_U2.exe`)** o varias instancias para pruebas multijugador en la misma máquina, Firestore no podía adquirir el archivo bloqueado y las escrituras no llegaban a la nube.

### Solución aplicada en `FirebasePersistenceService.cs`
1. Se desactivó la caché LevelDB en disco de Firestore (`db.Settings.PersistenceEnabled = false`), delegando el almacenamiento offline exclusivamente a `pending-rounds.json`.
2. En compilaciones de escritorio (`!UNITY_EDITOR`), cada proceso adquiere automáticamente una ranura aislada (`reparto_build_slot_1` a `slot_8` mediante archivos `.lock` en `Application.persistentDataPath/firebase-slots/`):
   - El jugador principal en su PC reutiliza siempre `slot_1` (conservando su mismo UID anónimo y su perfil entre sesiones), sin chocar jamás con el Editor de Unity.
   - Si se abren 2 o más ventanas de la Build en la misma PC para jugar en cooperativo con Mirror, cada ventana obtiene su propio `FirebaseApp` y UID independiente sin colisionar entre sí.

---

## 5. Estructura de datos en Cloud Firestore

```text
players (colección)
└── {uid} (documento del jugador autenticado anónimamente)
    ├── displayName: string
    ├── createdAt: timestamp
    ├── updatedAt: timestamp
    ├── matchesPlayed: number
    ├── deliveriesTotal: number
    ├── timeBonusTotal: number
    ├── bestScoreBarrio: number
    ├── bestScoreZonaIndustrial: number
    ├── fastestDeliveryBarrioSeconds: number
    ├── fastestDeliveryZonaIndustrialSeconds: number
    ├── bestAvgTimeBarrioSeconds: number
    └── bestAvgTimeZonaIndustrialSeconds: number
    │
    └── matchResults (subcolección)
        └── {matchId} (documento único por ronda jugada)
            ├── sceneId: "Barrio" | "ZonaIndustrial"
            ├── status: "in_progress" | "completed"
            ├── score: number
            ├── baseScore: number
            ├── timeBonusScore: number
            ├── deliveries: number
            ├── averageDeliverySeconds: number
            ├── fastestDeliverySeconds: number
            ├── teamSize: number
            ├── scoringVersion: 2
            ├── startedAt: timestamp
            ├── updatedAt: timestamp
            └── finishedAt: timestamp (se añade al pasar a "completed")
```

---

## 6. Reglas de seguridad actuales de Cloud Firestore

Estas son las reglas activas en Firebase Console que habilitan la creación en la primera entrega (`in_progress`) y las actualizaciones progresivas (`update`) sobre el mismo `matchId` hasta su cierre (`completed`), impidiendo alterar el escenario, reducir puntajes/entregas, reabrir partidas cerradas o eliminar registros:

```javascript
rules_version = '2';
service cloud.firestore {
      match /databases/{database}/documents {
        match /players/{uid} {
          allow read, write: if request.auth != null && request.auth.uid == uid;

          match /matchResults/{matchId} {
            allow read: if request.auth != null && request.auth.uid == uid;

            allow create: if request.auth != null
                          && request.auth.uid == uid
                          && request.resource.data.sceneId in ['Barrio', 'ZonaIndustrial']
                          && request.resource.data.status in ['in_progress', 'completed']
                          && request.resource.data.score is number
                          && request.resource.data.score >= 0
                          && request.resource.data.deliveries is number
                          && request.resource.data.deliveries >= 0;

            allow update: if request.auth != null
                          && request.auth.uid == uid
                          && request.resource.data.sceneId == resource.data.sceneId
                          && request.resource.data.status in ['in_progress', 'completed']
                          && !(resource.data.status == 'completed' && request.resource.data.status == 'in_progress')
                          && request.resource.data.score is number
                          && request.resource.data.score >= resource.data.score
                          && request.resource.data.deliveries is number
                          && request.resource.data.deliveries >= resource.data.deliveries;

            allow delete: if false;
          }
        }
      }
    }
```

---

## 7. Archivos creados y modificados

| Archivo | Cambio principal |
|---|---|
| `Assets/Scripts/Persistence/RoundSnapshot.cs` | Nuevo campo `isCompleted` para distinguir avances por entrega (`in_progress`) del cierre de escena (`completed`). |
| `Assets/Scripts/Persistence/FirebasePersistenceService.cs` | Transacción incremental por deltas (`ApplyRoundDeltaToProfile`), aislamiento por ranuras en Build, `PersistenceEnabled = false`, `WaitForPendingWritesAsync` y trazas de diagnóstico. |
| `Assets/Scripts/Persistence/RoundResultsCoordinator.cs` | Suscripción a entregas y descarga de escena, fusión en cola local por `matchId`, vaciado previo a salida (`FlushPendingBeforeExitCoroutine`) y auto-reintento cada 5 s. |
| `Assets/Scripts/Persistence/PersistenceBootstrap.cs` | Registro automático de `GameplayExitController` y tick de auto-reintento. |
| `Assets/Scripts/Gameplay/DeliveryOrderManager.cs` | Evento `RoundProgressUpdated` tras cada entrega, `FinalizeSceneIfNeeded()` al cerrar escena y botones de salida en el cartel de fin de ronda. |
| `Assets/Scripts/Gameplay/ScenarioAutoAdvance.cs` | Sella la ronda antes de cambiar automáticamente al siguiente escenario y ajusta posición del aviso. |
| `Assets/Scripts/UI/GameplayExitController.cs` | **Nuevo.** Menú de pausa/salida (`ESC` / botón HUD), sincronización previa al cierre e interceptación de `Application.wantsToQuit`. |
| `Assets/Scripts/UI/MenuLobbyUIController.cs` | El botón Salir del menú principal delega en `GameplayExitController` para asegurar cualquier envío pendiente. |
| `Assets/Scripts/Characters/CourierCharacterController.cs` | Bloquea entrada de movimiento y salto cuando el menú `ESC` está abierto. |
| `Assets/Scripts/Characters/CourierThirdPersonCamera.cs` | Bloquea órbita, zoom y vista panorámica cuando el menú `ESC` está abierto. |
| `Assets/Scripts/Characters/PlayableCharacterSpawnZone.cs` | Bloquea atajos `1-4` y `R` mientras el menú `ESC` está abierto. |
| `Assets/Scripts/Gameplay/CourierPackageInteractor.cs` | Bloquea teclas `E` y `Q` mientras el menú `ESC` está abierto. |
| `Assets/Editor/Tests/DeliveryScoringTests.cs` | Prueba unitaria `ApplyRoundDeltaToProfile_IncrementalDeliveriesAndSceneClose_DoNotDoubleCount` para validar que las entregas incrementales y el cierre no dupliquen conteos. |
