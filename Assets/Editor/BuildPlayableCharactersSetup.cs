using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Configurador completo e idempotente de los 4 personajes jugables en Unity:
/// 1. Verifica importación Humanoid de Luna, Mateo, Sara y Bruno + materiales URP.
/// 2. Construye el AnimatorController compartido (Courier_Playable.controller) con:
///      - Locomoción 1D BlendTree (Idle -> SlowWalk -> Walk -> Jog -> Run)
///      - Salto (JumpUp) y Aire/Caída (Airborne) -> Retorno a suelo (IsGrounded)
///      - Celebración opcional (Celebrate)
///      * Sin incluir animación de levantar/cargar cajas (pendiente según indicación).
/// 3. Genera los 4 Prefabs jugables en Assets/Characters/Prefabs/ con CharacterController,
///    Animator, PlayableCharacterProfile y CourierCharacterController.
/// 4. Prepara en Barrio.unity la Zona de Spawn de Repartidores (4 plataformas identificadas
///    por color junto al Depósito de Mensajería) y configura BarrioCamera con CourierThirdPersonCamera.
/// </summary>
public static class BuildPlayableCharactersSetup
{
    private const string ScenePath = "Assets/Scenes/Barrio.unity";
    private const string ModelsDir = "Assets/Characters/Models";
    private const string PrefabsDir = "Assets/Characters/Prefabs";
    private const string AnimDir = "Assets/Characters/Animations";
    private const string MaterialsDir = "Assets/Characters/Materials";
    private const string ControllerPath = AnimDir + "/Courier_Playable.controller";
    private const string JumpClipPath = AnimDir + "/Courier_JumpUp.anim";
    private const string AirClipPath = AnimDir + "/Courier_Airborne.anim";

    private const string CityAnimDir = "Assets/DenysAlmaral/CityPeople/Animations/";
    private const string AutoBuildSessionKey = "Reparto.PlayableCharactersSetup.v4";

    [InitializeOnLoadMethod]
    private static void AutoBuildOncePerSession()
    {
        if (SessionState.GetBool(AutoBuildSessionKey, false))
            return;

        EditorApplication.playModeStateChanged -= HandlePlayModeExitedForPendingBuild;
        EditorApplication.playModeStateChanged += HandlePlayModeExitedForPendingBuild;

        EditorApplication.delayCall += TryRunPendingAutoBuild;
    }

