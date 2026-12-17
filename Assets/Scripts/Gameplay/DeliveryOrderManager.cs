using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
#if MIRROR_PRESENT
using Mirror;
#endif

public enum PackageType { Liviano, Pesado }
public enum DeliveryOrderState { Disponible, EsperandoCompanero, Transportandose, Entregado, Fallido }

[Serializable]
public sealed class DeliveryOrder
{
    public int orderId;
    public PackageType packageType;
    public int deliveryPointId;
    public DeliveryOrderState state;
    public int basePoints;
    public double spawnedAt;
    public float targetDuration;
    public float distanceMeters;
    public Vector3 origin;
    public readonly List<CourierPackageInteractor> carriers = new List<CourierPackageInteractor>(2);
    public PackageInteractable package;

    public double TargetTime => spawnedAt + targetDuration;
}

#if MIRROR_PRESENT
public struct NetworkOrderSnapshot
{
    public int orderId;
    public PackageType packageType;
    public int deliveryPointId;
    public DeliveryOrderState state;
    public double spawnedAt;
    public float targetDuration;
    public float distanceMeters;
    public Vector3 origin;
    public uint firstCarrier;
    public uint secondCarrier;
}
#endif

/// <summary>Puntaje individual de un repartidor (clave = netId de su personaje; 0 en modo offline).</summary>
[Serializable]
public struct PlayerScoreEntry
{
    public uint netId;
    public int score;
    public int baseScore;
    public int timeBonusScore;
    public int delivered;
    public float totalDeliverySeconds;
    public float fastestDeliverySeconds;
}

[DisallowMultipleComponent]
public sealed class DeliveryOrderManager :
#if MIRROR_PRESENT
    NetworkBehaviour
#else
    MonoBehaviour
