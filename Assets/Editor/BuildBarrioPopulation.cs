using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BuildBarrioPopulation
{
    private const string ScenePath = "Assets/Scenes/Barrio.unity";
    private const string People = "Assets/DenysAlmaral/CityPeople/Prefabs/";
    private const string Palettes = "Assets/DenysAlmaral/CityPeople/Materials/";
    private const string AnimFolder = "Assets/DenysAlmaral/CityPeople/Animations/";
    private const string Cars = "Assets/Simple Vehicle Pack/Prefabs/";
    [MenuItem("Tools/Barrio/Build City People population")]
    public static void Build()
    {
        EnsureExtraAnimatorStates();

        var scene = ScenePath == EditorSceneManager.GetActiveScene().path
            ? EditorSceneManager.GetActiveScene()
            : EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        var oldRoot = GameObject.Find("Peatones_CityPeople");
        if (oldRoot != null) Object.DestroyImmediate(oldRoot);

        var parkedCars = GameObject.Find("ParkedCars");
        if (parkedCars != null)
        {
            RemoveGeneratedCar(parkedCars.transform, "Car_4_Estacionado_A");
            RemoveGeneratedCar(parkedCars.transform, "Car_2_Estacionado_B");
            AddCar(parkedCars.transform, "Car_4", "Car_4_Estacionado_A", new Vector3(-15f, 0.08f, 49.4f), 90f);
            AddCar(parkedCars.transform, "Car_2", "Car_2_Estacionado_B", new Vector3(-14f, 0.08f, -49.4f), -90f);
        }

        var root = new GameObject("Peatones_CityPeople");
        SceneManager.MoveGameObjectToScene(root, scene);

        var grpOuter = CreateGroup(root.transform, "Peatones_CircuitoExterior");
        var grpNorth = CreateGroup(root.transform, "Peatones_ManzanasNorte");
        var grpSouth = CreateGroup(root.transform, "Peatones_ManzanasSur");
        var grpCenter = CreateGroup(root.transform, "Peatones_ManzanaCentral");
        var grpCross = CreateGroup(root.transform, "Peatones_CrucesPeatonales");
        var grpAmbient = CreateGroup(root.transform, "Vecinos_Ambientales");

        // =====================================================================
        // A. CIRCUITO EXTERIOR (12 peatones en movimiento por las 4 avenidas)
        // =====================================================================
        AddWalker(grpOuter, "downtown/casual_Male_K", "people_pal_s3", "Corredor_PerimetroCompleto_A",
            new Vector3(-45f, 0.26f, 56.7f), 90f,
            "locom_m_jogging_30f", "idle_m_2_220f",
            new[]
            {
                new Vector3(-72.7f, 0.26f, 56.7f),
                new Vector3(72.7f, 0.26f, 56.7f),
                new Vector3(72.7f, 0.26f, -56.7f),
                new Vector3(-72.7f, 0.26f, -56.7f)
            },
            walkSpeed: 2.25f, pingPong: false, pauseAtEnds: 0f, initialTarget: 1, animSpeed: 1.05f);

        AddWalker(grpOuter, "city/casual_Female_G", "people_pal_s7", "Corredora_PerimetroCompleto_B",
            new Vector3(42f, 0.26f, -56.7f), -90f,
            "locom_f_jogging_30f", "idle_f_1_150f",
            new[]
            {
                new Vector3(72.7f, 0.26f, -56.7f),
                new Vector3(-72.7f, 0.26f, -56.7f),
                new Vector3(-72.7f, 0.26f, 56.7f),
                new Vector3(72.7f, 0.26f, 56.7f)
            },
            walkSpeed: 2.15f, pingPong: false, pauseAtEnds: 0f, initialTarget: 1, animSpeed: 1.02f);

        AddWalker(grpOuter, "city/casual_Male_G", "people_pal_s1", "Paseante_AvenidaNorte_Oeste",
            new Vector3(-52f, 0.26f, 57.2f), 90f,
            "locom_m_basicWalk_30f", "idle_m_2_220f",
            new[]
            {
                new Vector3(-71f, 0.26f, 57.2f),
                new Vector3(-34f, 0.26f, 57.2f),
                new Vector3(-2f, 0.26f, 57.2f)
            },
            walkSpeed: 1.20f, pingPong: true, pauseAtEnds: 1.8f, initialTarget: 1);

        AddWalker(grpOuter, "downtown/casual_Female_K", "people_pal_s9", "PaseanteCelular_AvenidaNorte_Este",
            new Vector3(38f, 0.26f, 57.2f), 90f,
            "locom_f_phoneWalking_40f", "idle_selfcheck_1_300f",
            new[]
            {
                new Vector3(12f, 0.26f, 57.2f),
                new Vector3(42f, 0.26f, 57.2f),
                new Vector3(71f, 0.26f, 57.2f)
            },
            walkSpeed: 1.00f, pingPong: true, pauseAtEnds: 2.2f, initialTarget: 2);

        AddWalker(grpOuter, "elder/elder_Female_A", "people_pal_s14", "AdultaMayor_AvenidaNorte",
            new Vector3(6f, 0.26f, 47.0f), 90f,
            "locom_f_slowWalk_40f", "idle_f_2_190f",
            new[]
            {
                new Vector3(-18f, 0.26f, 47.0f),
                new Vector3(12f, 0.26f, 47.0f),
                new Vector3(42f, 0.26f, 47.0f)
            },
            walkSpeed: 0.78f, pingPong: true, pauseAtEnds: 2.4f, initialTarget: 2, animSpeed: 0.92f);

        AddWalker(grpOuter, "professions/Doctor_Male_B", "people_pal_s5", "Doctor_AvenidaEste_Norte",
            new Vector3(73.2f, 0.26f, 36f), 180f,
            "locom_m_basicWalk_30f", "idle_phoneTalking_180f",
            new[]
            {
                new Vector3(73.2f, 0.26f, 54f),
                new Vector3(73.2f, 0.26f, 22f),
                new Vector3(73.2f, 0.26f, -6f)
            },
            walkSpeed: 1.22f, pingPong: true, pauseAtEnds: 1.8f, initialTarget: 1);

        AddWalker(grpOuter, "disabilities/prostheticLeg_girl", "people_pal_s11", "Paseante_EsquinaSurEste",
            new Vector3(73.2f, 0.26f, -28f), 180f,
            "forward", "idle",
            new[]
            {
                new Vector3(73.2f, 0.26f, -12f),
                new Vector3(73.2f, 0.26f, -57.2f),
                new Vector3(40f, 0.26f, -57.2f)
            },
            walkSpeed: 1.12f, pingPong: true, pauseAtEnds: 1.6f, initialTarget: 1);

        AddWalker(grpOuter, "downtown/casual_Male_K", "people_pal_s16", "PaseanteCelular_AvenidaSur_Este",
            new Vector3(16f, 0.26f, -57.2f), -90f,
            "locom_m_phoneWalking_40f", "idle_phoneTalking_180f",
            new[]
            {
                new Vector3(36f, 0.26f, -57.2f),
                new Vector3(6f, 0.26f, -57.2f),
                new Vector3(-24f, 0.26f, -57.2f)
            },
            walkSpeed: 1.02f, pingPong: true, pauseAtEnds: 2.0f, initialTarget: 1);

        AddWalker(grpOuter, "professions/police_Female_A", "people_pal", "Policia_PatrullaSurOeste",
            new Vector3(-52f, 0.26f, -57.2f), -90f,
            "locom_f_basicWalk_30f", "idle_f_1_150f",
            new[]
            {
                new Vector3(-28f, 0.26f, -57.2f),
                new Vector3(-73.2f, 0.26f, -57.2f),
                new Vector3(-73.2f, 0.26f, -24f)
            },
            walkSpeed: 1.25f, pingPong: true, pauseAtEnds: 1.5f, initialTarget: 1);

        AddWalker(grpOuter, "city/casual_Male_G", "people_pal_s19", "Paseante_AvenidaOeste_Centro",
            new Vector3(-73.2f, 0.26f, -6f), 0f,
            "locom_m_slowWalk_40f", "idle_m_1_200f",
            new[]
            {
                new Vector3(-73.2f, 0.26f, -20f),
                new Vector3(-73.2f, 0.26f, 4f),
                new Vector3(-73.2f, 0.26f, 26f)
            },
            walkSpeed: 0.90f, pingPong: true, pauseAtEnds: 2.0f, initialTarget: 1);

        AddWalker(grpOuter, "little_kids/little_boy_B", "people_pal_s8", "Nino_EsquinaNoroeste",
            new Vector3(-73.2f, 0.26f, 42f), 0f,
            "locom_m_jogging_30f", "idle_m_2_220f",
            new[]
            {
                new Vector3(-73.2f, 0.26f, 28f),
                new Vector3(-73.2f, 0.26f, 56.8f),
                new Vector3(-46f, 0.26f, 56.8f)
            },
            walkSpeed: 1.85f, pingPong: true, pauseAtEnds: 1.5f, initialTarget: 1);

        AddWalker(grpOuter, "city/casual_Female_G", "people_pal_s21", "Paseante_AceraEsteInterior",
            new Vector3(63.0f, 0.26f, 14f), 180f,
            "locom_f_basicWalk_30f", "idle_f_2_190f",
            new[]
            {
                new Vector3(44f, 0.26f, 47.0f),
                new Vector3(63.0f, 0.26f, 47.0f),
                new Vector3(63.0f, 0.26f, -21.0f),
                new Vector3(34f, 0.26f, -21.0f)
            },
            walkSpeed: 1.18f, pingPong: true, pauseAtEnds: 1.8f, initialTarget: 2);

        // =====================================================================
        // B. MANZANAS NORTE Y CONECTORES NO/OESTE (6 peatones en movimiento)
        // =====================================================================
        AddWalker(grpNorth, "downtown/casual_Female_K", "people_pal_s2", "Vecina_CircuitoManzanaNO_A",
            new Vector3(-48f, 0.26f, 47.0f), 90f,
            "locom_f_basicWalk_30f", "idle_f_1_150f",
            new[]
            {
                new Vector3(-63.0f, 0.26f, 47.0f),
                new Vector3(-30.0f, 0.26f, 47.0f),
                new Vector3(-30.0f, 0.26f, 21.0f),
                new Vector3(-63.0f, 0.26f, 21.0f)
            },
            walkSpeed: 1.18f, pingPong: false, pauseAtEnds: 0f, initialTarget: 1);

        AddWalker(grpNorth, "city/casual_Male_G", "people_pal_s12", "Vecino_CircuitoManzanaNO_B",
            new Vector3(-45f, 0.26f, 21.3f), 90f,
            "locom_m_phoneWalking_40f", "idle_phoneTalking_180f",
            new[]
            {
                new Vector3(-30.3f, 0.26f, 21.3f),
                new Vector3(-30.3f, 0.26f, 46.7f),
                new Vector3(-62.7f, 0.26f, 46.7f),
                new Vector3(-62.7f, 0.26f, 21.3f)
            },
            walkSpeed: 0.98f, pingPong: false, pauseAtEnds: 0f, initialTarget: 0);

        AddWalker(grpNorth, "downtown/casual_Male_K", "people_pal_s6", "Paseante_ConectorNO_Este",
            new Vector3(-20.0f, 0.26f, 33f), 0f,
            "locom_m_basicWalk_30f", "idle_m_2_220f",
            new[]
            {
                new Vector3(18f, 0.26f, 21.0f),
                new Vector3(-20.0f, 0.26f, 21.0f),
                new Vector3(-20.0f, 0.26f, 47.0f),
                new Vector3(14f, 0.26f, 47.0f)
            },
            walkSpeed: 1.22f, pingPong: true, pauseAtEnds: 1.6f, initialTarget: 2);

        AddWalker(grpNorth, "elder/elder_Female_A", "people_pal_s4", "AdultaMayor_PanaderiaNorte",
            new Vector3(-6f, 0.26f, 21.3f), 90f,
            "locom_f_slowWalk_40f", "idle_f_1_150f",
            new[]
            {
                new Vector3(-19.5f, 0.26f, 21.3f),
                new Vector3(-10.0f, 0.26f, 21.3f),
                new Vector3(8.0f, 0.26f, 21.3f),
                new Vector3(24.0f, 0.26f, 21.3f)
            },
            walkSpeed: 0.76f, pingPong: true, pauseAtEnds: 2.6f, initialTarget: 2, animSpeed: 0.90f);

        AddWalker(grpNorth, "little_kids/little_boy_B", "people_pal_s15", "Nino_ManzanaNorteEste",
            new Vector3(32f, 0.26f, 46.7f), 90f,
            "locom_m_basicWalk_30f", "idle_m_1_200f",
            new[]
            {
                new Vector3(18f, 0.26f, 46.7f),
                new Vector3(62.7f, 0.26f, 46.7f),
                new Vector3(62.7f, 0.26f, 24f)
            },
            walkSpeed: 1.35f, pingPong: true, pauseAtEnds: 1.2f, initialTarget: 1, animSpeed: 1.12f);

        AddWalker(grpNorth, "city/casual_Female_G", "people_pal_s10", "Paseante_ConectorOeste_Sur",
            new Vector3(-46f, 0.26f, 11.0f), 90f,
            "locom_f_basicWalk_30f", "idle_f_2_190f",
            new[]
            {
                new Vector3(-63.0f, 0.26f, 11.0f),
                new Vector3(-30.0f, 0.26f, 11.0f),
                new Vector3(-30.0f, 0.26f, -18.0f)
            },
            walkSpeed: 1.15f, pingPong: true, pauseAtEnds: 1.8f, initialTarget: 1);

        // =====================================================================
        // C. MANZANAS SUR, SUROESTE Y SURESTE (7 peatones en movimiento)
        // =====================================================================
        AddWalker(grpSouth, "downtown/casual_Male_K", "people_pal_s18", "Vecino_CircuitoManzanaSE_A",
            new Vector3(45f, 0.26f, -31.0f), 90f,
            "locom_m_basicWalk_30f", "idle_m_2_220f",
            new[]
            {
                new Vector3(30.0f, 0.26f, -31.0f),
                new Vector3(63.0f, 0.26f, -31.0f),
                new Vector3(63.0f, 0.26f, -47.0f),
                new Vector3(30.0f, 0.26f, -47.0f)
            },
            walkSpeed: 1.18f, pingPong: false, pauseAtEnds: 0f, initialTarget: 1);

        AddWalker(grpSouth, "city/casual_Female_G", "people_pal_s13", "Vecina_CircuitoManzanaSE_B",
            new Vector3(48f, 0.26f, -46.7f), 90f,
            "locom_f_phoneWalking_40f", "idle_selfcheck_1_300f",
            new[]
            {
                new Vector3(30.3f, 0.26f, -46.7f),
                new Vector3(62.7f, 0.26f, -46.7f),
                new Vector3(62.7f, 0.26f, -31.3f),
                new Vector3(30.3f, 0.26f, -31.3f)
            },
            walkSpeed: 0.96f, pingPong: false, pauseAtEnds: 0f, initialTarget: 1);

        AddWalker(grpSouth, "disabilities/prostheticLeg_girl", "people_pal_s5", "Paseante_ManzanaSO_Oeste",
            new Vector3(-63.0f, 0.26f, -18.0f), 180f,
            "forward", "idle",
            new[]
            {
                new Vector3(-63.0f, 0.26f, 9.0f),
                new Vector3(-63.0f, 0.26f, -47.0f),
                new Vector3(-34.0f, 0.26f, -47.0f)
            },
            walkSpeed: 1.10f, pingPong: true, pauseAtEnds: 1.8f, initialTarget: 1);

        AddWalker(grpSouth, "city/casual_Male_G", "people_pal_s20", "Paseante_ManzanaSurCentral",
            new Vector3(-4.0f, 0.26f, -46.7f), 90f,
            "locom_m_basicWalk_30f", "idle_m_1_200f",
            new[]
            {
                new Vector3(-32.0f, 0.26f, -46.7f),
                new Vector3(20.0f, 0.26f, -46.7f),
                new Vector3(20.0f, 0.26f, -21.0f),
                new Vector3(-4.0f, 0.26f, -21.0f)
            },
            walkSpeed: 1.22f, pingPong: true, pauseAtEnds: 1.5f, initialTarget: 1);

        AddWalker(grpSouth, "professions/Doctor_Male_B", "people_pal", "Doctor_AceraSurDeposito",
            new Vector3(2.0f, 0.26f, -21.3f), -90f,
            "locom_m_slowWalk_40f", "idle_phoneTalking_180f",
            new[]
            {
                new Vector3(-24.0f, 0.26f, -21.3f),
                new Vector3(-10.0f, 0.26f, -21.3f),
                new Vector3(19.5f, 0.26f, -21.3f)
            },
            walkSpeed: 0.88f, pingPong: true, pauseAtEnds: 2.2f, initialTarget: 1);

        AddWalker(grpSouth, "professions/police_Female_A", "people_pal_s2", "Policia_RondaGasolinera",
            new Vector3(30.0f, 0.26f, -4.0f), 0f,
            "locom_f_basicWalk_30f", "idle_f_1_150f",
            new[]
            {
                new Vector3(30.0f, 0.26f, -20.5f),
                new Vector3(30.0f, 0.26f, -4.0f),
                new Vector3(30.0f, 0.26f, 16.0f)
            },
            walkSpeed: 1.20f, pingPong: true, pauseAtEnds: 2.0f, initialTarget: 2);

        AddWalker(grpSouth, "downtown/casual_Female_K", "people_pal_s17", "Paseante_ConectorEste_Norte",
            new Vector3(46.0f, 0.26f, -21.0f), 90f,
            "locom_f_basicWalk_30f", "idle_f_2_190f",
            new[]
            {
                new Vector3(31.0f, 0.26f, -21.0f),
                new Vector3(48.0f, 0.26f, -21.0f),
                new Vector3(62.5f, 0.26f, -21.0f)
            },
            walkSpeed: 1.16f, pingPong: true, pauseAtEnds: 1.6f, initialTarget: 2);

        // =====================================================================
        // D. MANZANA CENTRAL Y CORREO (5 peatones en movimiento)
        // =====================================================================
        AddWalker(grpCenter, "city/casual_Male_G", "people_pal_s22", "Paseante_CircuitoManzanaCentral",
            new Vector3(0.0f, 0.26f, -11.0f), 90f,
            "locom_m_basicWalk_30f", "idle_m_2_220f",
            new[]
            {
                new Vector3(-18.0f, 0.26f, 11.0f),
                new Vector3(-20.0f, 0.26f, 11.0f),
                new Vector3(-20.0f, 0.26f, -11.0f),
                new Vector3(20.0f, 0.26f, -11.0f),
                new Vector3(20.0f, 0.26f, 11.0f),
                new Vector3(4.0f, 0.26f, 11.0f)
            },
            walkSpeed: 1.20f, pingPong: true, pauseAtEnds: 1.5f, initialTarget: 3);

        AddWalker(grpCenter, "downtown/casual_Female_K", "people_pal_s23", "PaseanteCelular_CentroOeste",
            new Vector3(-14.0f, 0.26f, 11.2f), -90f,
            "locom_f_phoneWalking_40f", "idle_selfcheck_1_300f",
            new[]
            {
                new Vector3(-4.0f, 0.26f, 11.2f),
                new Vector3(-19.7f, 0.26f, 11.2f),
                new Vector3(-19.7f, 0.26f, -10.8f),
                new Vector3(-4.0f, 0.26f, -10.8f)
            },
            walkSpeed: 0.98f, pingPong: true, pauseAtEnds: 2.0f, initialTarget: 1);

        AddWalker(grpCenter, "elder/elder_Female_A", "people_pal_s6", "AdultaMayor_PlazaCentral",
            new Vector3(15.0f, 0.26f, 10.8f), 90f,
            "locom_f_slowWalk_40f", "idle_f_2_190f",
            new[]
            {
                new Vector3(4.0f, 0.26f, 10.8f),
                new Vector3(19.7f, 0.26f, 10.8f),
                new Vector3(19.7f, 0.26f, -10.8f)
            },
            walkSpeed: 0.75f, pingPong: true, pauseAtEnds: 2.5f, initialTarget: 1, animSpeed: 0.90f);

        AddWalker(grpCenter, "little_kids/little_boy_B", "people_pal_s3", "Nino_AceraCentralSur",
            new Vector3(-8.0f, 0.26f, -11.2f), 90f,
            "locom_m_jogging_30f", "idle_m_2_220f",
            new[]
            {
                new Vector3(-17.0f, 0.26f, -11.2f),
                new Vector3(0.0f, 0.26f, -11.2f),
                new Vector3(17.0f, 0.26f, -11.2f)
            },
            walkSpeed: 1.78f, pingPong: true, pauseAtEnds: 1.4f, initialTarget: 1);

        AddWalker(grpCenter, "downtown/casual_Male_K", "people_pal_s11", "Paseante_PasajeCorreo",
            new Vector3(2.75f, 0.26f, 8.0f), 180f,
            "locom_m_basicWalk_30f", "idle_m_1_200f",
            new[]
            {
                new Vector3(14.0f, 0.26f, 11.0f),
                new Vector3(2.75f, 0.26f, 11.0f),
                new Vector3(2.75f, 0.26f, 3.8f)
            },
            walkSpeed: 1.12f, pingPong: true, pauseAtEnds: 2.0f, initialTarget: 2);

        // =====================================================================
        // E. CRUCES PEATONALES EN PASOS DE CEBRA (6 peatones cruzando calles)
        // =====================================================================
        AddWalker(grpCross, "city/casual_Female_G", "people_pal_s8", "PeatonCruce_NorteOeste",
            new Vector3(-29.3f, 0.26f, 21.0f), 90f,
            "locom_f_basicWalk_30f", "idle_f_1_150f",
            new[]
            {
                new Vector3(-36.0f, 0.26f, 21.0f),
                new Vector3(-29.3f, 0.26f, 21.0f),
                new Vector3(-28.8f, 0.11f, 21.0f),
                new Vector3(-21.2f, 0.11f, 21.0f),
                new Vector3(-20.7f, 0.26f, 21.0f),
                new Vector3(-13.0f, 0.26f, 21.0f)
            },
            walkSpeed: 1.25f, pingPong: true, pauseAtEnds: 2.0f, initialTarget: 2);

        AddWalker(grpCross, "city/casual_Male_G", "people_pal_s14", "PeatonCruce_SurEste",
            new Vector3(20.7f, 0.26f, -21.0f), 90f,
            "locom_m_basicWalk_30f", "idle_m_2_220f",
            new[]
            {
                new Vector3(14.0f, 0.26f, -21.0f),
                new Vector3(20.7f, 0.26f, -21.0f),
                new Vector3(21.2f, 0.11f, -21.0f),
                new Vector3(28.8f, 0.11f, -21.0f),
                new Vector3(29.3f, 0.26f, -21.0f),
                new Vector3(38.0f, 0.26f, -21.0f)
            },
            walkSpeed: 1.25f, pingPong: true, pauseAtEnds: 2.0f, initialTarget: 2);

        AddWalker(grpCross, "downtown/casual_Male_K", "people_pal_s4", "PeatonCruce_ConectorOeste",
            new Vector3(-30.0f, 0.26f, 11.7f), 0f,
            "locom_m_basicWalk_30f", "idle_phoneTalking_180f",
            new[]
            {
                new Vector3(-30.0f, 0.26f, 5.0f),
                new Vector3(-30.0f, 0.26f, 11.7f),
                new Vector3(-30.0f, 0.11f, 12.2f),
                new Vector3(-30.0f, 0.11f, 19.8f),
                new Vector3(-30.0f, 0.26f, 20.3f),
                new Vector3(-30.0f, 0.26f, 28.0f)
            },
            walkSpeed: 1.22f, pingPong: true, pauseAtEnds: 2.2f, initialTarget: 2);

        AddWalker(grpCross, "disabilities/prostheticLeg_girl", "people_pal_s19", "PeatonCruce_AvenidaNorte",
            new Vector3(-25.0f, 0.11f, 47.5f), 90f,
            "forward", "idle",
            new[]
            {
                new Vector3(-36.0f, 0.26f, 47.0f),
                new Vector3(-29.3f, 0.26f, 47.2f),
                new Vector3(-28.8f, 0.11f, 47.5f),
                new Vector3(-21.2f, 0.11f, 47.5f),
                new Vector3(-20.7f, 0.26f, 47.2f),
                new Vector3(-14.0f, 0.26f, 47.0f)
            },
            walkSpeed: 1.15f, pingPong: true, pauseAtEnds: 2.0f, initialTarget: 3);

        AddWalker(grpCross, "downtown/casual_Female_K", "people_pal_s1", "PeatonCruce_AvenidaSur",
            new Vector3(20.7f, 0.26f, -47.2f), 90f,
            "locom_f_basicWalk_30f", "idle_f_2_190f",
            new[]
            {
                new Vector3(14.0f, 0.26f, -47.0f),
                new Vector3(20.7f, 0.26f, -47.2f),
                new Vector3(21.2f, 0.11f, -47.5f),
                new Vector3(28.8f, 0.11f, -47.5f),
                new Vector3(29.3f, 0.26f, -47.2f),
                new Vector3(36.0f, 0.26f, -47.0f)
            },
            walkSpeed: 1.24f, pingPong: true, pauseAtEnds: 2.0f, initialTarget: 2);

        AddWalker(grpCross, "professions/Doctor_Male_B", "people_pal_s9", "PeatonCruce_FrenteDeposito",
            new Vector3(-20.4f, 0.26f, -11.5f), -90f,
            "locom_m_basicWalk_30f", "idle_m_1_200f",
            new[]
            {
                new Vector3(-20.0f, 0.26f, -6.0f),
                new Vector3(-20.4f, 0.26f, -11.5f),
                new Vector3(-21.2f, 0.11f, -16.0f),
                new Vector3(-28.8f, 0.11f, -16.0f),
                new Vector3(-30.0f, 0.26f, -15.0f),
                new Vector3(-30.0f, 0.26f, -6.0f)
            },
            walkSpeed: 1.24f, pingPong: true, pauseAtEnds: 2.2f, initialTarget: 2);

        // =====================================================================
        // F. VECINOS AMBIENTALES ANIMADOS EN HITOS CLAVE (6 personajes)
        // =====================================================================
        AddAmbient(grpAmbient, "worker_Male_constructor_B", null, "Operario_DepositoMensajeria",
            new Vector3(-25.5f, 0.26f, -21.0f), 45f, "wrenchUse");
        AddAmbient(grpAmbient, "downtown/casual_Female_K", "people_pal_s12", "Vecina_CharlaTorreNorte_A",
            new Vector3(7.5f, 0.26f, 58.2f), 90f, "idle_f_2_190f");
        AddAmbient(grpAmbient, "disabilities/prostheticLeg_girl", "people_pal_s3", "Vecina_CharlaTorreNorte_B",
            new Vector3(8.8f, 0.26f, 58.2f), 270f, "talking");
        AddAmbient(grpAmbient, "downtown/casual_Male_K", "people_pal_s7", "Cliente_Gasolinera",
            new Vector3(30.3f, 0.26f, 4.5f), 90f, "idle_phoneTalking_180f");
        AddAmbient(grpAmbient, "city/casual_Male_G", "people_pal_s15", "Vecino_CharlaTorreSur_A",
            new Vector3(-8.6f, 0.26f, -58.2f), 90f, "idle_phoneTalking_180f");
        AddAmbient(grpAmbient, "elder/elder_Female_A", "people_pal_s18", "Vecina_CharlaTorreSur_B",
            new Vector3(-7.3f, 0.26f, -58.2f), 270f, "idle_f_1_150f");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Barrio population actualizada: 42 peatones City People (36 en movimiento por todas las aceras/cruces y 6 ambientales animados).");
    }

    private static void EnsureExtraAnimatorStates()
    {
        AddClipsToController(AnimFolder + "City F Animator.controller", new[]
        {
            AnimFolder + "locom_f_slowWalk_40f.fbx",
            AnimFolder + "locom_f_phoneWalking_40f.fbx"
        });

        AddClipsToController(AnimFolder + "City M Animator.controller", new[]
        {
            AnimFolder + "locom_m_slowWalk_40f.fbx",
            AnimFolder + "locom_m_phoneWalking_40f.fbx",
            AnimFolder + "idle_m_1_200f.fbx"
        });
    }

    private static void AddClipsToController(string controllerPath, string[] clipPaths)
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (controller == null || controller.layers.Length == 0) return;

        var sm = controller.layers[0].stateMachine;
        bool dirty = false;

        foreach (string cp in clipPaths)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(cp);
            if (clip == null) continue;

            bool exists = false;
            foreach (var st in sm.states)
            {
                if (st.state.name == clip.name)
                {
                    exists = true;
                    break;
                }
            }

            if (!exists)
            {
                var state = sm.AddState(clip.name);
                state.motion = clip;
                dirty = true;
            }
        }

        if (dirty)
        {
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
        }
    }

    private static Transform CreateGroup(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    private static GameObject AddAmbient(
        Transform parent,
        string relativePath,
        string paletteName,
        string objectName,
        Vector3 position,
        float yaw,
        string idleAnimState)
    {
        var go = AddPerson(parent, relativePath, paletteName, objectName, position, yaw);
        var walker = go.AddComponent<CityPeopleSidewalkWalker>();
        walker.Configure(go.GetComponentInChildren<Animator>(), string.Empty, idleAnimState, null, 0.8f, false, 0f);
        return go;
    }

    private static GameObject AddWalker(
        Transform parent,
        string relativePath,
        string paletteName,
        string objectName,
        Vector3 position,
        float yaw,
        string walkState,
        string idleState,
        Vector3[] route,
        float walkSpeed,
        bool pingPong,
        float pauseAtEnds,
        int initialTarget,
        float animSpeed = 1f)
    {
        var go = AddPerson(parent, relativePath, paletteName, objectName, position, yaw);
        var walker = go.AddComponent<CityPeopleSidewalkWalker>();
        walker.Configure(
            go.GetComponentInChildren<Animator>(),
            walkState,
            idleState,
            route,
            walkSpeed,
            pingPong,
            pauseAtEnds,
            initialTarget,
            animSpeed);
        return go;
    }

    private static GameObject AddPerson(
        Transform parent,
        string relativePath,
        string paletteName,
        string objectName,
        Vector3 position,
        float yaw)
    {
        string path = People + relativePath + ".prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) throw new System.Exception("Missing City People prefab: " + path);

        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.name = objectName;
        go.transform.position = position;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        var animator = go.GetComponentInChildren<Animator>();
        if (animator != null)
        {
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
        }

        var cityPeople = go.GetComponent<global::CityPeople.CityPeople>();
        if (cityPeople != null)
        {
            var settings = new SerializedObject(cityPeople);
            var autoplay = settings.FindProperty("AutoPlayAnimations");
            if (autoplay != null) autoplay.boolValue = false;

            if (!string.IsNullOrEmpty(paletteName))
            {
                var palMat = AssetDatabase.LoadAssetAtPath<Material>(Palettes + paletteName + ".mat");
                if (palMat != null)
                {
                    var palProp = settings.FindProperty("PaletteOverride");
                    if (palProp != null) palProp.objectReferenceValue = palMat;

                    // Aplicar paleta también en modo Editor para visualizar la variedad sin esperar a Play Mode
                    foreach (var r in go.GetComponentsInChildren<Renderer>())
                    {
                        if (r.sharedMaterial != null && r.sharedMaterial.name.StartsWith("people_pal"))
                            r.sharedMaterial = palMat;
                    }
                }
            }

            settings.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.RecordPrefabInstancePropertyModifications(cityPeople);
        }

        // Añadir CapsuleCollider ligero para presencia física en el mundo
        var col = go.GetComponent<CapsuleCollider>();
        if (col == null) col = go.AddComponent<CapsuleCollider>();
        col.center = new Vector3(0f, 0.88f, 0f);
        col.radius = 0.28f;
        col.height = 1.75f;
        col.direction = 1;

        return go;
    }

    private static void AddCar(Transform parent, string prefabName, string objectName, Vector3 position, float yaw)
    {
        string path = Cars + prefabName + ".prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) throw new System.Exception("Missing vehicle prefab: " + path);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.name = objectName;
        go.transform.localPosition = position;
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
    }

    private static void RemoveGeneratedCar(Transform parent, string objectName)
    {
        var child = parent.Find(objectName);
        if (child != null) Object.DestroyImmediate(child.gameObject);
    }
}
