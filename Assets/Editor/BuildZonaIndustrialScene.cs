using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BuildZonaIndustrialScene
{
    const string ScenePath = "Assets/Scenes/ZonaIndustrial.unity";
    const string PrefabFolder = "Assets/Prefabs/ZonaIndustrial";
    const string Industrial = "Assets/RPG_FPS_game_assets_industrial/";
    const string Warehouse = "Assets/WarehousePack/Prefabs/URP/";
    static Material ground, asphalt, concrete, yellow, white, dark, cyan, orange, blue;

    [MenuItem("Tools/Zona Industrial/Construir escena")]
    public static void Build()
    {
        if (!AssetDatabase.IsValidFolder(PrefabFolder)) AssetDatabase.CreateFolder("Assets/Prefabs", "ZonaIndustrial");
        ground = Mat("Barrio_Grass"); asphalt = Mat("Barrio_Asphalt"); concrete = Mat("Barrio_Sidewalk");
        yellow = Mat("Barrio_DeliveryYellow"); white = Mat("Barrio_WarmWhite"); dark = Mat("Barrio_Dark");
        cyan = Mat("Barrio_SkyBlue"); orange = Mat("Barrio_Orange"); blue = Mat("Barrio_DepotRed");
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var root = Group("ZonaIndustrial", null);
        var env = Group("Environment", root);
        var roads = Group("GroundAndRoads", env);
        var fences = Group("FencesAndSigns", env);
        var lighting = Group("LightingAndSky", env);
        var background = Group("BackgroundProps", env);
        var buildings = Group("Buildings", root);
        var depot = Group("CentralDepot", buildings);
        var assembly = Group("AssemblyWarehouse", buildings);
        var yard = Group("ContainerYard", buildings);
        var workshop = Group("Workshop", buildings);
        var offices = Group("Offices", buildings);
        var gameplay = Group("Gameplay", root);
        var spawn = Group("CourierSpawnZone", gameplay);
        var packageDepot = Group("PackageDepot", gameplay);
        var vehicleSpawn = Group("VehicleSpawn", gameplay);
        var deliveries = Group("DeliveryPoints", gameplay);
        var activePackages = Group("ActivePackages", gameplay);
        var npcs = Group("NPCs", root);
        var cameras = Group("Cameras", root);
        Group("UI", root);

        Cube("Terrain_160x130", roads, new Vector3(0,-.35f,0), new Vector3(160,.7f,130), ground);
        Cube("ServiceYard", roads, new Vector3(0,.015f,0), new Vector3(68,.05f,56), concrete);
        // Anillo de 8 m, con cruce central y dos conexiones este-oeste.
        Cube("Road_North_8m", roads, new Vector3(0,.06f,24), new Vector3(72,.10f,8), asphalt);
        Cube("Road_South_8m", roads, new Vector3(0,.06f,-24), new Vector3(72,.10f,8), asphalt);
        Cube("Road_West_8m", roads, new Vector3(-32,.06f,0), new Vector3(8,.10f,56), asphalt);
        Cube("Road_East_8m", roads, new Vector3(32,.06f,0), new Vector3(8,.10f,56), asphalt);
        Cube("Road_Cross_8m", roads, new Vector3(0,.06f,0), new Vector3(72,.10f,8), asphalt);
        Cube("Road_Depot_8m", roads, new Vector3(-27,.06f,-35), new Vector3(8,.10f,26), asphalt);
        Cube("Road_Offices_6m", roads, new Vector3(25,.06f,-35), new Vector3(6,.10f,26), asphalt);
        Cube("Road_WestYard_6m", roads, new Vector3(-45,.06f,0), new Vector3(30,.10f,6), asphalt);
        Cube("Road_EastWorkshop_6m", roads, new Vector3(46,.06f,0), new Vector3(28,.10f,6), asphalt);
        Cube("Road_NorthBays_6m", roads, new Vector3(0,.06f,34), new Vector3(6,.10f,22), asphalt);
        Cube("Road_SouthExit_6m", roads, new Vector3(51,.06f,-23), new Vector3(6,.10f,47), asphalt);
        // Aceras y líneas visuales fuera de los pasos principales.
        foreach (float x in new[]{-39f,-25f,25f,39f})
            Cube("PedestrianStrip_"+x, roads, new Vector3(x,.11f,0), new Vector3(2,.12f,48), concrete);
        for (int i=-2;i<=2;i++)
        {
            Cube("NorthLaneMark_"+i, roads, new Vector3(i*11,.12f,24), new Vector3(5,.015f,.18f), yellow, false);
            Cube("SouthLaneMark_"+i, roads, new Vector3(i*11,.12f,-24), new Vector3(5,.015f,.18f), yellow, false);
        }

        // Las naves se mantienen fuera del anillo; sus muelles miran hacia las vías.
        Place(Industrial+"Buildings/Industrial/Hangars/Hangar_v2/Hangar_v2.prefab", "DepotHangar", depot, new Vector3(-27,0,-51));
        Place(Industrial+"Buildings/Industrial/Hangars/Hangar_v3/Hangar_v3.prefab", "AssemblyHangar", assembly, new Vector3(0,0,48));
        Place(Industrial+"Buildings/Industrial/Hangars/Hangar_v4/Hangar_v4.prefab", "WorkshopHangar", workshop, new Vector3(54,0,12));
        Cube("DepotLoadingApron", depot, new Vector3(-27,.09f,-35), new Vector3(22,.16f,7), concrete);
        Cube("AssemblyLoadingApron", assembly, new Vector3(0,.09f,33), new Vector3(25,.16f,6), concrete);
        Cube("WorkshopLoadingApron", workshop, new Vector3(45,.09f,7), new Vector3(10,.16f,9), concrete);
        Cube("DepotYellowLine", depot, new Vector3(-27,.18f,-32), new Vector3(22,.02f,.25f), yellow, false);
        Place(Warehouse+"PackingTable.prefab", "PackingTable", depot, new Vector3(-39,0,-44));
        Place(Warehouse+"EuroPallet.prefab", "Pallet_01", depot, new Vector3(-42,0,-38));
        Place(Warehouse+"AssembledCardboardBox.prefab", "DecorativeBox", depot, new Vector3(-42,.25f,-38));
        Place(Warehouse+"PalletRack_StartBay.prefab", "AssemblyRack_01", assembly, new Vector3(-7,0,53));
        Place(Warehouse+"PalletRack_AddOnBay.prefab", "AssemblyRack_02", assembly, new Vector3(-4,0,53));
        Place(Warehouse+"HighBayLight.prefab", "HighBayLight", assembly, new Vector3(0,7,48));
        Place(Warehouse+"DockBumper.prefab", "DepotDockBumper", depot, new Vector3(-37,0,-39));
        // Contenedores laterales: pasillo de 6 m y otra salida al norte.
        string container = Industrial+"Containers/Cargo_container_v1/Cargo_container_v1_LD1close.prefab";
        Place(container,"Container_A1",yard,new Vector3(-57,1.5f,13));
        Place(container,"Container_A2",yard,new Vector3(-47,1.5f,13));
        Place(container,"Container_B1",yard,new Vector3(-57,1.5f,-13));
        Place(container,"Container_B2",yard,new Vector3(-47,1.5f,-13));
        Place(Industrial+"Other_props/Generators/Generator_v1/Generator_v1.prefab","WorkshopGenerator",workshop,new Vector3(59,0,4));
        Place("Assets/Simple Vehicle Pack/Prefabs/Taxi.prefab","Car_Parked_Exit",background,new Vector3(61,0,-34));
        AddWorker(npcs,"worker_Male_constructor_B","Worker_Office",new Vector3(39,.18f,-16),new Vector3(39,.18f,16),"locom_m_basicWalk_30f");
        AddWorker(npcs,"city/casual_Female_G","Worker_West",new Vector3(-39,.18f,-16),new Vector3(-39,.18f,16),"locom_f_basicWalk_30f");
        // Bloque administrativo y salida de mercancía.
        Cube("OfficeBlock", offices, new Vector3(18,3.1f,-48), new Vector3(15,6.2f,12), white);
        Cube("OfficeRoof", offices, new Vector3(18,6.35f,-48), new Vector3(16,.5f,13), dark);
        Cube("OfficeGlass", offices, new Vector3(18,3.6f,-41.9f), new Vector3(10,2.1f,.08f), cyan, false);
        Cube("ExitGate_Left", background, new Vector3(44,2,-45), new Vector3(1,4,1), dark);
        Cube("ExitGate_Right", background, new Vector3(58,2,-45), new Vector3(1,4,1), dark);
        Cube("ExitGate_Header", background, new Vector3(51,4.2f,-45), new Vector3(15,.7f,1), yellow);

        var fork = Place("Assets/FreeForkLift/Prefabs/Forklift.prefab","Forklift_Parked",background,new Vector3(-47,0,-34));
        if (fork != null)
        {
            foreach (var mb in fork.GetComponentsInChildren<MonoBehaviour>(true).OrderByDescending(x => x.GetType().Name == "NewCarUserControl" ? 3 : x.GetType().Name == "ForkController" ? 2 : 1)) UnityEngine.Object.DestroyImmediate(mb);
            foreach (var rb in fork.GetComponentsInChildren<Rigidbody>(true)) UnityEngine.Object.DestroyImmediate(rb);
            PrefabUtility.SaveAsPrefabAssetAndConnect(fork, PrefabFolder+"/Forklift_Parked.prefab", InteractionMode.AutomatedAction);
        }

        // Perímetro con accesos al sur, sin cerrar el retorno de las rutas.
        foreach (float z in new[]{-44f,-22f,0f,22f,44f})
        {
            Cube("FenceWest_"+z,fences,new Vector3(-75,1,z),new Vector3(.25f,2,20),dark);
            Cube("FenceEast_"+z,fences,new Vector3(75,1,z),new Vector3(.25f,2,20),dark);
        }
        Cube("FenceNorth",fences,new Vector3(0,1,60),new Vector3(150,2,.25f),dark);
        Cube("FenceSouthWest",fences,new Vector3(-44,1,-60),new Vector3(62,2,.25f),dark);
        Cube("FenceSouthEast",fences,new Vector3(40,1,-60),new Vector3(70,2,.25f),dark);

        var slotPositions = new[]{new Vector3(-35,.25f,-30),new Vector3(-32,.25f,-30),new Vector3(-29,.25f,-30),new Vector3(-26,.25f,-30)};
        var slots = new Transform[4];
        for (int i=0;i<4;i++)
        {
            slots[i]=Group("PlayerSpawn_"+(i+1).ToString("00"),spawn);
            slots[i].position=slotPositions[i]; slots[i].rotation=Quaternion.LookRotation(Vector3.forward);
            Cube("SpawnPad_"+(i+1),spawn,new Vector3(slotPositions[i].x,.14f,slotPositions[i].z),new Vector3(1.5f,.05f,1.5f), i%2==0?cyan:orange,false);
        }
        packageDepot.position=new Vector3(-38,0,-35);
        var packagePoint=Group("PackageSpawnPoint_01",packageDepot); packagePoint.position=new Vector3(-38,.25f,-35);
        var heavyPoint=Group("PackageSpawnPoint_Heavy",packageDepot); heavyPoint.position=new Vector3(-41,.25f,-35);
        vehicleSpawn.position=new Vector3(-47,0,-29);

        string[] names={"DEPÓSITO","PATIO CONTENEDORES","ENSAMBLAJE OESTE","ENSAMBLAJE ESTE","TALLER","OFICINAS","SALIDA MERCANCÍA"};
        Vector3[] positions={new Vector3(-20,.2f,-35),new Vector3(-45,.2f,6),new Vector3(-11,.2f,33),new Vector3(11,.2f,33),new Vector3(42,.2f,7),new Vector3(25,.2f,-39),new Vector3(51,.2f,-39)};
        for (int i=0;i<7;i++)
        {
            var p=Group("ZI_Entrega_"+(i+1).ToString("00"),deliveries); p.position=positions[i];
            var trigger=Group("DropOff_Trigger",p); trigger.localPosition=new Vector3(0,.65f,0);
            var box=trigger.gameObject.AddComponent<BoxCollider>(); box.isTrigger=true; box.size=new Vector3(4,1.3f,3);
            p.gameObject.AddComponent<DeliveryPoint>().Configure(101+i,box);
            Cube("DeliveryArea",p,positions[i]+new Vector3(0,-.03f,0),new Vector3(4,.05f,3),yellow,false);
            Cube("SignPost",p,positions[i]+new Vector3(0,1.65f,1.8f),new Vector3(.18f,3.3f,.18f),dark);
            Cube("SignBoard",p,positions[i]+new Vector3(0,3.25f,1.8f),new Vector3(4.4f,1.1f,.18f),dark,false);
            Label((101+i)+"  MUELLE "+(i+1).ToString("00")+"  "+names[i],p,positions[i]+new Vector3(0,3.18f,1.68f),.13f,white.color);
        }
        Label("DEPÓSITO",depot,new Vector3(-27,5.5f,-38),.32f,yellow.color);
        Label("ZONA INDUSTRIAL",fences,new Vector3(0,6,0),.5f,white.color);
        Label("MUELLES 03 / 04  ↑",fences,new Vector3(0,3,17),.22f,yellow.color);
        Label("PATIO 02  ←",fences,new Vector3(-31,3,8),.22f,yellow.color);
        Label("TALLER 05  →",fences,new Vector3(31,3,8),.22f,yellow.color);

        var camGo=new GameObject("IndustrialCamera"); camGo.transform.SetParent(cameras); camGo.tag="MainCamera";
        camGo.transform.position=new Vector3(-32,4,-23); camGo.AddComponent<Camera>(); camGo.AddComponent<AudioListener>();
        var cam=camGo.AddComponent<CourierThirdPersonCamera>();
        var spawnComp=spawn.gameObject.AddComponent<PlayableCharacterSpawnZone>();
        string[] couriers={"Luna","Mateo","Sara","Bruno"};
        var prefabs=couriers.Select(n=>AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/Prefabs/Courier_"+n+".prefab")).ToArray();
        if (prefabs.Any(x=>x==null)) throw new Exception("Falta un prefab de repartidor.");
        spawnComp.ConfigureReferences(prefabs,slots,cam);
        var manager=gameplay.gameObject.AddComponent<DeliveryOrderManager>();
        var light=AssetDatabase.LoadAssetAtPath<GameObject>(Warehouse+"ShippedParcel.prefab");
        var heavy=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game Assets/Aegis77/Cardboard Boxes/Prefabs/Box 5.prefab");
        manager.Configure(packagePoint,heavyPoint,activePackages,light,heavy);
        var sun=new GameObject("Sun_Directional"); sun.transform.SetParent(lighting);
        sun.transform.rotation=Quaternion.Euler(45,-35,0); var lightComp=sun.AddComponent<Light>();
        lightComp.type=LightType.Directional; lightComp.intensity=1.25f; lightComp.color=new Color(1,.94f,.82f);
        RenderSettings.ambientLight=new Color(.55f,.63f,.7f);
        RenderSettings.skybox=AssetDatabase.LoadAssetAtPath<Material>("Assets/Synty/SimpleSky/Materials/SimpleSky.mat");
        ConvertSceneMaterials(root);
        PolishZonaIndustrialScene.Apply(root);
        IndustrializeZonaIndustrialScene.Apply(root);
        AddZonaIndustrialSky.Apply(root);
        EditorSceneManager.SaveScene(scene,ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("ZonaIndustrial creada: 7 muelles, 4 spawns, gestor de pedidos y cámara.");
    }

    static Material Mat(string name) => AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/"+name+".mat");
    static Transform Group(string name, Transform parent) { var go=new GameObject(name); if(parent!=null)go.transform.SetParent(parent,false); return go.transform; }
    static GameObject Cube(string name, Transform parent, Vector3 position, Vector3 size, Material material, bool solid=true)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube); go.name=name; go.transform.SetParent(parent);
        go.transform.position=position; go.transform.localScale=size;
        if(material!=null)go.GetComponent<Renderer>().sharedMaterial=material;
        if(!solid)UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }
    static GameObject Place(string path,string name,Transform parent,Vector3 position)
    {
        var source=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if(source==null){Debug.LogWarning("Prefab no encontrado: "+path);return null;}
        var go=(GameObject)PrefabUtility.InstantiatePrefab(source); go.name=name; go.transform.SetParent(parent);
        go.transform.position=position; return go;
    }
    static void Label(string text,Transform parent,Vector3 position,float size,Color color)
    {
        var go=new GameObject("Sign_"+text);go.transform.SetParent(parent);go.transform.position=position;
        go.transform.rotation=Quaternion.Euler(0,180,0);
        var label=go.AddComponent<TextMesh>();label.text=text;label.anchor=TextAnchor.MiddleCenter;
        label.alignment=TextAlignment.Center;label.fontSize=80;label.characterSize=size/8f;label.color=color;
    }

    static void ConvertSceneMaterials(Transform root)
    {
        const string folder = "Assets/Materials/ZonaIndustrial";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Materials", "ZonaIndustrial");
        var urp=Shader.Find("Universal Render Pipeline/Lit");
        if(urp==null)throw new Exception("No se encontró el shader URP/Lit.");
        foreach(var renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            if(renderer.GetComponent<TextMesh>()!=null || renderer is LineRenderer)continue;
            var source=renderer.sharedMaterials;
            bool changed=false;
            for(int i=0;i<source.Length;i++)
            {
                var old=source[i];
                if(old==null || (old.shader!=null && old.shader.name.StartsWith("Universal Render Pipeline/")))continue;
                string guid=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(old));
                string path=folder+"/URP_"+(string.IsNullOrEmpty(guid)?old.name:guid)+".mat";
                var replacement=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(replacement==null)
                {
                    replacement=new Material(urp); replacement.name="URP_"+old.name;
                    Texture texture=old.mainTexture;
                    Color tint=old.HasProperty("_Color")?old.color:Color.white;
                    replacement.SetColor("_BaseColor",tint);
                    if(texture!=null)replacement.SetTexture("_BaseMap",texture);
                    replacement.SetFloat("_Smoothness",.12f);
                    AssetDatabase.CreateAsset(replacement,path);
                }
                source[i]=replacement;changed=true;
            }
            if(changed)renderer.sharedMaterials=source;
        }
    }
    static void AddWorker(Transform parent,string relativePath,string name,Vector3 start,Vector3 end,string walkState)
    {
        var go=Place("Assets/DenysAlmaral/CityPeople/Prefabs/"+relativePath+".prefab",name,parent,start);
        if(go==null)return;
        var animator=go.GetComponentInChildren<Animator>();
        if(animator!=null)animator.applyRootMotion=false;
        var person=go.GetComponent<global::CityPeople.CityPeople>();
        if(person!=null)
        {
            var so=new SerializedObject(person);var prop=so.FindProperty("AutoPlayAnimations");
            if(prop!=null){prop.boolValue=false;so.ApplyModifiedPropertiesWithoutUndo();}
        }
        go.AddComponent<CityPeopleSidewalkWalker>().Configure(animator,walkState,new[]{start,end},.85f);
    }
}