#endif
{
    [SerializeField] private Transform packageDepot;
    [SerializeField] private Transform loadingBay;
    [SerializeField] private Transform activePackages;
    [SerializeField] private GameObject lightVisual;
    [SerializeField] private GameObject heavyVisual;
    [SerializeField] private float roundSeconds = 600f;
    [SerializeField] private float interactionRadius = 2.7f;
    [SerializeField] private int simultaneousOrders = 3;
    [SerializeField] private DeliveryScoringConfig scoringConfig = new DeliveryScoringConfig();

    private readonly List<DeliveryOrder> orders = new List<DeliveryOrder>();
    private readonly List<DeliveryPoint> points = new List<DeliveryPoint>();
    private float remaining;

#if MIRROR_PRESENT
    [SyncVar] private double networkRoundEndTime;
    [SyncVar] private string syncedMatchId;
    [SyncVar] private int syncedTeamSize = 1;
    private readonly SyncList<NetworkOrderSnapshot> replicatedOrders = new SyncList<NetworkOrderSnapshot>();
    private readonly SyncList<PlayerScoreEntry> playerScores = new SyncList<PlayerScoreEntry>();
#else
    private string syncedMatchId;
    private int syncedTeamSize = 1;
    private readonly List<PlayerScoreEntry> playerScores = new List<PlayerScoreEntry>();
#endif

    // Puntaje INDIVIDUAL: estas propiedades devuelven siempre los valores del jugador local.
    private int score => LocalEntry.score;
    private int baseScore => LocalEntry.baseScore;
    private int timeBonusScore => LocalEntry.timeBonusScore;
    private int delivered => LocalEntry.delivered;
    private float totalDeliverySeconds => LocalEntry.totalDeliverySeconds;
    private float fastestDeliverySeconds => LocalEntry.fastestDeliverySeconds;

    private PlayerScoreEntry LocalEntry
    {
        get
        {
            uint id = LocalNetId();
            for (int i = 0; i < playerScores.Count; i++)
                if (playerScores[i].netId == id) return playerScores[i];
            return default;
        }
    }

    private static uint LocalNetId()
    {
#if MIRROR_PRESENT
        if ((NetworkClient.active || NetworkServer.active) && NetworkClient.localPlayer != null)
            return NetworkClient.localPlayer.netId;
#endif
        return 0;
    }

    private static uint KeyFor(CourierPackageInteractor courier)
    {
#if MIRROR_PRESENT
        var identity = courier != null ? courier.GetComponent<NetworkIdentity>() : null;
        if (identity != null) return identity.netId;
#endif
        return 0;
    }

    private void AddScoreToPlayer(CourierPackageInteractor courier, DeliveryScoreBreakdown breakdown)
    {
        uint id = KeyFor(courier);
        for (int i = 0; i < playerScores.Count; i++)
        {
            if (playerScores[i].netId != id) continue;
            playerScores[i] = DeliveryScoringCalculator.AddDelivery(playerScores[i], breakdown);
            return;
        }
        playerScores.Add(DeliveryScoringCalculator.AddDelivery(new PlayerScoreEntry { netId = id }, breakdown));
    }

    private int nextId = 1;
    private string message = "Acércate a una caja y pulsa E para recoger";
    private float messageUntil;
    private DeliveryGuideVisual destinationBeacon;
    private PlayableCharacterSpawnZone spawnZone;
    private Texture2D hudPixel;
    private bool roundStarted;
    private string matchId;
    private string cachedSceneName;
    private int lastProgressSavedDeliveries;
    private RoundSnapshot latestProgressResult;
    private RoundSnapshot completedResult;
    private bool initialized;

    public IReadOnlyList<DeliveryOrder> Orders => orders;
    public int Score => score;
    public int BaseScore => baseScore;
    public int TimeBonusScore => timeBonusScore;
    public int DeliveredCount => delivered;
    public float AverageDeliverySeconds => delivered > 0
        ? Mathf.Round((totalDeliverySeconds / delivered) * 100f) / 100f
        : 0f;
    public float FastestDeliverySeconds => fastestDeliverySeconds;
    public DeliveryScoringConfig ScoringConfig => scoringConfig;
    public bool RoundFinished => roundStarted && remaining <= 0f;
    public RoundSnapshot LatestProgressResult => latestProgressResult;
    public RoundSnapshot CompletedResult => completedResult;
    public event Action<RoundSnapshot> RoundProgressUpdated;
    public event Action<RoundSnapshot> RoundCompleted;
    public static event Action<DeliveryOrderManager> ManagerActivated;

    private static double CurrentClock
    {
        get
        {
#if MIRROR_PRESENT
            if (NetworkClient.active || NetworkServer.active) return NetworkTime.time;
#endif
            return Time.timeAsDouble;
        }
    }

    public void Configure(Transform depot, Transform bay, Transform container, GameObject light, GameObject heavy)
    {
        packageDepot = depot;
        loadingBay = bay;
        activePackages = container;
        lightVisual = light;
        heavyVisual = heavy;
    }

    private void OnEnable()
    {
        ManagerActivated?.Invoke(this);
    }

    private void Start()
    {
        InitializeScene();
    }

#if MIRROR_PRESENT
    public override void OnStartClient()
    {
        InitializeScene();
        if (!isServer) ReconcileNetworkOrders();
    }
#endif

    private void InitializeScene()
    {
        if (initialized) return;
        initialized = true;
        cachedSceneName = gameObject.scene.name;
        if (scoringConfig == null) scoringConfig = new DeliveryScoringConfig();

        points.AddRange(FindObjectsByType<DeliveryPoint>(FindObjectsSortMode.None));
        points.RemoveAll(p => p.Id < 1 || p.Trigger == null || !p.gameObject.activeInHierarchy);
        points.Sort((a, b) => a.Id.CompareTo(b.Id));
        spawnZone = FindFirstObjectByType<PlayableCharacterSpawnZone>();
        destinationBeacon = new GameObject("ActiveDeliveryBeacon").AddComponent<DeliveryGuideVisual>();
        destinationBeacon.transform.SetParent(transform, false);
        destinationBeacon.gameObject.SetActive(false);

#if MIRROR_PRESENT
        if (NetworkClient.active && !NetworkServer.active) return;
        if (NetworkServer.active) networkRoundEndTime = NetworkTime.time + roundSeconds;
#endif
        remaining = roundSeconds;
        matchId = Guid.NewGuid().ToString("N");
        syncedMatchId = matchId;
        syncedTeamSize = ResolveCurrentTeamSize();
        roundStarted = true;
        for (int i = 0; i < simultaneousOrders; i++)
            CreateOrder(i == 1 ? PackageType.Pesado : PackageType.Liviano);
    }

    private void Update()
    {
#if MIRROR_PRESENT
        if (NetworkClient.active && !NetworkServer.active)
        {
            if (!initialized) InitializeScene();
            ReconcileNetworkOrders();
            roundStarted = networkRoundEndTime > 0;
            remaining = roundStarted ? Mathf.Max(0f, (float)(networkRoundEndTime - NetworkTime.time)) : roundSeconds;
            UpdatePackagePositions();
            UpdateNavigation();
            if (roundStarted && delivered > lastProgressSavedDeliveries && !string.IsNullOrEmpty(syncedMatchId))
            {
                EmitDeliveryProgress(syncedMatchId, Mathf.Max(1, syncedTeamSize));
            }
            if (roundStarted && remaining <= 0f && completedResult == null && !string.IsNullOrEmpty(syncedMatchId))
            {
                EmitCompletedRound(syncedMatchId, Mathf.Max(1, syncedTeamSize));
            }
            return;
        }
        if (NetworkServer.active)
        {
            remaining = Mathf.Max(0f, (float)(networkRoundEndTime - NetworkTime.time));
            syncedTeamSize = ResolveCurrentTeamSize();
        }
        else
#endif
        remaining = Mathf.Max(0f, remaining - Time.deltaTime);

        if (remaining <= 0f && completedResult != null) return;

        if (roundStarted && delivered > lastProgressSavedDeliveries && !string.IsNullOrEmpty(ResolveActiveMatchId()))
            EmitDeliveryProgress(ResolveActiveMatchId(), ResolveCurrentTeamSize());

        foreach (var o in orders)
        {
            if (o.state == DeliveryOrderState.EsperandoCompanero && o.carriers.Count == 1 &&
                (o.carriers[0] == null || HorizontalDistance(o.carriers[0].transform.position, o.origin) > interactionRadius))
            {
                Release(o);
                o.state = DeliveryOrderState.Disponible;
                Notify($"Pedido {o.orderId} disponible de nuevo");
            }
            if (o.state == DeliveryOrderState.Transportandose && o.package != null)
            {
                if (o.packageType == PackageType.Pesado &&
                    (o.carriers.Count != 2 || o.carriers.Any(c => c == null) ||
                     Vector3.Distance(o.carriers[0].transform.position, o.carriers[1].transform.position) > 4f))
                {
                    Release(o);
                    o.state = DeliveryOrderState.Disponible;
                    o.package.transform.position = o.package.origin;
                    Notify("Pareja separada: paquete devuelto al depósito");
                    continue;
                }
                if (o.carriers.Count == 1)
                    o.package.transform.position = o.carriers[0].CarryPoint.position;
                else if (o.carriers.Count == 2)
                    o.package.transform.position = (o.carriers[0].CarryPoint.position + o.carriers[1].CarryPoint.position) * .5f;
            }
        }

#if MIRROR_PRESENT
        if (NetworkServer.active) foreach (var order in orders) PublishOrder(order);
#endif
        UpdateNavigation();

        if (remaining == 0f)
        {
            foreach (var o in orders)
            {
                if (o.state != DeliveryOrderState.Entregado)
                {
                    Release(o);
                    o.state = DeliveryOrderState.Fallido;
                    if (o.package != null) Destroy(o.package.gameObject);
                }
            }
#if MIRROR_PRESENT
            if (NetworkServer.active) foreach (var order in orders) PublishOrder(order);
#endif
            int teamSize = ResolveCurrentTeamSize();
            syncedTeamSize = teamSize;
            EmitCompletedRound(matchId, teamSize);
        }
    }

    private int ResolveCurrentTeamSize()
    {
#if MIRROR_PRESENT
        if (NetworkServer.active && NetworkServer.connections.Count > 0)
            return Mathf.Max(1, NetworkServer.connections.Count);
#endif
        var lobby = FindFirstObjectByType<MirrorLobbyAdapter>();
        return lobby != null ? Mathf.Max(1, lobby.GetOccupiedCount()) : 1;
    }

    private string ResolveActiveMatchId()
    {
        return !string.IsNullOrEmpty(matchId) ? matchId : syncedMatchId;
    }

    private RoundSnapshot BuildSnapshot(string roundMatchId, int teamSize, bool isCompleted)
    {
        string sceneName = !string.IsNullOrEmpty(cachedSceneName) ? cachedSceneName : gameObject.scene.name;
        return new RoundSnapshot(
            roundMatchId,
            sceneName,
            score,
            baseScore,
            timeBonusScore,
            delivered,
            AverageDeliverySeconds,
            fastestDeliverySeconds,
            Mathf.Max(1, teamSize),
            DateTime.UtcNow.ToString("o"),
            isCompleted);
    }

    private void EmitDeliveryProgress(string roundMatchId, int teamSize)
    {
        if (string.IsNullOrEmpty(roundMatchId) || completedResult != null) return;
        lastProgressSavedDeliveries = delivered;
        latestProgressResult = BuildSnapshot(roundMatchId, teamSize, isCompleted: false);
        RoundProgressUpdated?.Invoke(latestProgressResult);
    }

    private void EmitCompletedRound(string roundMatchId, int teamSize)
    {
        if (completedResult != null || string.IsNullOrEmpty(roundMatchId)) return;
        lastProgressSavedDeliveries = delivered;
        completedResult = BuildSnapshot(roundMatchId, teamSize, isCompleted: true);
        latestProgressResult = completedResult;
        RoundCompleted?.Invoke(completedResult);
    }

    public void FinalizeSceneIfNeeded()
    {
        if (!roundStarted || completedResult != null) return;
        string activeMatchId = ResolveActiveMatchId();
        if (string.IsNullOrEmpty(activeMatchId)) return;

        // Si el jugador jugó y sale o cambia de escena (o terminó con entregas / tiempo agotado),
        // sellamos el resultado final de la escena para no perder datos ni dejar la ronda abierta.
        if (delivered <= 0 && remaining > 0f) return;

        int teamSize = Mathf.Max(1, syncedTeamSize > 0 ? syncedTeamSize : ResolveCurrentTeamSize());
        EmitCompletedRound(activeMatchId, teamSize);
    }

    public DeliveryScoreBreakdown EvaluateLiveOrder(DeliveryOrder order)
    {
        if (order == null)
            return new DeliveryScoreBreakdown(0, 0, 0f, 1f, 0f);

        float elapsed = Mathf.Max(0f, (float)(CurrentClock - order.spawnedAt));
        float target = order.targetDuration > 0.1f
            ? order.targetDuration
            : DeliveryScoringCalculator.CalculateTargetDuration(scoringConfig, order.packageType, order.distanceMeters);
        return DeliveryScoringCalculator.EvaluateDelivery(scoringConfig, order.packageType, elapsed, target);
    }

    private void CreateOrder(PackageType type)
    {
        if (points.Count == 0 || packageDepot == null) return;
        var point = points[(nextId - 1) % points.Count];
        int orderNumber = nextId++;
        Vector3 origin = (type == PackageType.Pesado && loadingBay != null ? loadingBay.position : packageDepot.position)
                         + new Vector3((orderNumber % 3 - 1) * 2.1f, 1.0f, 1.5f);
        Vector3 targetPos = point.Trigger != null ? point.Trigger.bounds.center : point.transform.position;
        float distance = HorizontalDistance(origin, targetPos);
        float targetDuration = DeliveryScoringCalculator.CalculateTargetDuration(scoringConfig, type, distance);

        var o = new DeliveryOrder
        {
            orderId = orderNumber,
            packageType = type,
            deliveryPointId = point.Id,
            state = DeliveryOrderState.Disponible,
            basePoints = DeliveryScoringCalculator.GetBasePoints(scoringConfig, type),
            spawnedAt = CurrentClock,
            targetDuration = targetDuration,
            distanceMeters = distance,
            origin = origin
        };

        GameObject source = type == PackageType.Pesado ? heavyVisual : lightVisual;
        var box = source != null
            ? Instantiate(source, origin, Quaternion.identity, activePackages)
            : GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = $"Pedido_{o.orderId}_Entrega_{o.deliveryPointId:00}_{type}";
        if (source == null)
        {
            box.transform.SetParent(activePackages);
            box.transform.position = origin;
            box.transform.localScale = Vector3.one * .6f;
        }
        ConfigurePackageVisual(box, type);
        var package = box.GetComponent<PackageInteractable>() ?? box.AddComponent<PackageInteractable>();
        // La selección usa distancia; las colisiones del modelo no deben bloquear al repartidor.
        foreach (var collider in box.GetComponentsInChildren<Collider>()) collider.enabled = false;
        var packageBeacon = new GameObject("PackageBeacon").AddComponent<DeliveryGuideVisual>();
        packageBeacon.transform.SetParent(box.transform, false);
        packageBeacon.Configure(
            $"PEDIDO #{o.orderId}\nENTREGA {o.deliveryPointId:00}  •  {(type == PackageType.Pesado ? "2 JUGADORES" : "1 JUGADOR")}",
            type == PackageType.Pesado ? new Color(1f, .48f, .13f) : new Color(.12f, .92f, 1f),
            origin - Vector3.up);
        package.Configure(o.orderId, this);
        o.package = package;
        orders.Add(o);
        PublishOrder(o);
    }

    public void Interact(CourierPackageInteractor courier)
    {
#if MIRROR_PRESENT
        if (NetworkClient.active && !NetworkServer.active) return;
#endif
        if (courier == null) return;
        if (remaining <= 0f) return;
        if (courier.Order != null)
        {
            var o = courier.Order;
            if (o.state == DeliveryOrderState.EsperandoCompanero)
            {
                Notify("Espera a otro repartidor junto al paquete o pulsa Q para soltar");
                return;
            }
            foreach (var p in points)
            {
                if (!p.Contains(courier.transform.position)) continue;
                if (p.Id != o.deliveryPointId)
                {
                    Notify($"Destino incorrecto: ir a Entrega_{o.deliveryPointId:00}");
                    return;
                }
                if (o.packageType == PackageType.Pesado &&
                    (o.carriers.Count != 2 || !p.Contains(o.carriers[0].transform.position) || !p.Contains(o.carriers[1].transform.position)))
                {
                    Notify("Ambos repartidores deben estar en la zona de entrega");
                    return;
                }
                Deliver(o);
                return;
            }
            Notify($"Ve a Entrega_{o.deliveryPointId:00} o pulsa Q para soltar");
            return;
        }

        DeliveryOrder nearest = null;
        float distance = interactionRadius;
        foreach (var o in orders)
        {
            if (o.package == null || (o.state != DeliveryOrderState.Disponible && o.state != DeliveryOrderState.EsperandoCompanero))
                continue;
            float d = HorizontalDistance(courier.transform.position, o.origin);
            if (d > interactionRadius) continue;
            if (nearest == null ||
                (o.state == DeliveryOrderState.EsperandoCompanero && nearest.state != DeliveryOrderState.EsperandoCompanero) ||
                (o.state == nearest.state && d < distance))
            {
                distance = d;
                nearest = o;
            }
        }
        if (nearest == null)
        {
            Notify("No hay paquetes disponibles al alcance");
            return;
        }
        nearest.carriers.Add(courier);
        courier.Assign(nearest);
        if (nearest.packageType == PackageType.Pesado && nearest.carriers.Count == 1)
        {
            nearest.state = DeliveryOrderState.EsperandoCompanero;
            Notify("Esperando a otro repartidor");
        }
        else
        {
            nearest.state = DeliveryOrderState.Transportandose;
            var live = EvaluateLiveOrder(nearest);
            Notify($"Pedido #{nearest.orderId} → Entrega_{nearest.deliveryPointId:00} (valor actual: +{live.totalPoints} pts)");
        }
        PublishOrder(nearest);
    }

    public void Drop(CourierPackageInteractor courier)
    {
#if MIRROR_PRESENT
        if (NetworkClient.active && !NetworkServer.active) return;
#endif
        if (courier == null) return;
        var o = courier.Order;
        if (o == null || o.state == DeliveryOrderState.Entregado || o.state == DeliveryOrderState.Fallido) return;
        Release(o);
        o.state = DeliveryOrderState.Disponible;
        if (o.package != null) o.package.transform.position = o.package.origin;
        PublishOrder(o);
        Notify($"Pedido {o.orderId} disponible de nuevo");
    }

    private void Release(DeliveryOrder o)
    {
        foreach (var c in o.carriers)
            if (c != null) c.Assign(null);
        o.carriers.Clear();
    }

    private void Deliver(DeliveryOrder o)
    {
        if (o.state != DeliveryOrderState.Transportandose) return;
        o.state = DeliveryOrderState.Entregado;

        DeliveryScoreBreakdown breakdown = EvaluateLiveOrder(o);
        // Puntaje individual: cada repartidor que carga el paquete recibe el 100% (pesado => ambos).
        foreach (var carrier in o.carriers)
            AddScoreToPlayer(carrier, breakdown);

        Release(o);
        if (o.package != null) Destroy(o.package.gameObject);
        PublishOrder(o);

        syncedTeamSize = ResolveCurrentTeamSize();

        string scoreDetail = breakdown.timeBonusPoints > 0
            ? $"+{breakdown.totalPoints} pts ({breakdown.basePoints} + {breakdown.timeBonusPoints} rapidez)"
            : $"+{breakdown.basePoints} pts (sin bono de tiempo)";
        Notify($"Pedido #{o.orderId} en {breakdown.elapsedSeconds:0.0}s: {scoreDetail}");

        if (remaining > 0f &&
            orders.Count(x => x.state == DeliveryOrderState.Disponible ||
                              x.state == DeliveryOrderState.EsperandoCompanero ||
                              x.state == DeliveryOrderState.Transportandose) < simultaneousOrders)
        {
            CreateOrder(delivered % 3 == 1 ? PackageType.Pesado : PackageType.Liviano);
        }
    }

    private void PublishOrder(DeliveryOrder order)
    {
#if MIRROR_PRESENT
        if (!NetworkServer.active) return;
        var snapshot = new NetworkOrderSnapshot
        {
            orderId = order.orderId,
            packageType = order.packageType,
            deliveryPointId = order.deliveryPointId,
            state = order.state,
            spawnedAt = order.spawnedAt,
            targetDuration = order.targetDuration,
            distanceMeters = order.distanceMeters,
            origin = order.origin,
            firstCarrier = CarrierNetId(order, 0),
            secondCarrier = CarrierNetId(order, 1)
        };
        for (int i = 0; i < replicatedOrders.Count; i++)
        {
            if (replicatedOrders[i].orderId != order.orderId) continue;
            var previous = replicatedOrders[i];
            if (previous.state == snapshot.state &&
                previous.firstCarrier == snapshot.firstCarrier &&
                previous.secondCarrier == snapshot.secondCarrier &&
                Math.Abs(previous.spawnedAt - snapshot.spawnedAt) < 0.001 &&
                Mathf.Abs(previous.targetDuration - snapshot.targetDuration) < 0.01f)
            {
                return;
            }
            replicatedOrders[i] = snapshot;
            return;
        }
        replicatedOrders.Add(snapshot);
#endif
    }

#if MIRROR_PRESENT
    private static uint CarrierNetId(DeliveryOrder order, int index)
    {
        if (index >= order.carriers.Count || order.carriers[index] == null) return 0;
        var identity = order.carriers[index].GetComponent<NetworkIdentity>();
        return identity != null ? identity.netId : 0;
    }

    private static CourierPackageInteractor FindCarrier(uint netId)
    {
        if (netId == 0 || !NetworkClient.spawned.TryGetValue(netId, out var identity) || identity == null) return null;
        return identity.GetComponent<CourierPackageInteractor>();
    }

    private void ReconcileNetworkOrders()
    {
        foreach (var snapshot in replicatedOrders)
        {
            var order = orders.Find(item => item.orderId == snapshot.orderId);
            if (order == null)
            {
                order = new DeliveryOrder
                {
                    orderId = snapshot.orderId,
                    packageType = snapshot.packageType,
                    deliveryPointId = snapshot.deliveryPointId,
                    basePoints = DeliveryScoringCalculator.GetBasePoints(scoringConfig, snapshot.packageType),
                    spawnedAt = snapshot.spawnedAt,
                    targetDuration = snapshot.targetDuration,
                    distanceMeters = snapshot.distanceMeters,
                    origin = snapshot.origin
                };
                CreateClientPackageVisual(order);
                orders.Add(order);
            }
            order.state = snapshot.state;
            order.spawnedAt = snapshot.spawnedAt;
            order.targetDuration = snapshot.targetDuration;
            order.distanceMeters = snapshot.distanceMeters;
            foreach (var carrier in order.carriers)
                if (carrier != null && carrier.Order == order) carrier.Assign(null);
            order.carriers.Clear();
            var first = FindCarrier(snapshot.firstCarrier);
            var second = FindCarrier(snapshot.secondCarrier);
            if (first != null) { order.carriers.Add(first); first.Assign(order); }
            if (second != null && second != first) { order.carriers.Add(second); second.Assign(order); }
            if (order.state == DeliveryOrderState.Entregado || order.state == DeliveryOrderState.Fallido)
            {
                if (order.package != null) Destroy(order.package.gameObject);
                order.package = null;
            }
        }
    }

    private void CreateClientPackageVisual(DeliveryOrder order)
    {
        GameObject source = order.packageType == PackageType.Pesado ? heavyVisual : lightVisual;
        var box = source != null
            ? Instantiate(source, order.origin, Quaternion.identity, activePackages)
            : GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = $"Pedido_{order.orderId}_Entrega_{order.deliveryPointId:00}_{order.packageType}";
        if (source == null)
        {
            box.transform.SetParent(activePackages);
            box.transform.position = order.origin;
            box.transform.localScale = Vector3.one * .6f;
        }
        ConfigurePackageVisual(box, order.packageType);
        foreach (var collider in box.GetComponentsInChildren<Collider>()) collider.enabled = false;
        var package = box.GetComponent<PackageInteractable>() ?? box.AddComponent<PackageInteractable>();
        package.Configure(order.orderId, this);
        order.package = package;
        var beacon = new GameObject("PackageBeacon").AddComponent<DeliveryGuideVisual>();
        beacon.transform.SetParent(box.transform, false);
        beacon.Configure(
            $"PEDIDO #{order.orderId}\nENTREGA {order.deliveryPointId:00}  •  {(order.packageType == PackageType.Pesado ? "2 JUGADORES" : "1 JUGADOR")}",
            order.packageType == PackageType.Pesado ? new Color(1f, .48f, .13f) : new Color(.12f, .92f, 1f),
            order.origin - Vector3.up);
    }
#endif

    private static void ConfigurePackageVisual(GameObject box, PackageType type)
    {
        if (type == PackageType.Pesado)
            box.transform.localScale = Vector3.Scale(box.transform.localScale, new Vector3(2.3f, 1.8f, 2.3f));

        foreach (var body in box.GetComponentsInChildren<Rigidbody>())
        {
            body.isKinematic = true;
            body.useGravity = false;
        }
    }

    private void UpdatePackagePositions()
    {
        foreach (var order in orders)
        {
            if (order.package == null) continue;
            if (order.state == DeliveryOrderState.Transportandose &&
                order.carriers.Count == (order.packageType == PackageType.Pesado ? 2 : 1))
            {
                if (order.carriers.Count == 1 && order.carriers[0] != null)
                    order.package.transform.position = order.carriers[0].CarryPoint.position;
                else if (order.carriers.Count == 2 && order.carriers[0] != null && order.carriers[1] != null)
                    order.package.transform.position = (order.carriers[0].CarryPoint.position + order.carriers[1].CarryPoint.position) * .5f;
            }
            else if (order.state == DeliveryOrderState.Disponible || order.state == DeliveryOrderState.EsperandoCompanero)
            {
                order.package.transform.position = order.origin;
            }
        }
    }

    private void Notify(string value)
    {
        message = value;
        messageUntil = Time.time + 5f;
#if MIRROR_PRESENT
        if (NetworkServer.active) RpcNotify(value);
#endif
    }

#if MIRROR_PRESENT
    [ClientRpc]
    private void RpcNotify(string value)
    {
        message = value;
        messageUntil = Time.time + 5f;
    }
#endif

    private DeliveryOrder NearestAvailable(Vector3 position)
    {
        DeliveryOrder nearest = null;
        float best = float.MaxValue;
        foreach (var order in orders)
        {
            if (order.package == null ||
                (order.state != DeliveryOrderState.Disponible && order.state != DeliveryOrderState.EsperandoCompanero))
                continue;
            float distance = HorizontalDistance(order.origin, position);
            if (distance < best) { best = distance; nearest = order; }
        }
        return nearest;
    }

    private static float HorizontalDistance(Vector3 a, Vector3 b)
    {
        return Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
    }

    private void UpdateNavigation()
    {
        foreach (var order in orders)
        {
            if (order.package == null) continue;
            var beacon = order.package.GetComponentInChildren<DeliveryGuideVisual>(true);
            if (beacon != null)
                beacon.gameObject.SetActive(order.state == DeliveryOrderState.Disponible || order.state == DeliveryOrderState.EsperandoCompanero);
        }
        var localCourier = GetLocalCourier();
        var courier = localCourier != null ? localCourier.GetComponent<CourierPackageInteractor>() : null;
        var carried = courier != null ? courier.Order : null;
        var target = carried != null && carried.state == DeliveryOrderState.Transportandose
            ? points.Find(p => p.Id == carried.deliveryPointId)
            : null;
        if (destinationBeacon == null) return;
        destinationBeacon.gameObject.SetActive(target != null);
        if (target != null)
        {
            Vector3 position = target.Trigger.bounds.center;
            position.y = target.transform.position.y;
            destinationBeacon.Configure($"ENTREGA {target.Id:00}\nPULSA E AQUÍ", new Color(.3f, 1f, .25f), position);
        }
    }

    private void OnGUI()
    {
        if (hudPixel == null) { hudPixel = new Texture2D(1, 1); hudPixel.SetPixel(0, 0, Color.white); hudPixel.Apply(); }
        float scale = Mathf.Min(Screen.width / 1600f, Screen.height / 900f);
        if (scale <= 0f) return;
        Matrix4x4 previousMatrix = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        float width = Screen.width / scale, height = Screen.height / scale;
        Color ink = new Color(.94f, .97f, 1f);
        Color muted = new Color(.68f, .75f, .82f);
        Color mint = new Color(.27f, .92f, .75f);
        Color orange = new Color(1f, .64f, .25f);
        Color panel = new Color(.035f, .07f, .105f, .93f);

        var active = GetLocalCourier();
        var courier = active != null ? active.GetComponent<CourierPackageInteractor>() : null;
        var carried = courier != null ? courier.Order : null;
        var point = carried != null && carried.state == DeliveryOrderState.Transportandose
            ? points.Find(p => p.Id == carried.deliveryPointId)
            : null;
        var nearest = carried == null && active != null ? NearestAvailable(active.transform.position) : null;

        DrawRect(new Rect(20, 20, 358, 62), panel);
        DrawRect(new Rect(20, 20, 5, 62), mint);
        DrawText(new Rect(38, 28, 320, 18), "REPARTO A CONTRARRELOJ", 13, mint, true);
        var profile = active != null ? active.GetComponent<PlayableCharacterProfile>() : null;
        DrawText(new Rect(38, 48, 320, 27), profile != null ? profile.displayName : active != null ? active.name : "Preparando repartidor", 22, ink, true);

        DrawRect(new Rect(width - 406, 20, 386, 86), panel);
        DrawText(new Rect(width - 388, 26, 110, 18), "TIEMPO", 12, muted, true);
        DrawText(new Rect(width - 388, 46, 110, 38), $"{Mathf.FloorToInt(remaining / 60):00}:{Mathf.FloorToInt(remaining % 60):00}", 30, remaining < 60 ? orange : ink, true);
        DrawRect(new Rect(width - 267, 32, 1, 58), new Color(.25f, .32f, .38f));
        DrawText(new Rect(width - 252, 26, 126, 18), "TUS PUNTOS", 12, muted, true);
        DrawText(new Rect(width - 252, 44, 126, 30), score.ToString(), 25, ink, true);
        DrawText(new Rect(width - 252, 74, 126, 16), timeBonusScore > 0 ? $"+{timeBonusScore} rapidez" : "sin bono aún", 11, timeBonusScore > 0 ? mint : muted);
        DrawText(new Rect(width - 118, 26, 94, 18), "ENTREGAS", 12, muted, true);
        DrawText(new Rect(width - 118, 47, 94, 32), delivered.ToString(), 26, ink, true);

        int visible = 0;
        foreach (var o in orders)
            if (o.state != DeliveryOrderState.Entregado && o.state != DeliveryOrderState.Fallido) visible++;
        float listHeight = 54 + Mathf.Min(visible, 5) * 60;
        DrawRect(new Rect(20, 98, 358, listHeight), panel);
        DrawText(new Rect(38, 111, 320, 22), "PEDIDOS ACTIVOS (MÁS RÁPIDO = MÁS PTS)", 13, ink, true);
        int row = 0;
        foreach (var o in orders)
        {
            if (o.state == DeliveryOrderState.Entregado || o.state == DeliveryOrderState.Fallido || row >= 5) continue;
            float y = 142 + row * 60;
            Color accent = o.packageType == PackageType.Pesado ? orange : mint;
            DeliveryScoreBreakdown live = EvaluateLiveOrder(o);
            Color valueColor = live.speedRatio >= 0.35f ? mint : live.timeBonusPoints > 0 ? orange : muted;

            DrawRect(new Rect(34, y, 330, 52), new Color(.09f, .15f, .19f, .95f));
            DrawRect(new Rect(34, y, 4, 52), accent);
            DrawText(new Rect(48, y + 4, 198, 22), $"#{o.orderId}  ENTREGA {o.deliveryPointId:00} ({(o.packageType == PackageType.Pesado ? "2J" : "1J")})", 15, ink, true);
            DrawText(new Rect(246, y + 4, 108, 22), $"+{live.totalPoints} pts", 15, valueColor, true, TextAnchor.MiddleRight);

            string state = o.state == DeliveryOrderState.EsperandoCompanero
                ? "Espera compañero"
                : o.state == DeliveryOrderState.Transportandose
                    ? "En camino"
                    : "Disponible";
            string bonusInfo = live.timeBonusPoints > 0
                ? $"Bono {Mathf.CeilToInt(live.remainingBonusSeconds)}s (+{live.timeBonusPoints})"
                : $"Base {live.basePoints} pts";
            DrawText(new Rect(48, y + 25, 306, 18), $"{state}  •  {bonusInfo}", 12, muted);

            float barFill = live.targetSeconds > 0f ? Mathf.Clamp01(live.remainingBonusSeconds / live.targetSeconds) : 0f;
            if (barFill > 0f)
            {
                DrawRect(new Rect(38, y + 48, 326f * barFill, 3f), valueColor);
            }
            row++;
        }

        if (remaining <= 0f)
        {
            DrawRect(new Rect(width * .5f - 280, height * .5f - 108, 560, 236), panel);
            DrawText(new Rect(width * .5f - 260, height * .5f - 94, 520, 36), "FIN DE RONDA - TU RESULTADO", 28, mint, true, TextAnchor.MiddleCenter);
            DrawText(new Rect(width * .5f - 260, height * .5f - 52, 520, 34), $"{delivered} entregas   •   {score} puntos", 22, ink, true, TextAnchor.MiddleCenter);
            DrawText(new Rect(width * .5f - 260, height * .5f - 14, 520, 24), $"Base: {baseScore} pts   |   Bono de velocidad: +{timeBonusScore} pts", 15, mint, true, TextAnchor.MiddleCenter);
            string speedSummary = delivered > 0
                ? $"Promedio: {AverageDeliverySeconds:0.0} s   |   Entrega más rápida: {fastestDeliverySeconds:0.0} s"
                : "Sin entregas completadas en esta ronda";
            DrawText(new Rect(width * .5f - 260, height * .5f + 16, 520, 24), speedSummary, 14, muted, false, TextAnchor.MiddleCenter);

            if (!GameplayExitController.IsMenuOpen)
            {
                Rect menuEndBtn = new Rect(width * .5f - 236, height * .5f + 58, 224, 42);
                Rect quitEndBtn = new Rect(width * .5f + 12, height * .5f + 58, 224, 42);

                DrawRect(menuEndBtn, new Color(.14f, .24f, .36f, 1f));
                DrawRect(new Rect(menuEndBtn.x, menuEndBtn.y, 4, menuEndBtn.height), orange);
                DrawText(new Rect(menuEndBtn.x + 8, menuEndBtn.y + 4, menuEndBtn.width - 14, 34), "VOLVER AL MENÚ", 14, ink, true, TextAnchor.MiddleCenter);
                if (DrawHudButton(menuEndBtn) && GameplayExitController.Instance != null)
                {
                    GameplayExitController.Instance.RequestReturnToMenu();
                }

                DrawRect(quitEndBtn, new Color(.34f, .11f, .14f, 1f));
                DrawRect(new Rect(quitEndBtn.x, quitEndBtn.y, 4, quitEndBtn.height), new Color(.88f, .27f, .29f, 1f));
                DrawText(new Rect(quitEndBtn.x + 8, quitEndBtn.y + 4, quitEndBtn.width - 14, 34), "SALIR DEL JUEGO", 14, ink, true, TextAnchor.MiddleCenter);
                if (DrawHudButton(quitEndBtn) && GameplayExitController.Instance != null)
                {
                    GameplayExitController.Instance.RequestQuitApplication();
                }
            }
        }
        else if (carried != null && carried.state == DeliveryOrderState.EsperandoCompanero)
        {
            DrawRect(new Rect(width * .5f - 235, height - 105, 470, 72), panel);
            DrawRect(new Rect(width * .5f - 235, height - 105, 5, 72), orange);
            DrawText(new Rect(width * .5f - 214, height - 94, 430, 25), $"PEDIDO #{carried.orderId}: ESPERANDO COMPAÑERO", 18, ink, true);
            DrawText(new Rect(width * .5f - 214, height - 65, 430, 21), "Permanece junto al paquete; Q para soltar", 13, muted);
        }
        else if (active != null && (point != null || nearest != null))
        {
            Vector3 targetPosition = point != null ? point.Trigger.bounds.center : nearest.package.transform.position;
            Vector3 direction = targetPosition - active.transform.position;
            direction.y = 0;
            float distance = direction.magnitude;
            var camera = Camera.main;
            Vector3 forward = camera != null ? Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized : Vector3.forward;
            float angle = Vector3.SignedAngle(forward, direction, Vector3.up);
            string arrow = angle < -135 || angle > 135 ? "↓" : angle < -45 ? "←" : angle > 45 ? "→" : "↑";
            string title = point != null ? $"ENTREGA {point.Id:00}" : $"PAQUETE #{nearest.orderId}";
            Color accent = point != null ? mint : nearest.packageType == PackageType.Pesado ? orange : new Color(.33f, .84f, 1f);

            string subtitle;
            if (point != null && carried != null)
            {
                var liveCarried = EvaluateLiveOrder(carried);
                subtitle = liveCarried.timeBonusPoints > 0
                    ? $"+{liveCarried.totalPoints} pts (bono {Mathf.CeilToInt(liveCarried.remainingBonusSeconds)}s) • Pulsa E"
                    : $"+{liveCarried.basePoints} pts base • Pulsa E en destino";
            }
            else
            {
                var liveNearest = EvaluateLiveOrder(nearest);
                subtitle = $"Ve a la caja (+{liveNearest.totalPoints} pts ahora)";
            }

            DrawRect(new Rect(width * .5f - 255, height - 105, 510, 72), panel);
            DrawRect(new Rect(width * .5f - 255, height - 105, 5, 72), accent);
            DrawText(new Rect(width * .5f - 236, height - 91, 62, 44), arrow, 33, accent, true, TextAnchor.MiddleCenter);
            DrawText(new Rect(width * .5f - 164, height - 94, 300, 25), title, 21, ink, true);
            DrawText(new Rect(width * .5f - 164, height - 65, 315, 21), subtitle, 13, muted);
            DrawText(new Rect(width * .5f + 162, height - 83, 80, 32), $"{distance:0} m", 20, accent, true, TextAnchor.MiddleRight);
        }

        if (Time.time < messageUntil && remaining > 0f)
        {
            DrawRect(new Rect(width * .5f - 290, 24, 580, 46), new Color(.09f, .17f, .2f, .96f));
            DrawText(new Rect(width * .5f - 276, 30, 552, 34), message, 16, ink, true, TextAnchor.MiddleCenter);
        }
        DrawRect(new Rect(width - 575, height - 55, 555, 38), panel);
        DrawText(new Rect(width - 563, height - 49, 532, 26), "E  Recoger / entregar     Q  Soltar     R  Reaparecer     ESC  Salir", 14, ink);
        GUI.matrix = previousMatrix;
    }

    private static bool DrawHudButton(Rect rect)
    {
        Color prev = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, 0.01f);
        bool clicked = GUI.Button(rect, GUIContent.none);
        GUI.color = prev;
        return clicked;
    }

    private void DrawRect(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, hudPixel);
        GUI.color = previous;
    }

    private static void DrawText(Rect rect, string text, int size, Color color, bool bold = false, TextAnchor alignment = TextAnchor.MiddleLeft)
    {
        var style = new GUIStyle(GUI.skin.label)
        {
            fontSize = size,
            fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
            alignment = alignment,
            clipping = TextClipping.Clip
        };
        style.normal.textColor = color;
        GUI.Label(rect, text, style);
    }

    private void OnApplicationQuit()
    {
        FinalizeSceneIfNeeded();
    }

    private void OnDestroy()
    {
        FinalizeSceneIfNeeded();
        if (hudPixel != null) Destroy(hudPixel);
    }

    private CourierCharacterController GetLocalCourier()
    {
#if MIRROR_PRESENT
        if (NetworkClient.active && NetworkClient.localPlayer != null)
            return NetworkClient.localPlayer.GetComponent<CourierCharacterController>();
#endif
        return spawnZone != null ? spawnZone.ActiveLocalCourier : null;
    }
}
