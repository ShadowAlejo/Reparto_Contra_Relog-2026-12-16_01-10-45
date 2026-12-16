using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildBarrioExpansion
{
    private const string ScenePath = "Assets/Scenes/Barrio.unity";

    private const string Casa01Path = "Assets/Prefabs/Casa_Barrio_01.prefab";
    private const string Casa02Path = "Assets/Prefabs/Casa_Barrio_02.prefab";
    private const string Casa03Path = "Assets/Prefabs/Casa_Barrio_03.prefab";
    private const string BakerHousePath = "Assets/LowpolyBakersHouse/Prefabs/Baker_house.prefab";
    private const string BarrelPath = "Assets/LowpolyBakersHouse/Prefabs/Barrel.prefab";
    private const string Building7BPath = "Assets/Toon Gas Station/Prefabs/Building_7B.prefab";
    private const string Building7CPath = "Assets/Toon Gas Station/Prefabs/Building_7C.prefab";

    [MenuItem("Tools/Barrio/Expand Barrio Neighborhood")]
    public static void BuildExpansion()
    {
        UpgradePackMaterialsToUrp();
        FixCasaPrefabRoofs();

        var scene = ScenePath == EditorSceneManager.GetActiveScene().path
            ? EditorSceneManager.GetActiveScene()
            : EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        var barrio = GameObject.Find("Barrio");
        if (barrio == null)
            throw new System.Exception("No se encontró el objeto raíz 'Barrio' en la escena.");

        var env = barrio.transform.Find("Environment");
        var buildings = barrio.transform.Find("Buildings");
        var props = barrio.transform.Find("Props");
        var gameplay = barrio.transform.Find("Gameplay");
        var ui = barrio.transform.Find("UI");

        if (env == null || buildings == null || props == null || gameplay == null)
            throw new System.Exception("Faltan grupos base dentro de 'Barrio'.");

        // Limpiar ampliación previa si se re-ejecuta (idempotente)
        DestroyChildIfExists(env, "Expansion_Environment");
        DestroyChildIfExists(buildings, "Expansion_Houses");
        DestroyChildIfExists(props, "Expansion_Props");
        var deliveryPoints = gameplay.Find("DeliveryPoints");
        if (deliveryPoints != null)
            DestroyChildIfExists(deliveryPoints, "Expansion_DeliveryPoints");

        var peatonesRoot = GameObject.Find("Peatones_CityPeople");
        if (peatonesRoot != null)
            DestroyChildIfExists(peatonesRoot.transform, "Expansion_Peatones");

        // Cargar materiales propios del barrio
        var matGrass = LoadMat("Assets/Materials/Barrio_Grass.mat");
        var matAsphalt = LoadMat("Assets/Materials/Barrio_Asphalt.mat");
        var matSidewalk = LoadMat("Assets/Materials/Barrio_Sidewalk.mat");
        var matWhite = LoadMat("Assets/Materials/Barrio_WarmWhite.mat");
        var matYellow = LoadMat("Assets/Materials/Barrio_DeliveryYellow.mat");
        var matOrange = LoadMat("Assets/Materials/Barrio_Orange.mat");
        var matDepotRed = LoadMat("Assets/Materials/Barrio_DepotRed.mat");
        var matDark = LoadMat("Assets/Materials/Barrio_Dark.mat");

        // 1. Ampliar terreno base y ajustar 3 bordes de acera para abrir intersecciones limpias
        var ground = env.Find("Ground_80x60");
        if (ground != null)
        {
            ground.localPosition = new Vector3(0f, -0.25f, 0f);
            ground.localScale = new Vector3(196f, 0.5f, 160f);
            var mr = ground.GetComponent<MeshRenderer>();
            if (mr != null && matGrass != null) mr.sharedMaterial = matGrass;
        }

        // Abrir paso hacia el norte en X = -25 (Z = 21)
        var swN21 = env.Find("Sidewalk_NorthSouth_21");
        if (swN21 != null)
        {
            swN21.localPosition = new Vector3(4.05f, 0.13f, 21.00f);
            swN21.localScale = new Vector3(49.90f, 0.26f, 1.80f);
        }

        // Abrir paso hacia el oeste en Z = 16 (X = -30)
        var swW30 = env.Find("Sidewalk_EastWest_-30");
        if (swW30 != null)
        {
            swW30.localPosition = new Vector3(-30.00f, 0.13f, -3.99f);
            swW30.localScale = new Vector3(1.80f, 0.26f, 31.78f);
        }

        // Abrir paso hacia el sur en X = 25 (Z = -21)
        var swS21 = env.Find("Sidewalk_NorthSouth_-21");
        if (swS21 != null)
        {
            swS21.localPosition = new Vector3(-4.05f, 0.13f, -21.00f);
            swS21.localScale = new Vector3(49.90f, 0.26f, 1.80f);
        }

        // Reubicar árbol que quedaría sobre la nueva calle conectora este (Z = -26)
        var treesGroup = props.Find("Trees");
        if (treesGroup != null)
        {
            foreach (Transform t in treesGroup)
            {
                if (Vector3.Distance(t.position, new Vector3(35f, 0f, -25f)) < 1.5f ||
                    Vector3.Distance(t.position, new Vector3(35f, 0f, -19f)) < 0.5f)
                {
                    t.position = new Vector3(35f, 0f, -18.5f);
                }
            }
        }

        // 2. Construir red vial ampliada, aceras, líneas de carril y pasos peatonales
        var expEnv = CreateGroup(env, "Expansion_Environment");

        // Anillo exterior (X = ±68, Z = ±52)
        CreateBox(expEnv, "Road_OuterNorth", new Vector3(0f, 0.02f, 52f), new Vector3(144f, 0.12f, 8f), matAsphalt);
        CreateBox(expEnv, "Road_OuterSouth", new Vector3(0f, 0.02f, -52f), new Vector3(144f, 0.12f, 8f), matAsphalt);
        CreateBox(expEnv, "Road_OuterWest", new Vector3(-68f, 0.02f, 0f), new Vector3(8f, 0.12f, 112f), matAsphalt);
        CreateBox(expEnv, "Road_OuterEast", new Vector3(68f, 0.02f, 0f), new Vector3(8f, 0.12f, 112f), matAsphalt);

        // 4 calles conectoras entre el anillo central y el anillo exterior
        CreateBox(expEnv, "Road_Connect_NW", new Vector3(-25f, 0.02f, 35f), new Vector3(8f, 0.12f, 34f), matAsphalt);
        CreateBox(expEnv, "Road_Connect_W", new Vector3(-48f, 0.02f, 16f), new Vector3(40f, 0.12f, 8f), matAsphalt);
        CreateBox(expEnv, "Road_Connect_SE", new Vector3(25f, 0.02f, -35f), new Vector3(8f, 0.12f, 34f), matAsphalt);
        CreateBox(expEnv, "Road_Connect_E", new Vector3(46.5f, 0.02f, -26f), new Vector3(43f, 0.12f, 8f), matAsphalt);

        // Aceras perimetrales e internas (segmentadas exactamente entre intersecciones)
        CreateBox(expEnv, "Sidewalk_OuterNorth_Top", new Vector3(0f, 0.13f, 57f), new Vector3(147.8f, 0.26f, 1.8f), matSidewalk);
        CreateBox(expEnv, "Sidewalk_OuterNorth_Bot_W", new Vector3(-46.5f, 0.13f, 47f), new Vector3(34.8f, 0.26f, 1.8f), matSidewalk);
        CreateBox(expEnv, "Sidewalk_OuterNorth_Bot_E", new Vector3(21.5f, 0.13f, 47f), new Vector3(84.8f, 0.26f, 1.8f), matSidewalk);

        CreateBox(expEnv, "Sidewalk_OuterSouth_Bot", new Vector3(0f, 0.13f, -57f), new Vector3(147.8f, 0.26f, 1.8f), matSidewalk);
        CreateBox(expEnv, "Sidewalk_OuterSouth_Top_W", new Vector3(-21.5f, 0.13f, -47f), new Vector3(84.8f, 0.26f, 1.8f), matSidewalk);
        CreateBox(expEnv, "Sidewalk_OuterSouth_Top_E", new Vector3(46.5f, 0.13f, -47f), new Vector3(34.8f, 0.26f, 1.8f), matSidewalk);

        CreateBox(expEnv, "Sidewalk_OuterWest_Outer", new Vector3(-73f, 0.13f, 0f), new Vector3(1.8f, 0.26f, 112.2f), matSidewalk);
        CreateBox(expEnv, "Sidewalk_OuterWest_Inner_N", new Vector3(-63f, 0.13f, 34f), new Vector3(1.8f, 0.26f, 27.8f), matSidewalk);
        CreateBox(expEnv, "Sidewalk_OuterWest_Inner_S", new Vector3(-63f, 0.13f, -18f), new Vector3(1.8f, 0.26f, 59.8f), matSidewalk);

        CreateBox(expEnv, "Sidewalk_OuterEast_Outer", new Vector3(73f, 0.13f, 0f), new Vector3(1.8f, 0.26f, 112.2f), matSidewalk);
        CreateBox(expEnv, "Sidewalk_OuterEast_Inner_N", new Vector3(63f, 0.13f, 13f), new Vector3(1.8f, 0.26f, 69.8f), matSidewalk);
        CreateBox(expEnv, "Sidewalk_OuterEast_Inner_S", new Vector3(63f, 0.13f, -39f), new Vector3(1.8f, 0.26f, 17.8f), matSidewalk);

        CreateBox(expEnv, "Sidewalk_ConnNW_W", new Vector3(-30f, 0.13f, 34f), new Vector3(1.8f, 0.26f, 27.8f), matSidewalk);
        CreateBox(expEnv, "Sidewalk_ConnNW_E", new Vector3(-20f, 0.13f, 34f), new Vector3(1.8f, 0.26f, 27.8f), matSidewalk);

        CreateBox(expEnv, "Sidewalk_ConnW_N", new Vector3(-46.5f, 0.13f, 21f), new Vector3(34.8f, 0.26f, 1.8f), matSidewalk);
        CreateBox(expEnv, "Sidewalk_ConnW_S", new Vector3(-46.5f, 0.13f, 11f), new Vector3(34.8f, 0.26f, 1.8f), matSidewalk);

        CreateBox(expEnv, "Sidewalk_ConnSE_W", new Vector3(20f, 0.13f, -34f), new Vector3(1.8f, 0.26f, 27.8f), matSidewalk);
        CreateBox(expEnv, "Sidewalk_ConnSE_E_N", new Vector3(30f, 0.13f, -19.95f), new Vector3(1.8f, 0.26f, 3.9f), matSidewalk);
        CreateBox(expEnv, "Sidewalk_ConnSE_E_S", new Vector3(30f, 0.13f, -39f), new Vector3(1.8f, 0.26f, 17.8f), matSidewalk);

        CreateBox(expEnv, "Sidewalk_ConnE_N", new Vector3(46.5f, 0.13f, -21f), new Vector3(34.8f, 0.26f, 1.8f), matSidewalk);
        CreateBox(expEnv, "Sidewalk_ConnE_S", new Vector3(46.5f, 0.13f, -31f), new Vector3(34.8f, 0.26f, 1.8f), matSidewalk);

        // Líneas discontinuas de carril
        AddHorizontalDashes(expEnv, 52f, -60f, -32f, matWhite);
        AddHorizontalDashes(expEnv, 52f, -18f, 60f, matWhite);
        AddHorizontalDashes(expEnv, -52f, -60f, 18f, matWhite);
        AddHorizontalDashes(expEnv, -52f, 32f, 60f, matWhite);
        AddHorizontalDashes(expEnv, 16f, -60f, -33f, matWhite);
        AddHorizontalDashes(expEnv, -26f, 33f, 60f, matWhite);

        AddVerticalDashes(expEnv, -68f, -44f, 8f, matWhite);
        AddVerticalDashes(expEnv, -68f, 24f, 44f, matWhite);
        AddVerticalDashes(expEnv, 68f, -44f, -33f, matWhite);
        AddVerticalDashes(expEnv, 68f, -18f, 44f, matWhite);
        AddVerticalDashes(expEnv, -25f, 24f, 44f, matWhite);
        AddVerticalDashes(expEnv, 25f, -44f, -24f, matWhite);

        // Pasos de cebra en las nuevas intersecciones
        AddCrosswalkAcrossX(expEnv, -25f, 47.5f, matWhite);
        AddCrosswalkAcrossX(expEnv, -25f, 21.0f, matWhite);
        AddCrosswalkAcrossX(expEnv, 25f, -21.0f, matWhite);
        AddCrosswalkAcrossX(expEnv, 25f, -47.5f, matWhite);
        AddCrosswalkAcrossX(expEnv, -68f, 47.5f, matWhite);
        AddCrosswalkAcrossX(expEnv, -68f, -47.5f, matWhite);
        AddCrosswalkAcrossX(expEnv, 68f, 47.5f, matWhite);
        AddCrosswalkAcrossX(expEnv, 68f, -47.5f, matWhite);
        AddCrosswalkAcrossZ(expEnv, -63.5f, 16f, matWhite);
        AddCrosswalkAcrossZ(expEnv, -30.0f, 16f, matWhite);
        AddCrosswalkAcrossZ(expEnv, 30.0f, -26f, matWhite);
        AddCrosswalkAcrossZ(expEnv, 63.5f, -26f, matWhite);

        // 3. Colocar 50 nuevas casas y edificios residenciales
        var expHouses = CreateGroup(buildings, "Expansion_Houses");
        var houseSpecs = new List<HousePlacement>
        {
            // Fila 1: Perímetro Norte Exterior (mirando al Sur -> rot 180)
            new HousePlacement(Casa02Path, "Casa_NorteExt_01", new Vector3(-60f, 0f, 63.5f), 180f, true, new Vector3(-60f, 0.13f, 58.9f), new Vector3(1.5f, 0.25f, 2.2f)),
            new HousePlacement(BakerHousePath, "CasaPanadero_NorteExt_02", new Vector3(-44f, 0.1f, 64.0f), 180f, true, new Vector3(-44f, 0.13f, 58.9f), new Vector3(1.6f, 0.25f, 2.2f)),
            new HousePlacement(Casa01Path, "Casa_NorteExt_03", new Vector3(-28f, 0f, 63.5f), 180f, true, new Vector3(-28f, 0.13f, 58.9f), new Vector3(1.5f, 0.25f, 2.2f)),
            new HousePlacement(Casa03Path, "Casa_NorteExt_04", new Vector3(-12f, 0f, 63.5f), 180f, true, new Vector3(-12f, 0.13f, 58.9f), new Vector3(1.5f, 0.25f, 2.2f)),
            new HousePlacement(Building7BPath, "EdificioResidencial_Norte_05", new Vector3(5f, 0f, 65.0f), 0f, true, new Vector3(5f, 0.13f, 58.5f), new Vector3(2.4f, 0.25f, 1.8f)),
            new HousePlacement(Casa01Path, "Casa_NorteExt_06", new Vector3(22f, 0f, 63.5f), 180f, true, new Vector3(22f, 0.13f, 58.9f), new Vector3(1.5f, 0.25f, 2.2f)),
            new HousePlacement(BakerHousePath, "CasaPanadero_NorteExt_07", new Vector3(39f, 0.1f, 64.0f), 180f, true, new Vector3(39f, 0.13f, 58.9f), new Vector3(1.6f, 0.25f, 2.2f)),
            new HousePlacement(Casa02Path, "Casa_NorteExt_08", new Vector3(56f, 0f, 63.5f), 180f, true, new Vector3(56f, 0.13f, 58.9f), new Vector3(1.5f, 0.25f, 2.2f)),

            // Fila 2: Manzana Noroeste (4 casas)
            new HousePlacement(BakerHousePath, "CasaPanadero_ManzanaNO_01", new Vector3(-55f, 0.1f, 40.5f), 0f, true, new Vector3(-55f, 0.13f, 45.2f), new Vector3(1.6f, 0.25f, 2.0f)),
            new HousePlacement(Casa02Path, "Casa_ManzanaNO_02", new Vector3(-38f, 0f, 41.0f), 0f, true, new Vector3(-38f, 0.13f, 45.3f), new Vector3(1.5f, 0.25f, 2.0f)),
            new HousePlacement(Casa01Path, "Casa_ManzanaNO_03", new Vector3(-55f, 0f, 26.5f), 180f, true, new Vector3(-55f, 0.13f, 22.4f), new Vector3(1.5f, 0.25f, 1.8f)),
            new HousePlacement(Casa03Path, "Casa_ManzanaNO_04", new Vector3(-38f, 0f, 26.5f), 180f, true, new Vector3(-38f, 0.13f, 22.4f), new Vector3(1.5f, 0.25f, 1.8f)),

            // Fila 3: Manzana Norte Central/Este interior (mirando al Norte -> rot 0)
            new HousePlacement(Casa03Path, "Casa_NorteInt_01", new Vector3(-10f, 0f, 41.0f), 0f, true, new Vector3(-10f, 0.13f, 45.3f), new Vector3(1.5f, 0.25f, 2.0f)),
            new HousePlacement(Casa02Path, "Casa_NorteInt_02", new Vector3(8f, 0f, 41.0f), 0f, true, new Vector3(8f, 0.13f, 45.3f), new Vector3(1.5f, 0.25f, 2.0f)),
            new HousePlacement(BakerHousePath, "CasaPanadero_NorteInt_03", new Vector3(25f, 0.1f, 40.5f), 0f, true, new Vector3(25f, 0.13f, 45.2f), new Vector3(1.6f, 0.25f, 2.0f)),
            new HousePlacement(Casa01Path, "Casa_NorteInt_04", new Vector3(42f, 0f, 41.0f), 0f, true, new Vector3(42f, 0.13f, 45.3f), new Vector3(1.5f, 0.25f, 2.0f)),

            // Fila 4: Perímetro Oeste Exterior (mirando al Este -> rot 90)
            new HousePlacement(Casa03Path, "Casa_OesteExt_01", new Vector3(-79.5f, 0f, 42f), 90f, true, new Vector3(-74.9f, 0.13f, 42f), new Vector3(2.2f, 0.25f, 1.5f)),
            new HousePlacement(BakerHousePath, "CasaPanadero_OesteExt_02", new Vector3(-80.0f, 0.1f, 25f), 90f, true, new Vector3(-74.9f, 0.13f, 25f), new Vector3(2.2f, 0.25f, 1.6f)),
            new HousePlacement(Building7CPath, "EdificioResidencial_Oeste_03", new Vector3(-81.0f, 0f, 7f), 90f, true, new Vector3(-74.5f, 0.13f, 7f), new Vector3(1.8f, 0.25f, 2.4f)),
            new HousePlacement(Casa01Path, "Casa_OesteExt_04", new Vector3(-79.5f, 0f, -11f), 90f, true, new Vector3(-74.9f, 0.13f, -11f), new Vector3(2.2f, 0.25f, 1.5f)),
            new HousePlacement(BakerHousePath, "CasaPanadero_OesteExt_05", new Vector3(-80.0f, 0.1f, -27f), 90f, true, new Vector3(-74.9f, 0.13f, -27f), new Vector3(2.2f, 0.25f, 1.6f)),
            new HousePlacement(Casa02Path, "Casa_OesteExt_06", new Vector3(-79.5f, 0f, -43f), 90f, true, new Vector3(-74.9f, 0.13f, -43f), new Vector3(2.2f, 0.25f, 1.5f)),

            // Fila 5: Manzana Suroeste Interior (6 casas)
            new HousePlacement(Casa02Path, "Casa_ManzanaSO_01", new Vector3(-53f, 0f, 5.0f), 0f, true, new Vector3(-53f, 0.13f, 9.3f), new Vector3(1.5f, 0.25f, 2.0f)),
            new HousePlacement(BakerHousePath, "CasaPanadero_ManzanaSO_02", new Vector3(-37f, 0.1f, 4.5f), 0f, true, new Vector3(-37f, 0.13f, 9.2f), new Vector3(1.6f, 0.25f, 2.0f)),
            new HousePlacement(Casa03Path, "Casa_ManzanaSO_03", new Vector3(-56.5f, 0f, -12f), 270f, true, new Vector3(-61.1f, 0.13f, -12f), new Vector3(2.2f, 0.25f, 1.5f)),
            new HousePlacement(Casa01Path, "Casa_ManzanaSO_04", new Vector3(-56.5f, 0f, -27f), 270f, true, new Vector3(-61.1f, 0.13f, -27f), new Vector3(2.2f, 0.25f, 1.5f)),
            new HousePlacement(BakerHousePath, "CasaPanadero_ManzanaSO_05", new Vector3(-54f, 0.1f, -40.5f), 180f, true, new Vector3(-54f, 0.13f, -45.2f), new Vector3(1.6f, 0.25f, 2.0f)),
            new HousePlacement(Casa02Path, "Casa_ManzanaSO_06", new Vector3(-37f, 0f, -41.0f), 180f, true, new Vector3(-37f, 0.13f, -45.3f), new Vector3(1.5f, 0.25f, 2.0f)),

            // Fila 6: Manzana Sur Central Interior (mirando al Sur -> rot 180)
            new HousePlacement(Casa01Path, "Casa_SurInt_01", new Vector3(-19f, 0f, -41.0f), 180f, true, new Vector3(-19f, 0.13f, -45.3f), new Vector3(1.5f, 0.25f, 2.0f)),
            new HousePlacement(BakerHousePath, "CasaPanadero_SurInt_02", new Vector3(-2f, 0.1f, -40.5f), 180f, true, new Vector3(-2f, 0.13f, -45.2f), new Vector3(1.6f, 0.25f, 2.0f)),
            new HousePlacement(Casa03Path, "Casa_SurInt_03", new Vector3(13f, 0f, -41.0f), 180f, true, new Vector3(13f, 0.13f, -45.3f), new Vector3(1.5f, 0.25f, 2.0f)),

            // Fila 7: Perímetro Sur Exterior (mirando al Norte -> rot 0)
            new HousePlacement(Casa03Path, "Casa_SurExt_01", new Vector3(-58f, 0f, -63.5f), 0f, true, new Vector3(-58f, 0.13f, -58.9f), new Vector3(1.5f, 0.25f, 2.2f)),
            new HousePlacement(BakerHousePath, "CasaPanadero_SurExt_02", new Vector3(-41f, 0.1f, -64.0f), 0f, true, new Vector3(-41f, 0.13f, -58.9f), new Vector3(1.6f, 0.25f, 2.2f)),
            new HousePlacement(Casa01Path, "Casa_SurExt_03", new Vector3(-24f, 0f, -63.5f), 0f, true, new Vector3(-24f, 0.13f, -58.9f), new Vector3(1.5f, 0.25f, 2.2f)),
            new HousePlacement(Building7BPath, "EdificioResidencial_Sur_04", new Vector3(-6f, 0f, -65.0f), 180f, true, new Vector3(-6f, 0.13f, -58.5f), new Vector3(2.4f, 0.25f, 1.8f)),
            new HousePlacement(Casa02Path, "Casa_SurExt_05", new Vector3(12f, 0f, -63.5f), 0f, true, new Vector3(12f, 0.13f, -58.9f), new Vector3(1.5f, 0.25f, 2.2f)),
            new HousePlacement(Casa03Path, "Casa_SurExt_06", new Vector3(36f, 0f, -63.5f), 0f, true, new Vector3(36f, 0.13f, -58.9f), new Vector3(1.5f, 0.25f, 2.2f)),
            new HousePlacement(BakerHousePath, "CasaPanadero_SurExt_07", new Vector3(54f, 0.1f, -64.0f), 0f, true, new Vector3(54f, 0.13f, -58.9f), new Vector3(1.6f, 0.25f, 2.2f)),

            // Fila 8: Manzana Sureste (2 casas)
            new HousePlacement(Casa02Path, "Casa_ManzanaSE_01", new Vector3(38f, 0f, -41.0f), 180f, true, new Vector3(38f, 0.13f, -45.3f), new Vector3(1.5f, 0.25f, 2.0f)),
            new HousePlacement(Casa01Path, "Casa_ManzanaSE_02", new Vector3(54f, 0f, -37.0f), 0f, true, new Vector3(54f, 0.13f, -32.7f), new Vector3(1.5f, 0.25f, 2.0f)),

            // Fila 9: Manzana Este Central (detrás de Gasolinera, mirando al Este -> rot 90)
            new HousePlacement(Casa03Path, "Casa_EsteInt_01", new Vector3(56.5f, 0f, -11f), 90f, true, new Vector3(61.1f, 0.13f, -11f), new Vector3(2.2f, 0.25f, 1.5f)),
            new HousePlacement(BakerHousePath, "CasaPanadero_EsteInt_02", new Vector3(56.0f, 0.1f, 6f), 90f, true, new Vector3(61.1f, 0.13f, 6f), new Vector3(2.2f, 0.25f, 1.6f)),
            new HousePlacement(Casa02Path, "Casa_EsteInt_03", new Vector3(56.5f, 0f, 23f), 90f, true, new Vector3(61.1f, 0.13f, 23f), new Vector3(2.2f, 0.25f, 1.5f)),

            // Fila 10: Perímetro Este Exterior (mirando al Oeste -> rot 270)
            new HousePlacement(Casa01Path, "Casa_EsteExt_01", new Vector3(79.5f, 0f, 44f), 270f, true, new Vector3(74.9f, 0.13f, 44f), new Vector3(2.2f, 0.25f, 1.5f)),
            new HousePlacement(Building7CPath, "EdificioResidencial_Este_02", new Vector3(81.0f, 0f, 26f), 180f, true, new Vector3(74.5f, 0.13f, 26f), new Vector3(1.8f, 0.25f, 2.4f)),
            new HousePlacement(BakerHousePath, "CasaPanadero_EsteExt_03", new Vector3(80.0f, 0.1f, 8f), 270f, true, new Vector3(74.9f, 0.13f, 8f), new Vector3(2.2f, 0.25f, 1.6f)),
            new HousePlacement(Casa03Path, "Casa_EsteExt_04", new Vector3(79.5f, 0f, -9f), 270f, true, new Vector3(74.9f, 0.13f, -9f), new Vector3(2.2f, 0.25f, 1.5f)),
            new HousePlacement(Casa02Path, "Casa_EsteExt_05", new Vector3(79.5f, 0f, -26f), 270f, true, new Vector3(74.9f, 0.13f, -26f), new Vector3(2.2f, 0.25f, 1.5f)),
            new HousePlacement(BakerHousePath, "CasaPanadero_EsteExt_06", new Vector3(80.0f, 0.1f, -43f), 270f, true, new Vector3(74.9f, 0.13f, -43f), new Vector3(2.2f, 0.25f, 1.6f)),

            // Fila 11: Manzana Central (junto al edificio de correo)
            new HousePlacement(Casa01Path, "Casa_ManzanaCentro_01", new Vector3(-11.5f, 0f, -3.5f), 180f, true, new Vector3(-11.5f, 0.13f, -8.6f), new Vector3(1.5f, 0.25f, 3.0f))
        };

        int mailboxCounter = 1;
        foreach (var h in houseSpecs)
        {
            InstantiatePrefab(expHouses, h.PrefabPath, h.Name, h.Pos, h.RotY, Vector3.one);
            if (h.AddPath)
            {
                CreateBox(expEnv, "GardenPath_" + h.Name, h.PathPos, h.PathScale, matSidewalk);
            }
            // Añadir buzón residencial cada 2 casas
            if (mailboxCounter % 2 == 0)
            {
                Vector3 rightOffset = Quaternion.Euler(0f, h.RotY, 0f) * new Vector3(2.2f, 0f, 4.2f);
                Vector3 mbPos = new Vector3(h.Pos.x + rightOffset.x, 0.65f, h.Pos.z + rightOffset.z);
                CreateBox(expEnv, "Mailbox_" + h.Name, mbPos, new Vector3(0.45f, 0.85f, 0.42f), matDepotRed);
            }
            // Añadir barril decorativo junto a algunas Baker_house
            if (h.PrefabPath == BakerHousePath && mailboxCounter % 3 == 0)
            {
                Vector3 barrelOffset = Quaternion.Euler(0f, h.RotY, 0f) * new Vector3(-3.8f, 0f, 3.5f);
                InstantiatePrefab(expHouses, BarrelPath, "Barrel_" + h.Name,
                    new Vector3(h.Pos.x + barrelOffset.x, 0f, h.Pos.z + barrelOffset.z), h.RotY, Vector3.one);
            }
            mailboxCounter++;
        }

        // 4. Vegetación, luminarias, señales viales y vehículos estacionados (Expansion_Props)
        var expProps = CreateGroup(props, "Expansion_Props");
        var expTrees = CreateGroup(expProps, "Trees_And_Gardens");
        var expLights = CreateGroup(expProps, "StreetLights_And_Signs");
        var expCars = CreateGroup(expProps, "ParkedCars_Extended");

        string[] natureTrees = {
            "Assets/SimpleNaturePack/Prefabs/Tree_01.prefab",
            "Assets/SimpleNaturePack/Prefabs/Tree_02.prefab",
            "Assets/SimpleNaturePack/Prefabs/Tree_03.prefab",
            "Assets/SimpleNaturePack/Prefabs/Tree_04.prefab",
            "Assets/Toon Gas Station/Prefabs/Tree_6A.prefab",
            "Assets/Toon Gas Station/Prefabs/Tree_6B.prefab"
        };

        Vector3[] treePositions = {
            new Vector3(-67f, 0f, 64f), new Vector3(-52f, 0f, 64f), new Vector3(-36f, 0f, 64f),
            new Vector3(-20f, 0f, 64f), new Vector3(-4f, 0f, 64f), new Vector3(14f, 0f, 64f),
            new Vector3(31f, 0f, 64f), new Vector3(48f, 0f, 64f), new Vector3(65f, 0f, 64f),

            new Vector3(-66f, 0f, -64f), new Vector3(-49f, 0f, -64f), new Vector3(-32f, 0f, -64f),
            new Vector3(-15f, 0f, -64f), new Vector3(4f, 0f, -64f), new Vector3(24f, 0f, -64f),
            new Vector3(45f, 0f, -64f), new Vector3(64f, 0f, -64f),

            new Vector3(-82f, 0f, 50f), new Vector3(-82f, 0f, 34f), new Vector3(-82f, 0f, 16f),
            new Vector3(-82f, 0f, -2f), new Vector3(-82f, 0f, -19f), new Vector3(-82f, 0f, -35f),
            new Vector3(-82f, 0f, -51f),

            new Vector3(82f, 0f, 52f), new Vector3(82f, 0f, 35f), new Vector3(82f, 0f, 17f),
            new Vector3(82f, 0f, -1f), new Vector3(82f, 0f, -18f), new Vector3(82f, 0f, -34f),
            new Vector3(82f, 0f, -51f),

            // Jardines interiores entre filas traseras de casas
            new Vector3(-46f, 0f, 33.5f), new Vector3(-60f, 0f, 33.5f),
            new Vector3(-1f, 0f, 34.5f), new Vector3(16f, 0f, 34.5f), new Vector3(34f, 0f, 34.5f), new Vector3(49f, 0f, 34.5f),
            new Vector3(-45f, 0f, -16f), new Vector3(-45f, 0f, -33f),
            new Vector3(-10f, 0f, -34.5f), new Vector3(5f, 0f, -34.5f),
            new Vector3(46f, 0f, -39f), new Vector3(49f, 0f, -2f), new Vector3(49f, 0f, 15f),
            new Vector3(-5f, 0f, -5f)
        };

        for (int i = 0; i < treePositions.Length; i++)
        {
            string tp = natureTrees[i % natureTrees.Length];
            float scale = tp.Contains("Tree_6") ? 0.72f : 1.15f;
            InstantiatePrefab(expTrees, tp, "BarrioTree_" + (i + 1).ToString("D2"),
                treePositions[i], (i * 53f) % 360f, Vector3.one * scale);
        }

        // Arbustos y flores en esquinas de manzanas
        string[] bushes = {
            "Assets/SimpleNaturePack/Prefabs/Bush_01.prefab",
            "Assets/SimpleNaturePack/Prefabs/Bush_02.prefab",
            "Assets/SimpleNaturePack/Prefabs/Flowers_01.prefab"
        };
        Vector3[] bushPositions = {
            new Vector3(-61f, 0f, 45f), new Vector3(-32f, 0f, 45f), new Vector3(-61f, 0f, 23f), new Vector3(-32f, 0f, 23f),
            new Vector3(-18f, 0f, 45f), new Vector3(50f, 0f, 45f), new Vector3(60f, 0f, 30f), new Vector3(60f, 0f, -18f),
            new Vector3(-60f, 0f, 9f), new Vector3(-60f, 0f, -44f), new Vector3(17f, 0f, -44f), new Vector3(33f, 0f, -33f),
            new Vector3(60f, 0f, -44f), new Vector3(-16f, 0f, -8f)
        };
        for (int i = 0; i < bushPositions.Length; i++)
        {
            InstantiatePrefab(expTrees, bushes[i % bushes.Length], "GardenBush_" + (i + 1).ToString("D2"),
                bushPositions[i], (i * 47f) % 360f, Vector3.one * 1.35f);
        }

        // Luminarias (Streetlight_1C mirando hacia la calzada)
        string streetLightPrefab = "Assets/Toon Gas Station/Prefabs/Streetlight_1C.prefab";
        (Vector3 pos, float rot)[] lights = {
            (new Vector3(-58f, 0f, 57.5f), 90f), (new Vector3(-34f, 0f, 57.5f), 90f),
            (new Vector3(-6f, 0f, 57.5f), 90f),  (new Vector3(28f, 0f, 57.5f), 90f), (new Vector3(58f, 0f, 57.5f), 90f),

            (new Vector3(-58f, 0f, -57.5f), 270f), (new Vector3(-30f, 0f, -57.5f), 270f),
            (new Vector3(2f, 0f, -57.5f), 270f),   (new Vector3(32f, 0f, -57.5f), 270f), (new Vector3(58f, 0f, -57.5f), 270f),

            (new Vector3(-73.5f, 0f, 35f), 0f),  (new Vector3(-73.5f, 0f, 0f), 0f),  (new Vector3(-73.5f, 0f, -35f), 0f),
            (new Vector3(73.5f, 0f, 35f), 180f), (new Vector3(73.5f, 0f, 0f), 180f), (new Vector3(73.5f, 0f, -35f), 180f),

            (new Vector3(-46f, 0f, 21.4f), 90f), (new Vector3(-20.4f, 0f, 35f), 180f),
            (new Vector3(20.4f, 0f, -35f), 0f),  (new Vector3(46f, 0f, -20.6f), 90f)
        };
        for (int i = 0; i < lights.Length; i++)
        {
            InstantiatePrefab(expLights, streetLightPrefab, "StreetLight_Ext_" + (i + 1).ToString("D2"),
                lights[i].pos, lights[i].rot, Vector3.one * 0.82f);
        }

        // Señales de tránsito verticales en bordes interiores de esquina (sin obstruir paso peatonal)
        string[] signPrefabs = {
            "Assets/Toon Gas Station/Prefabs/Streetsign_2J.prefab",
            "Assets/Toon Gas Station/Prefabs/Streetsign_3D.prefab"
        };
        (Vector3 pos, float rot)[] signs = {
            (new Vector3(-31.2f, 0f, 45.8f), 0f),
            (new Vector3(-61.8f, 0f, 22.2f), 90f),
            (new Vector3(18.8f, 0f, -45.8f), 180f),
            (new Vector3(61.8f, 0f, -19.8f), 270f),
            (new Vector3(-61.8f, 0f, 45.8f), 45f),
            (new Vector3(61.8f, 0f, 45.8f), 135f)
        };
        for (int i = 0; i < signs.Length; i++)
        {
            InstantiatePrefab(expLights, signPrefabs[i % signPrefabs.Length], "StreetSign_" + (i + 1).ToString("D2"),
                signs[i].pos, signs[i].rot, Vector3.one);
        }

        // Vehículos estacionados junto al bordillo (sin bloquear carriles centrales)
        (string path, Vector3 pos, float rot)[] parked = {
            ("Assets/Simple Vehicle Pack/Prefabs/Car_1.prefab", new Vector3(-48f, 0.08f, 54.6f), 90f),
            ("Assets/Simple Vehicle Pack/Prefabs/Car_3.prefab", new Vector3(14f, 0.08f, 54.6f), 90f),
            ("Assets/Toon Gas Station/Prefabs/Car_14I.prefab", new Vector3(48f, 0.08f, 49.4f), 270f),
            ("Assets/Simple Vehicle Pack/Prefabs/Taxi.prefab", new Vector3(-46f, 0.08f, 18.6f), 90f),
            ("Assets/Simple Vehicle Pack/Prefabs/Car_2.prefab", new Vector3(-70.6f, 0.08f, 18f), 180f),
            ("Assets/Toon Gas Station/Prefabs/Car_6G.prefab", new Vector3(-70.6f, 0.08f, -20f), 180f),
            ("Assets/Simple Vehicle Pack/Prefabs/Police_car.prefab", new Vector3(-32f, 0.08f, -54.6f), 270f),
            ("Assets/Simple Vehicle Pack/Prefabs/Car_4.prefab", new Vector3(8f, 0.08f, -54.6f), 270f),
            ("Assets/Toon Gas Station/Prefabs/Car_18C.prefab", new Vector3(46f, 0.08f, -28.6f), 90f),
            ("Assets/Simple Vehicle Pack/Prefabs/Car_1.prefab", new Vector3(70.6f, 0.08f, 14f), 0f),
            ("Assets/Simple Vehicle Pack/Prefabs/Car_3.prefab", new Vector3(70.6f, 0.08f, -22f), 0f)
        };
        for (int i = 0; i < parked.Length; i++)
        {
            InstantiatePrefab(expCars, parked[i].path, "Auto_BarrioExt_" + (i + 1).ToString("D2"),
                parked[i].pos, parked[i].rot, Vector3.one);
        }

        // 5. Nuevos puntos de entrega frente a casas de los nuevos sectores (Gameplay/DeliveryPoints)
        if (deliveryPoints != null)
        {
            var expDeliveries = CreateGroup(deliveryPoints, "Expansion_DeliveryPoints");
            (string name, Vector3 pos)[] newDrops = {
                ("Entrega_06_NorteOeste", new Vector3(-44f, 0.25f, 57.6f)),
                ("Entrega_07_EdificioNorte", new Vector3(5f, 0.25f, 57.6f)),
                ("Entrega_08_NorteEste", new Vector3(56f, 0.25f, 57.6f)),
                ("Entrega_09_ManzanaNO", new Vector3(-55f, 0.25f, 21.4f)),
                ("Entrega_10_AvenidaOeste", new Vector3(-73.6f, 0.25f, 7f)),
                ("Entrega_11_ManzanaSO", new Vector3(-56.5f, 0.25f, -63.0f + 36f)), // (-56.5 -> acera X=-62.6, Z=-27)
                ("Entrega_12_SurOeste", new Vector3(-41f, 0.25f, -57.6f)),
                ("Entrega_13_EdificioSur", new Vector3(-6f, 0.25f, -57.6f)),
                ("Entrega_14_CalleEste", new Vector3(54f, 0.25f, -31.4f)),
                ("Entrega_15_AvenidaEste", new Vector3(73.6f, 0.25f, 8f))
            };
            // Ajuste exacto de Entrega_11 sobre la acera frente a Casa_ManzanaSO_04 (-56.5, 0, -27)
            newDrops[5] = ("Entrega_11_ManzanaSO", new Vector3(-62.5f, 0.25f, -27f));

            for (int i = 0; i < newDrops.Length; i++)
            {
                CreateDeliveryPoint(expDeliveries, newDrops[i].name, newDrops[i].pos, matYellow, matOrange, matWhite);
            }
        }

        // 6. Poblar todas las aceras y pasos peatonales del mapa unificadamente
        BuildBarrioPopulation.Build();

        // 7. Ajustar BarrioCamera para encuadrar la escena ampliada en vista panorámica inicial
        if (ui != null)
        {
            var cam = ui.Find("BarrioCamera");
            if (cam != null)
            {
                cam.position = new Vector3(0f, 108f, -125f);
                cam.rotation = Quaternion.Euler(42f, 0f, 0f);
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Ampliación de Barrio completada: 50 nuevas viviendas/edificios, red vial exterior, aceras, jardines, autos, peatones y 10 nuevos puntos de entrega.");
    }

    private static void UpgradePackMaterialsToUrp()
    {
        var urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null) return;

        string[] matsToUpgrade = {
            "Assets/SimpleNaturePack/Materials/SimpleNaturePack_Texture_01.mat",
            "Assets/SimpleNaturePack/Materials/SimpleNaturePack_BG.mat",
            "Assets/Simple Vehicle Pack/Materials/Cars_1.mat",
            "Assets/Simple Vehicle Pack/Materials/Cars_2.mat",
            "Assets/Simple Vehicle Pack/Materials/Bus_1.mat",
            "Assets/Simple Vehicle Pack/Materials/Bus_2.mat"
        };

        foreach (var path in matsToUpgrade)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null || mat.shader == null) continue;
            if (mat.shader.name == "Standard" || mat.shader.name.StartsWith("Mobile/"))
            {
                Texture mainTex = mat.mainTexture;
                Color color = mat.HasProperty("_Color") ? mat.color : Color.white;
                mat.shader = urpLit;
                if (mainTex != null) mat.SetTexture("_BaseMap", mainTex);
                mat.SetColor("_BaseColor", color);
                mat.SetFloat("_Smoothness", 0.12f);
                EditorUtility.SetDirty(mat);
            }
        }
        AssetDatabase.SaveAssets();
    }

    private static void FixCasaPrefabRoofs()
    {
        foreach (var path in new[] { Casa01Path, Casa02Path, Casa03Path })
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            if (root == null) continue;
            bool changed = false;
            var front = root.transform.Find("Roof_FrontSlope");
            if (front != null)
            {
                front.localRotation = Quaternion.Euler(21.5f, 0f, 0f);
                changed = true;
            }
            var back = root.transform.Find("Roof_BackSlope");
            if (back != null)
            {
                back.localRotation = Quaternion.Euler(-21.5f, 0f, 0f);
                changed = true;
            }
            if (changed)
                PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private struct HousePlacement
    {
        public string PrefabPath;
        public string Name;
        public Vector3 Pos;
        public float RotY;
        public bool AddPath;
        public Vector3 PathPos;
        public Vector3 PathScale;

        public HousePlacement(string prefabPath, string name, Vector3 pos, float rotY, bool addPath, Vector3 pathPos, Vector3 pathScale)
        {
            PrefabPath = prefabPath;
            Name = name;
            Pos = pos;
            RotY = rotY;
            AddPath = addPath;
            PathPos = pathPos;
            PathScale = pathScale;
        }
    }

    private static Material LoadMat(string path)
    {
        return AssetDatabase.LoadAssetAtPath<Material>(path);
    }

    private static void DestroyChildIfExists(Transform parent, string name)
    {
        var existing = parent.Find(name);
        if (existing != null)
            Object.DestroyImmediate(existing.gameObject);
    }

    private static Transform CreateGroup(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        return go.transform;
    }

    private static GameObject CreateBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        if (mat != null)
        {
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null) mr.sharedMaterial = mat;
        }
        return go;
    }

    private static void AddHorizontalDashes(Transform parent, float z, float xStart, float xEnd, Material mat)
    {
        for (float x = xStart; x <= xEnd; x += 8f)
        {
            var dash = CreateBox(parent, "LaneDash_H", new Vector3(x, 0.10f, z), new Vector3(3.2f, 0.04f, 0.16f), mat);
            var col = dash.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
        }
    }

    private static void AddVerticalDashes(Transform parent, float x, float zStart, float zEnd, Material mat)
    {
        for (float z = zStart; z <= zEnd; z += 8f)
        {
            var dash = CreateBox(parent, "LaneDash_V", new Vector3(x, 0.10f, z), new Vector3(0.16f, 0.04f, 3.2f), mat);
            var col = dash.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
        }
    }

    private static void AddCrosswalkAcrossX(Transform parent, float centerX, float z, Material mat)
    {
        for (float dx = -2.4f; dx <= 2.41f; dx += 1.2f)
        {
            var cw = CreateBox(parent, "Crosswalk_Ext", new Vector3(centerX + dx, 0.11f, z), new Vector3(0.65f, 0.04f, 2.2f), mat);
            var col = cw.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
        }
    }

    private static void AddCrosswalkAcrossZ(Transform parent, float x, float centerZ, Material mat)
    {
        for (float dz = -2.4f; dz <= 2.41f; dz += 1.2f)
        {
            var cw = CreateBox(parent, "Crosswalk_Ext", new Vector3(x, 0.11f, centerZ + dz), new Vector3(2.2f, 0.04f, 0.65f), mat);
            var col = cw.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
        }
    }

    private static GameObject InstantiatePrefab(Transform parent, string path, string name, Vector3 pos, float rotY, Vector3 scale)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
            throw new System.Exception("No se encontró el prefab: " + path);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.name = name;
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        go.transform.localScale = scale;
        return go;
    }

    private static void CreateDeliveryPoint(Transform parent, string name, Vector3 pos, Material matYellow, Material matOrange, Material matWhite)
    {
        var root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.position = pos;

        var trigger = CreateBox(root.transform, "DropOff_Trigger", pos, new Vector3(2.4f, 0.18f, 2.4f), matYellow);
        trigger.transform.localPosition = Vector3.zero;
        var triggerCol = trigger.GetComponent<BoxCollider>();
        if (triggerCol != null) triggerCol.isTrigger = true;

        var marker = CreateBox(root.transform, "PackageMarker", pos, new Vector3(0.72f, 0.72f, 0.72f), matOrange);
        marker.transform.localPosition = new Vector3(0f, 1.65f, 0f);
        var markerCol = marker.GetComponent<Collider>();
        if (markerCol != null) Object.DestroyImmediate(markerCol);

        var baseBar = CreateBox(root.transform, "Marker_Base", pos, new Vector3(1.05f, 0.12f, 0.12f), matWhite);
        baseBar.transform.localPosition = new Vector3(0f, 2.12f, 0f);
        var baseCol = baseBar.GetComponent<Collider>();
        if (baseCol != null) Object.DestroyImmediate(baseCol);
    }

    private static void AddCityPerson(Transform parent, string prefabPath, string name, Vector3 pos, float yaw, string walkState, Vector3[] route)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null) return;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.name = name;
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        var animator = go.GetComponentInChildren<Animator>();
        if (animator != null)
        {
            animator.applyRootMotion = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
        }

        var cityPeople = go.GetComponent<global::CityPeople.CityPeople>();
        if (cityPeople != null)
        {
            var settings = new SerializedObject(cityPeople);
            var autoplay = settings.FindProperty("AutoPlayAnimations");
            if (autoplay != null) autoplay.boolValue = false;
            settings.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.RecordPrefabInstancePropertyModifications(cityPeople);
        }

        if (!string.IsNullOrEmpty(walkState) && route != null && route.Length > 1)
        {
            var walker = go.AddComponent<CityPeopleSidewalkWalker>();
            walker.Configure(animator, walkState, route, 0.85f);
        }
    }
}