    private static void HandlePlayModeExitedForPendingBuild(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode)
        {
            EditorApplication.delayCall += TryRunPendingAutoBuild;
        }
    }

    private static void TryRunPendingAutoBuild()
    {
        if (SessionState.GetBool(AutoBuildSessionKey, false))
            return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        EditorApplication.playModeStateChanged -= HandlePlayModeExitedForPendingBuild;
        SessionState.SetBool(AutoBuildSessionKey, true);
        BuildAll();
    }

    private struct CourierBuildSpec
    {
        public PlayableCourierId Id;
        public string Name;
        public string RoleTitle;
        public string Tagline;
        public string Symbol;
        public Color Primary;
        public Color Secondary;
    }

    private static readonly CourierBuildSpec[] Specs =
    {
        new CourierBuildSpec
        {
            Id = PlayableCourierId.Luna,
            Name = "Luna",
            RoleTitle = "La organizadora",
            Tagline = "Atenta y práctica: mantiene la ruta y los pedidos bajo control.",
            Symbol = "clipboard",
            Primary = Hex("#1FB5AD"),
            Secondary = Hex("#EDE09E")
        },
        new CourierBuildSpec
        {
            Id = PlayableCourierId.Mateo,
            Name = "Mateo",
            RoleTitle = "El conductor entusiasta",
            Tagline = "Optimista y veloz: siempre cree conocer un atajo mejor.",
            Symbol = "steering_wheel",
            Primary = Hex("#FF7A1A"),
            Secondary = Hex("#1B2A55")
        },
        new CourierBuildSpec
        {
            Id = PlayableCourierId.Sara,
            Name = "Sara",
            RoleTitle = "La especialista en paquetes",
            Tagline = "Paciente, fuerte y cuidadosa: cada pedido llega entero.",
            Symbol = "shield_box",
            Primary = Hex("#7E57C2"),
            Secondary = Hex("#D4D8DE")
        },
        new CourierBuildSpec
        {
            Id = PlayableCourierId.Bruno,
            Name = "Bruno",
            RoleTitle = "El solucionador",
            Tagline = "Ingenioso y tranquilo: improvisa soluciones con buen humor.",
            Symbol = "wrench_cap",
            Primary = Hex("#9FD826"),
            Secondary = Hex("#1E2A52")
        }
    };

    [MenuItem("Tools/Characters/Build Playable Characters, Spawn Zone & Camera")]
    public static void BuildAll()
    {
        EnsureDirectories();
        ConfigureHumanoidImporters();
        CreateProceduralJumpClips(out AnimationClip jumpClip, out AnimationClip airClip);
        AnimatorController controller = BuildSharedAnimatorController(jumpClip, airClip);
        GameObject[] prefabs = BuildPlayablePrefabs(controller);
        ConfigureBarrioSpawnZoneAndCamera(prefabs, controller);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[BuildPlayableCharactersSetup] Configuración completada: 4 prefabs jugables, AnimatorController (sin animación de cajas), cámara 3ra persona y zona de spawn cooperativa en Barrio.unity.");
    }

    public static void BuildAllBatchMode()
    {
        BuildAll();
    }

    private static void EnsureDirectories()
    {
        EnsureFolder("Assets", "Characters");
        EnsureFolder("Assets/Characters", "Models");
        EnsureFolder("Assets/Characters", "Prefabs");
        EnsureFolder("Assets/Characters", "Animations");
        EnsureFolder("Assets/Characters", "Materials");
    }

    private static void EnsureFolder(string parent, string folderName)
    {
        string full = parent + "/" + folderName;
        if (!AssetDatabase.IsValidFolder(full))
            AssetDatabase.CreateFolder(parent, folderName);
    }

    private static void ConfigureHumanoidImporters()
    {
        foreach (var spec in Specs)
        {
            string fbxPath = $"{ModelsDir}/{spec.Name}.fbx";
            AssetDatabase.ImportAsset(fbxPath, ImportAssetOptions.ForceUpdate);

            var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null)
            {
                Debug.LogError($"[BuildPlayableCharactersSetup] No se encontró el FBX en {fbxPath}");
                continue;
            }

            bool changed = false;
            if (importer.animationType != ModelImporterAnimationType.Human)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                changed = true;
            }
            if (importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
            {
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                changed = true;
            }
            if (importer.importAnimation)
            {
                importer.importAnimation = false;
                changed = true;
            }

            if (changed)
            {
                importer.SaveAndReimport();
            }

            // Verificar que los materiales embebidos usen shader compatible con URP
            UpgradeEmbeddedMaterialsIfNeeded(fbxPath);
        }
    }

    private static void UpgradeEmbeddedMaterialsIfNeeded(string fbxPath)
    {
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null)
            return;

        Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
        foreach (Object sub in subAssets)
        {
            if (sub is Material mat && mat.shader != null &&
                (mat.shader.name == "Standard" || mat.shader.name.StartsWith("Hidden/InternalError")))
            {
                Color baseCol = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor")
                    : (mat.HasProperty("_Color") ? mat.color : Color.white);
                mat.shader = urpLit;
                mat.SetColor("_BaseColor", baseCol);
                mat.SetFloat("_Smoothness", 0.35f);
                EditorUtility.SetDirty(mat);
            }
        }
    }

    private static void CreateProceduralJumpClips(out AnimationClip jumpClip, out AnimationClip airClip)
    {
        // IMPORTANTE: En Mecanim Humanoid todo clip debe definir RootT y RootQ completos;
        // si faltan, la altura de cadera (RootT.y) cae a 0 y hunde las piernas, o el cuerpo colapsa.
        jumpClip = CreateMusclePoseClip(
            "Courier_JumpUp",
            duration: 0.36f,
            loop: false,
            poseA: new (string prop, float v0, float vMid, float vEnd)[]
            {
                ("RootT.x", 0f, 0f, 0f),
                ("RootT.y", 0.94f, 1.00f, 0.98f),
                ("RootT.z", 0f, 0f, 0f),
                ("RootQ.x", 0f, 0.03f, 0.015f),
                ("RootQ.y", 0f, 0f, 0f),
                ("RootQ.z", 0f, 0f, 0f),
                ("RootQ.w", 1f, 0.9995f, 0.9998f),
                ("Spine Front-Back", -0.06f, 0.08f, 0.04f),
                ("Chest Front-Back", -0.04f, 0.06f, 0.03f),
                ("Left Upper Leg Front-Back", 0.05f, 0.48f, 0.36f),
                ("Right Upper Leg Front-Back", -0.05f, 0.16f, 0.10f),
                ("Left Upper Leg In-Out", 0.04f, 0.06f, 0.05f),
                ("Right Upper Leg In-Out", 0.04f, 0.06f, 0.05f),
                ("Left Lower Leg Stretch", 0.45f, -0.25f, -0.15f),
                ("Right Lower Leg Stretch", 0.55f, 0.15f, 0.10f),
                ("Left Foot Up-Down", 0.05f, -0.25f, -0.15f),
                ("Right Foot Up-Down", 0.05f, -0.30f, -0.20f),
                ("Left Shoulder Down-Up", 0.0f, 0.10f, 0.06f),
                ("Right Shoulder Down-Up", 0.0f, 0.10f, 0.06f),
                ("Left Arm Down-Up", -0.45f, 0.18f, 0.10f),
                ("Right Arm Down-Up", -0.45f, 0.18f, 0.10f),
                ("Left Arm Front-Back", 0.08f, 0.22f, 0.16f),
                ("Right Arm Front-Back", 0.08f, 0.22f, 0.16f),
                ("Left Forearm Stretch", 0.35f, 0.05f, 0.12f),
                ("Right Forearm Stretch", 0.35f, 0.05f, 0.12f)
            });

        SaveOrOverwriteClip(jumpClip, JumpClipPath);
        jumpClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(JumpClipPath);

        // Clip 2: Pose cíclica natural en el aire / caída con RootT.y y RootQ válidos
        airClip = CreateMusclePoseClip(
            "Courier_Airborne",
            duration: 0.56f,
            loop: true,
            poseA: new (string prop, float v0, float vMid, float vEnd)[]
            {
                ("RootT.x", 0f, 0f, 0f),
                ("RootT.y", 0.98f, 0.99f, 0.98f),
                ("RootT.z", 0f, 0f, 0f),
                ("RootQ.x", 0.015f, 0.025f, 0.015f),
                ("RootQ.y", 0f, 0f, 0f),
                ("RootQ.z", 0f, 0f, 0f),
                ("RootQ.w", 0.9998f, 0.9996f, 0.9998f),
                ("Spine Front-Back", 0.04f, 0.07f, 0.04f),
                ("Chest Front-Back", 0.03f, 0.05f, 0.03f),
                ("Left Upper Leg Front-Back", 0.34f, 0.42f, 0.34f),
                ("Right Upper Leg Front-Back", 0.08f, 0.16f, 0.08f),
                ("Left Upper Leg In-Out", 0.05f, 0.08f, 0.05f),
                ("Right Upper Leg In-Out", 0.05f, 0.08f, 0.05f),
                ("Left Lower Leg Stretch", -0.18f, -0.26f, -0.18f),
                ("Right Lower Leg Stretch", 0.10f, 0.02f, 0.10f),
                ("Left Foot Up-Down", -0.15f, -0.22f, -0.15f),
                ("Right Foot Up-Down", -0.20f, -0.26f, -0.20f),
                ("Left Arm Down-Up", 0.08f, 0.16f, 0.08f),
                ("Right Arm Down-Up", 0.08f, 0.16f, 0.08f),
                ("Left Arm Front-Back", 0.14f, 0.20f, 0.14f),
                ("Right Arm Front-Back", 0.14f, 0.20f, 0.14f),
                ("Left Forearm Stretch", 0.12f, 0.04f, 0.12f),
                ("Right Forearm Stretch", 0.12f, 0.04f, 0.12f)
            });

        SaveOrOverwriteClip(airClip, AirClipPath);
        airClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AirClipPath);
    }

    private static AnimationClip CreateMusclePoseClip(
        string clipName,
        float duration,
        bool loop,
        (string prop, float v0, float vMid, float vEnd)[] poseA)
    {
        var clip = new AnimationClip { name = clipName, frameRate = 30f };
        foreach (var item in poseA)
        {
            var curve = new AnimationCurve(
                new Keyframe(0f, item.v0),
                new Keyframe(duration * 0.45f, item.vMid),
                new Keyframe(duration, item.vEnd));
            clip.SetCurve(string.Empty, typeof(Animator), item.prop, curve);
        }

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        settings.keepOriginalOrientation = true;
        settings.keepOriginalPositionXZ = true;
        settings.keepOriginalPositionY = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        return clip;
    }

    private static void SaveOrOverwriteClip(AnimationClip clip, string path)
    {
        var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (existing != null)
        {
            EditorUtility.CopySerialized(clip, existing);
            EditorUtility.SetDirty(existing);
        }
        else
        {
            AssetDatabase.CreateAsset(clip, path);
        }
    }

    private static AnimatorController BuildSharedAnimatorController(AnimationClip jumpClip, AnimationClip airClip)
    {
        // IMPORTANTE: No usar DeleteAsset sobre el .controller existente para conservar su GUID intacto
        // y nunca romper referencias en Prefabs o escenas. Reconstruir estados/parámetros in-place.
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        }
        else
        {
            // Limpiar sub-assets antiguos (BlendTrees) y estados/parámetros para reconstruir limpio
            AnimatorStateMachine oldSm = controller.layers.Length > 0 ? controller.layers[0].stateMachine : null;
            if (oldSm != null)
            {
                foreach (ChildAnimatorState st in oldSm.states)
                    oldSm.RemoveState(st.state);
            }

            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(ControllerPath);
            foreach (Object sub in subAssets)
            {
                if (sub is BlendTree)
                    Object.DestroyImmediate(sub, true);
            }

            for (int p = controller.parameters.Length - 1; p >= 0; p--)
            {
                controller.RemoveParameter(p);
            }
        }

        // Parámetros limpios (sin parámetros ni estados de levantar cajas por ahora)
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("MoveMagnitude", AnimatorControllerParameterType.Float);
        controller.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsSprinting", AnimatorControllerParameterType.Bool);
        controller.AddParameter("VerticalSpeed", AnimatorControllerParameterType.Float);
        controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Celebrate", AnimatorControllerParameterType.Trigger);

        // Poner IsGrounded = true por defecto
        var parameters = controller.parameters;
        for (int i = 0; i < parameters.Length; i++)
        {
            if (parameters[i].name == "IsGrounded")
                parameters[i].defaultBool = true;
        }
        controller.parameters = parameters;

        AnimatorStateMachine sm = controller.layers[0].stateMachine;

        // Cargar clips Humanoid existentes en el proyecto (CityPeople Mecanim Humanoid)
        AnimationClip idleClip = LoadFbxClip(CityAnimDir + "idle_m_1_200f.fbx");
        AnimationClip slowWalkClip = LoadFbxClip(CityAnimDir + "locom_m_slowWalk_40f.fbx");
        AnimationClip walkClip = LoadFbxClip(CityAnimDir + "locom_m_basicWalk_30f.fbx");
        AnimationClip jogClip = LoadFbxClip(CityAnimDir + "locom_m_jogging_30f.fbx");
        AnimationClip runClip = LoadFbxClip(CityAnimDir + "locom_m_running_20f.fbx");
        AnimationClip celebrateClip = LoadFbxClip(CityAnimDir + "dance_hype_100f.fbx");

        // 1. Estado principal: BlendTree Locomotion (Idle -> Walk -> Jog -> Run)
        AnimatorState locomotionState = controller.CreateBlendTreeInController("Locomotion", out BlendTree blendTree, 0);
        sm.defaultState = locomotionState;
        blendTree.name = "Locomotion_BlendTree";
        blendTree.blendType = BlendTreeType.Simple1D;
        blendTree.blendParameter = "Speed";
        blendTree.useAutomaticThresholds = false;

        if (idleClip != null) blendTree.AddChild(idleClip, 0.00f);
        if (slowWalkClip != null) blendTree.AddChild(slowWalkClip, 0.22f);
        if (walkClip != null) blendTree.AddChild(walkClip, 0.45f);
        if (jogClip != null) blendTree.AddChild(jogClip, 0.72f);
        if (runClip != null) blendTree.AddChild(runClip, 1.00f);

        // 2. Estados de Salto y Aire/Caída
        AnimatorState jumpState = sm.AddState("JumpUp", new Vector3(340f, -80f, 0f));
        jumpState.motion = jumpClip;

        AnimatorState airState = sm.AddState("Airborne", new Vector3(580f, -10f, 0f));
        airState.motion = airClip;

        // Transición Locomotion -> JumpUp (por Trigger Jump)
        AnimatorStateTransition toJump = locomotionState.AddTransition(jumpState);
        toJump.hasExitTime = false;
        toJump.duration = 0.08f;
        toJump.AddCondition(AnimatorConditionMode.If, 0f, "Jump");

        // Transición Locomotion -> Airborne (si cae de un bordillo sin saltar)
        AnimatorStateTransition toFall = locomotionState.AddTransition(airState);
        toFall.hasExitTime = false;
        toFall.duration = 0.14f;
        toFall.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGrounded");

        // Transición JumpUp -> Locomotion inmediata si ya aterrizó antes de pasar a Airborne
        AnimatorStateTransition jumpToGround = jumpState.AddTransition(locomotionState);
        jumpToGround.hasExitTime = false;
        jumpToGround.duration = 0.10f;
        jumpToGround.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");

        // Transición JumpUp -> Airborne al terminar impulso si sigue en el aire
        AnimatorStateTransition jumpToAir = jumpState.AddTransition(airState);
        jumpToAir.hasExitTime = true;
        jumpToAir.exitTime = 0.85f;
        jumpToAir.duration = 0.12f;
        jumpToAir.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGrounded");

        // Transición Airborne -> Locomotion al tocar suelo
        AnimatorStateTransition airToGround = airState.AddTransition(locomotionState);
        airToGround.hasExitTime = false;
        airToGround.duration = 0.12f;
        airToGround.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");

        // 3. Estado opcional de Celebración (tecla G estando quieto)
        if (celebrateClip != null)
        {
            AnimatorState celebrateState = sm.AddState("Celebrate", new Vector3(340f, 160f, 0f));
            celebrateState.motion = celebrateClip;

            AnimatorStateTransition toCelebrate = locomotionState.AddTransition(celebrateState);
            toCelebrate.hasExitTime = false;
            toCelebrate.duration = 0.15f;
            toCelebrate.AddCondition(AnimatorConditionMode.If, 0f, "Celebrate");

            AnimatorStateTransition celebrateInterrupt = celebrateState.AddTransition(locomotionState);
            celebrateInterrupt.hasExitTime = false;
            celebrateInterrupt.duration = 0.15f;
            celebrateInterrupt.AddCondition(AnimatorConditionMode.If, 0f, "IsMoving");

            AnimatorStateTransition celebrateDone = celebrateState.AddTransition(locomotionState);
            celebrateDone.hasExitTime = true;
            celebrateDone.exitTime = 0.92f;
            celebrateDone.duration = 0.20f;
        }

        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static AnimationClip LoadFbxClip(string fbxPath)
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
        foreach (Object a in assets)
        {
            if (a is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                return clip;
        }
        Debug.LogWarning($"[BuildPlayableCharactersSetup] No se encontró AnimationClip en {fbxPath}");
        return null;
    }

    private static Avatar LoadFbxAvatar(string fbxPath)
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
        foreach (Object a in assets)
        {
            if (a is Avatar av)
                return av;
        }
        return null;
    }

    private static GameObject[] BuildPlayablePrefabs(AnimatorController controller)
    {
        var builtPrefabs = new GameObject[Specs.Length];

        for (int i = 0; i < Specs.Length; i++)
        {
            CourierBuildSpec spec = Specs[i];
            string fbxPath = $"{ModelsDir}/{spec.Name}.fbx";
            string prefabPath = $"{PrefabsDir}/Courier_{spec.Name}.prefab";

            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (modelAsset == null)
            {
                Debug.LogError($"[BuildPlayableCharactersSetup] Modelo no encontrado: {fbxPath}");
                continue;
            }

            Avatar avatar = LoadFbxAvatar(fbxPath);
            if (avatar == null || !avatar.isValid || !avatar.isHuman)
            {
                Debug.LogWarning($"[BuildPlayableCharactersSetup] Avatar de {spec.Name} inválido o no humano (valid={avatar?.isValid}, human={avatar?.isHuman}).");
            }

            var root = new GameObject($"Courier_{spec.Name}");
            root.tag = "Player";

            // 1. Modelo visual instanciado como hijo en (0, 0, 0)
            GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, root.transform);
            visual.name = "Model";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;

            // Configurar Animator Humanoid en el modelo o raíz
            Animator anim = visual.GetComponent<Animator>();
            if (anim == null)
                anim = visual.AddComponent<Animator>();

            anim.runtimeAnimatorController = controller;
            if (avatar != null)
                anim.avatar = avatar;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            PrefabUtility.RecordPrefabInstancePropertyModifications(anim);

            // 2. CharacterController calibrado a la altura (~1.80m) de la base corporal compartida
            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.76f;
            cc.radius = 0.30f;
            cc.center = new Vector3(0f, 0.89f, 0f);
            cc.stepOffset = 0.30f;
            cc.slopeLimit = 48f;
            cc.skinWidth = 0.04f;

            // 3. Perfil de identidad y anclajes (cámara + marcador de jugador)
            var profile = root.AddComponent<PlayableCharacterProfile>();
            profile.courierId = spec.Id;
            profile.displayName = spec.Name;
            profile.roleTitle = spec.RoleTitle;
            profile.personalityTagline = spec.Tagline;
            profile.playerSymbol = spec.Symbol;
            profile.primaryColor = spec.Primary;
            profile.secondaryColor = spec.Secondary;
            profile.EnsureAnchors();

            // Añadir anillo indicador sutil a los pies con el color del personaje (accesibilidad / lectura en grupo)
            CreateFootRingIndicator(root.transform, spec);

            // 4. Controlador de movimiento y sincronización de animaciones
            var courierCtrl = root.AddComponent<CourierCharacterController>();
            SerializedObject soCtrl = new SerializedObject(courierCtrl);
            SerializedProperty propAnim = soCtrl.FindProperty("animator");
            if (propAnim != null) propAnim.objectReferenceValue = anim;
            SerializedProperty propFallback = soCtrl.FindProperty("fallbackController");
            if (propFallback != null) propFallback.objectReferenceValue = controller;
            soCtrl.ApplyModifiedPropertiesWithoutUndo();

#if MIRROR_PRESENT
            ConfigureMirrorMultiplayer.EnsureCourierNetworkComponents(root);
#endif
            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            builtPrefabs[i] = savedPrefab;
        }

        return builtPrefabs;
    }

    private static void CreateFootRingIndicator(Transform parent, CourierBuildSpec spec)
    {
        Material ringMat = GetOrCreateColorMaterial($"Mat_Indicator_{spec.Name}", spec.Primary, emissionStrength: 0.25f);
        var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.name = "PlayerColorRing";
        disc.transform.SetParent(parent, false);
        disc.transform.localPosition = new Vector3(0f, 0.015f, 0f);
        disc.transform.localScale = new Vector3(0.78f, 0.012f, 0.78f);

        Collider col = disc.GetComponent<Collider>();
        if (col != null) Object.DestroyImmediate(col);

        MeshRenderer mr = disc.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            mr.sharedMaterial = ringMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    private static Material GetOrCreateColorMaterial(string matName, Color color, float emissionStrength = 0f)
    {
        string path = $"{MaterialsDir}/{matName}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

        if (mat == null)
        {
            mat = new Material(shader) { name = matName };
            AssetDatabase.CreateAsset(mat, path);
        }
        else if (shader != null && mat.shader != shader)
        {
            mat.shader = shader;
        }

        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.color = color;
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.35f);

        if (emissionStrength > 0f && mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * emissionStrength);
        }

        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void ConfigureBarrioSpawnZoneAndCamera(GameObject[] prefabs, RuntimeAnimatorController controller)
    {
        var scene = ScenePath == EditorSceneManager.GetActiveScene().path
            ? EditorSceneManager.GetActiveScene()
            : EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        GameObject barrio = GameObject.Find("Barrio");
        if (barrio == null)
            throw new System.Exception("No se encontró el objeto raíz 'Barrio' en Barrio.unity.");

        Transform gameplay = barrio.transform.Find("Gameplay");
        Transform uiGroup = barrio.transform.Find("UI");
        if (gameplay == null)
            throw new System.Exception("No se encontró 'Barrio/Gameplay' en Barrio.unity.");

        // 1. Configurar cámara principal (BarrioCamera) con seguimiento en 3ra persona
        Camera mainCam = null;
        if (uiGroup != null)
        {
            Transform camTr = uiGroup.Find("BarrioCamera");
            if (camTr != null) mainCam = camTr.GetComponent<Camera>();
        }
        if (mainCam == null) mainCam = Camera.main;
        if (mainCam == null) mainCam = Object.FindFirstObjectByType<Camera>();

        CourierThirdPersonCamera tpCam = null;
        if (mainCam != null)
        {
            mainCam.tag = "MainCamera";
            tpCam = mainCam.GetComponent<CourierThirdPersonCamera>();
            if (tpCam == null)
                tpCam = mainCam.gameObject.AddComponent<CourierThirdPersonCamera>();

            // Posicionar inicialmente mirando hacia la zona de spawn del depósito para buena vista en Editor
            mainCam.transform.position = new Vector3(-34.0f, 3.6f, -13.2f);
            mainCam.transform.rotation = Quaternion.Euler(20f, 180f, 0f);
            mainCam.fieldOfView = 56f;
        }

        // 2. Construir / actualizar la Zona de Spawn Cooperativa frente al Depósito de Mensajería
        //    Depot_Mensajeria está en (-34, 0, -25) con fachada norte en Z = -20.3 y LoadingBay a la derecha (-28.5, -24).
        //    Colocamos una explanada de salida limpia en (-38.8 .. -31.0, Z = -19.2) mirando hacia la calle Norte (Yaw = 0°).
        Transform oldSpawnZone = gameplay.Find("CourierSpawnZone");
        if (oldSpawnZone != null)
            Object.DestroyImmediate(oldSpawnZone.gameObject);

        var zoneGo = new GameObject("CourierSpawnZone");
        zoneGo.transform.SetParent(gameplay, false);
        zoneGo.transform.position = new Vector3(-34.5f, 0f, -19.2f);
        zoneGo.transform.rotation = Quaternion.identity;

        Material matConcrete = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Barrio_Sidewalk.mat")
            ?? GetOrCreateColorMaterial("Mat_SpawnPad_Base", Hex("#CBD2D9"));
        Material matDark = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Barrio_Dark.mat")
            ?? GetOrCreateColorMaterial("Mat_SpawnPad_Border", Hex("#252B36"));
        Material matSafety = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Barrio_DeliveryYellow.mat")
            ?? GetOrCreateColorMaterial("Mat_SpawnPad_Stripe", Hex("#F4B400"));

        // Plataforma / acera de reunión del equipo (con collider sólido nivelado a ras de suelo)
        GameObject apron = GameObject.CreatePrimitive(PrimitiveType.Cube);
        apron.name = "TeamStagingApron";
        apron.transform.SetParent(zoneGo.transform, false);
        apron.transform.localPosition = new Vector3(0f, 0.04f, 0f);
        apron.transform.localScale = new Vector3(8.2f, 0.08f, 2.8f);
        apron.GetComponent<MeshRenderer>().sharedMaterial = matConcrete;

        // Franja amarilla frontal de seguridad hacia la calzada
        GameObject stripe = GameObject.CreatePrimitive(PrimitiveType.Cube);
        stripe.name = "SafetyFrontLine";
        stripe.transform.SetParent(zoneGo.transform, false);
        stripe.transform.localPosition = new Vector3(0f, 0.085f, 1.28f);
        stripe.transform.localScale = new Vector3(8.0f, 0.015f, 0.16f);
        Object.DestroyImmediate(stripe.GetComponent<Collider>());
        stripe.GetComponent<MeshRenderer>().sharedMaterial = matSafety;

        // Pórtico / letrero bajo de "ZONA DE SALIDA - EQUIPO" a un costado sin tapar cámara
        GameObject signPost = GameObject.CreatePrimitive(PrimitiveType.Cube);
        signPost.name = "SpawnSignPost";
        signPost.transform.SetParent(zoneGo.transform, false);
        signPost.transform.localPosition = new Vector3(-3.85f, 0.65f, -1.05f);
        signPost.transform.localScale = new Vector3(0.12f, 1.3f, 0.12f);
        signPost.GetComponent<MeshRenderer>().sharedMaterial = matDark;

        GameObject signBoard = GameObject.CreatePrimitive(PrimitiveType.Cube);
        signBoard.name = "SpawnSignBoard";
        signBoard.transform.SetParent(zoneGo.transform, false);
        signBoard.transform.localPosition = new Vector3(-3.85f, 1.32f, -1.05f);
        signBoard.transform.localScale = new Vector3(0.95f, 0.36f, 0.10f);
        signBoard.GetComponent<MeshRenderer>().sharedMaterial = matSafety;

        // Actualizar también PlayerSpawnPoints existentes para mantener compatibilidad con cualquier referencia previa
        Transform legacySpawnsRoot = gameplay.Find("PlayerSpawnPoints");
        if (legacySpawnsRoot == null)
        {
            var legacyGo = new GameObject("PlayerSpawnPoints");
            legacyGo.transform.SetParent(gameplay, false);
            legacySpawnsRoot = legacyGo.transform;
        }
        for (int c = legacySpawnsRoot.childCount - 1; c >= 0; c--)
            Object.DestroyImmediate(legacySpawnsRoot.GetChild(c).gameObject);

        float[] slotOffsetsX = { -2.55f, -0.85f, 0.85f, 2.55f };
        var slotTransforms = new Transform[4];

        for (int i = 0; i < 4; i++)
        {
            CourierBuildSpec spec = Specs[i];
            Vector3 worldPos = zoneGo.transform.position + new Vector3(slotOffsetsX[i], 0.085f, -0.05f);

            // Pad circular con el color identificativo de cada puesto/repartidor
            Material slotMat = GetOrCreateColorMaterial($"Mat_SpawnPad_Slot{i + 1}_{spec.Name}", spec.Primary, 0.15f);

            var padRoot = new GameObject($"SpawnPad_0{i + 1}_{spec.Name}");
            padRoot.transform.SetParent(zoneGo.transform, false);
            padRoot.transform.position = worldPos;
            padRoot.transform.rotation = Quaternion.Euler(0f, 0f, 0f); // Mirando hacia +Z (calle / barrio)

            GameObject outerDisc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            outerDisc.name = "PadOuter";
            outerDisc.transform.SetParent(padRoot.transform, false);
            outerDisc.transform.localPosition = new Vector3(0f, 0.008f, 0f);
            outerDisc.transform.localScale = new Vector3(1.18f, 0.01f, 1.18f);
            Object.DestroyImmediate(outerDisc.GetComponent<Collider>());
            outerDisc.GetComponent<MeshRenderer>().sharedMaterial = matDark;

            GameObject colorDisc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            colorDisc.name = "PadColor";
            colorDisc.transform.SetParent(padRoot.transform, false);
            colorDisc.transform.localPosition = new Vector3(0f, 0.016f, 0f);
            colorDisc.transform.localScale = new Vector3(0.98f, 0.012f, 0.98f);
            Object.DestroyImmediate(colorDisc.GetComponent<Collider>());
            colorDisc.GetComponent<MeshRenderer>().sharedMaterial = slotMat;

            // Flecha direccional indicando el frente de salida (+Z)
            GameObject dirArrow = GameObject.CreatePrimitive(PrimitiveType.Cube);
            dirArrow.name = "ForwardIndicator";
            dirArrow.transform.SetParent(padRoot.transform, false);
            dirArrow.transform.localPosition = new Vector3(0f, 0.024f, 0.36f);
            dirArrow.transform.localScale = new Vector3(0.18f, 0.012f, 0.26f);
            Object.DestroyImmediate(dirArrow.GetComponent<Collider>());
            dirArrow.GetComponent<MeshRenderer>().sharedMaterial = matSafety;

            // Punto exacto de spawn
            var spawnPoint = new GameObject($"PlayerSpawn_0{i + 1}");
            spawnPoint.transform.SetParent(legacySpawnsRoot, false);
            spawnPoint.transform.position = worldPos + Vector3.up * 0.03f;
            spawnPoint.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            slotTransforms[i] = spawnPoint.transform;
        }

        // Añadir y enlazar PlayableCharacterSpawnZone
        var spawnZoneComp = zoneGo.AddComponent<PlayableCharacterSpawnZone>();
        spawnZoneComp.ConfigureReferences(prefabs, slotTransforms, tpCam, controller);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static Color Hex(string hex)
    {
        return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.white;
    }
}
