using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Acabado industrial sin cambiar el área ni los puntos de juego.</summary>
public static class IndustrializeZonaIndustrialScene
{
    const string ScenePath = "Assets/Scenes/ZonaIndustrial.unity";
    const string Materials = "Assets/Materials/ZonaIndustrial";
    const string Industrial = "Assets/RPG_FPS_game_assets_industrial/";
    const string Warehouse = "Assets/WarehousePack/Prefabs/URP/";

    [MenuItem("Tools/Zona Industrial/Aplicar estética industrial")]
    public static void ApplyToScene()
    {
        var scene = EditorSceneManager.GetActiveScene().path == ScenePath
            ? EditorSceneManager.GetActiveScene()
            : EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var root = GameObject.Find("ZonaIndustrial");
        if (root == null) throw new Exception("No existe la raíz ZonaIndustrial.");
        Apply(root.transform);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Acabado industrial aplicado sin ampliar ZonaIndustrial.");
    }

    public static void Apply(Transform root)
    {
        if (!AssetDatabase.IsValidFolder(Materials)) AssetDatabase.CreateFolder("Assets/Materials","ZonaIndustrial");
        var aggregateTexture = NoiseTexture("ZI_AggregateNoise",.72f);
        var pavementTexture = NoiseTexture("ZI_PavementNoise",.78f);
        var ground = Surface("ZI_IndustrialGround",aggregateTexture,new Color(.68f,.72f,.70f),new Vector2(18,15));
        var apron = Surface("ZI_IndustrialConcrete",pavementTexture,new Color(.85f,.87f,.84f),new Vector2(10,8));
        var road = Surface("ZI_IndustrialAsphalt",aggregateTexture,new Color(.50f,.54f,.55f),new Vector2(5,2));
        var steel = Solid("ZI_SteelDark",new Color(.12f,.17f,.19f));
        var galvanized = Solid("ZI_Galvanized",new Color(.49f,.54f,.54f));
        var caution = Solid("ZI_SafetyYellow",new Color(1f,.61f,.06f));
        var glass = Solid("ZI_OfficeGlass",new Color(.07f,.20f,.25f));
        var concrete = Solid("ZI_OfficeConcrete",new Color(.47f,.50f,.49f));

        var roads = Require(root,"Environment/GroundAndRoads");
        var backdrop = Require(root,"Environment/BackgroundProps");
        var office = Require(root,"Buildings/Offices");
        var depot = Require(root,"Buildings/CentralDepot");
        var assembly = Require(root,"Buildings/AssemblyWarehouse");
        var workshop = Require(root,"Buildings/Workshop");
        var containerYard = Require(root,"Buildings/ContainerYard");
        SetMaterial(roads.Find("Terrain_160x130"),ground);
        SetMaterial(roads.Find("ServiceYard"),apron);
        foreach(Transform child in roads)
            if(child.name.StartsWith("Road_")) SetMaterial(child,road);
        SetMaterial(office.Find("OfficeBlock"),concrete);
        SetMaterial(office.Find("OfficeGlass"),glass);

        var details = ResetGroup(backdrop,"IndustrialPass");
        var officeDetails = ResetGroup(office,"IndustrialPass");
        var depotDetails = ResetGroup(depot,"IndustrialPass");
        var assemblyDetails = ResetGroup(assembly,"IndustrialPass");
        var workshopDetails = ResetGroup(workshop,"IndustrialPass");
        var yardDetails = ResetGroup(containerYard,"IndustrialPass");

        // Silos y tuberías en la franja norte que ya está dentro del cercado.
        PlaceIndustrial(Industrial+"Oil_tanks/Oil_tank_v1/Oil_tank_v1.prefab","NorthTank_01",details,new Vector3(-28,3.22f,45));
        PlaceIndustrial(Industrial+"Oil_tanks/Oil_tank_v1/Oil_tank_v1.prefab","NorthTank_02",details,new Vector3(28,3.22f,45));
        for(int i=0;i<3;i++)
            PlaceIndustrial(Industrial+"Oil_tanks/Oil_tank_v2/Oil_tank_v2.prefab","ProcessTank_"+(i+1),details,new Vector3(64+i*3,2.6f,36));
        foreach(float x in new[]{-28f,28f})
        {
            Cube("TankFoundation",details,new Vector3(x,.22f,45),new Vector3(12,.44f,12),concrete);
            Cube("TankGuard_N",details,new Vector3(x,.55f,51),new Vector3(12,.7f,.25f),galvanized);
            Cube("TankGuard_S",details,new Vector3(x,.55f,39),new Vector3(12,.7f,.25f),galvanized);
        }
        // La grúa se eleva sobre la plaza; los soportes quedan entre bahías y vía perimetral.
        Gantry(details,new Vector3(0,0,13),steel,caution,galvanized);

        // Depósito: puertas seccionales, protecciones y un dosel de metal.
        for(int i=0;i<3;i++)
        {
            float x=-34+i*7;
            Cube("DepotDoorFrame",depotDetails,new Vector3(x,2.1f,-39.0f),new Vector3(4.5f,4.2f,.27f),steel,false);
            Cube("DepotDoor",depotDetails,new Vector3(x,2.05f,-38.82f),new Vector3(3.65f,3.65f,.11f),galvanized,false);
            for(int line=1;line<=5;line++)
                Cube("DepotDoorRib",depotDetails,new Vector3(x,.48f+line*.52f,-38.75f),new Vector3(3.65f,.055f,.13f),steel,false);
            Cube("DockThreshold",depotDetails,new Vector3(x,.18f,-37.7f),new Vector3(4.5f,.3f,1.45f),steel);
            foreach(float side in new[]{-2.2f,2.2f})
                Cube("DockBollard",depotDetails,new Vector3(x+side,.7f,-37.15f),new Vector3(.3f,1.4f,.3f),caution);
        }
        Cube("DepotCanopy",depotDetails,new Vector3(-27,5.5f,-39.2f),new Vector3(24,.28f,2.3f),steel,false);
        for(int i=0;i<5;i++)
            Cube("DepotCanopyLight",depotDetails,new Vector3(-37+i*5,5.29f,-38.3f),new Vector3(1.3f,.06f,.45f),caution,false);
        PlaceWarehouse(Warehouse+"PalletRack_StartBay.prefab","DepotRack_West",depotDetails,new Vector3(-47,0,-47));
        PlaceWarehouse(Warehouse+"HandPalletJack.prefab","PalletJack_Parked",depotDetails,new Vector3(-45,0,-35));

        // Nave de ensamblaje: muelles simétricos y señalética de gran escala.
        foreach(float x in new[]{-11f,11f})
        {
            Cube("AssemblyDockPlatform",assemblyDetails,new Vector3(x,.26f,37),new Vector3(7,.5f,3),steel);
            Cube("AssemblyDockEdge",assemblyDetails,new Vector3(x,.55f,35.45f),new Vector3(7,.16f,.22f),caution,false);
            Cube("AssemblyDoor",assemblyDetails,new Vector3(x,2.3f,39),new Vector3(5,4,.18f),galvanized,false);
            for(int i=1;i<6;i++) Cube("AssemblyDoorRib",assemblyDetails,new Vector3(x,.5f+i*.57f,38.89f),new Vector3(5,.06f,.19f),steel,false);
        }
        Cube("AssemblyLintel",assemblyDetails,new Vector3(0,5.9f,39),new Vector3(28,.55f,.35f),steel,false);

        // Patio de contenedores: pilas y cercas técnicas, dejando el pasillo de 6 m.
        Duplicate(containerYard.Find("Container_A1"),"StackedContainer_A1",yardDetails,new Vector3(-57,4.5f,13));
        Duplicate(containerYard.Find("Container_B2"),"StackedContainer_B2",yardDetails,new Vector3(-47,4.5f,-13));
        PlaceIndustrial(Industrial+"Other_props/Palets/Bags_on_pallet_v1/Bags_on_pallet_v1_1.prefab","PalletBags_North",yardDetails,new Vector3(-65,0,18));
        PlaceIndustrial(Industrial+"Other_props/Electric_box/Electric_box_v1/Electric_box_v1.prefab","YardPowerBox",yardDetails,new Vector3(-65,0,-17));

        // Taller: tuberías y depósitos se agrupan detrás del muelle.
        PlaceIndustrial(Industrial+"Other_props/Pipes/Industrial_pipes/Industrial_pipe_v1/Industrial_pipe_v1.prefab","PipeAssembly",workshopDetails,new Vector3(67,5.65f,22));
        PlaceIndustrial(Industrial+"Other_props/Electric_box/Electric_box_v2/Electric_box_v2.prefab","WorkshopPowerBox",workshopDetails,new Vector3(63,0,-7));
        for(int i=0;i<3;i++)
            Cube("WorkshopVent",workshopDetails,new Vector3(63+i*2,6.2f,14),new Vector3(1.2f,1.4f,1.2f),galvanized);

        // Oficina administrativa: fachada segmentada, marcos y equipos de cubierta.
        Cube("OfficeParapetFront",officeDetails,new Vector3(18,6.65f,-41.8f),new Vector3(16,.7f,.35f),steel,false);
        Cube("OfficeParapetBack",officeDetails,new Vector3(18,6.65f,-54.2f),new Vector3(16,.7f,.35f),steel,false);
        for(int i=0;i<6;i++)
            Cube("FacadeMullion",officeDetails,new Vector3(12.5f+i*2.2f,3.6f,-41.72f),new Vector3(.15f,2.4f,.12f),steel,false);
        for(int i=0;i<3;i++)
            Cube("OfficeRoofUnit",officeDetails,new Vector3(13+i*4,7.1f,-49),new Vector3(2,1.1f,2),galvanized);
        Cube("OfficeFoundation",officeDetails,new Vector3(18,.25f,-48),new Vector3(17,.5f,13),steel);
    }

    static Transform Require(Transform root,string path) => root.Find(path) ?? throw new Exception("Falta "+path);
    static Transform ResetGroup(Transform parent,string name)
    {
        var old=parent.Find(name);if(old!=null)UnityEngine.Object.DestroyImmediate(old.gameObject);
        var go=new GameObject(name);go.transform.SetParent(parent,false);return go.transform;
    }
    static Material Surface(string name,Texture2D texture,Color tint,Vector2 tiling)
    {
        var mat=Solid(name,tint);
        if(texture!=null){mat.SetTexture("_BaseMap",texture);mat.SetTextureScale("_BaseMap",tiling);}
        EditorUtility.SetDirty(mat);return mat;
    }
    static Texture2D NoiseTexture(string name,float baseTone)
    {
        string path=Materials+"/"+name+".asset";
        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(texture!=null)return texture;
        const int size=128;
        texture=new Texture2D(size,size,TextureFormat.RGB24,true);
        texture.name=name;texture.wrapMode=TextureWrapMode.Repeat;texture.filterMode=FilterMode.Bilinear;
        var pixels=new Color[size*size];
        for(int y=0;y<size;y++)for(int x=0;x<size;x++)
        {
            float broad=Mathf.PerlinNoise(x*.07f,y*.07f)-.5f;
            float grain=Mathf.PerlinNoise(x*.43f+37,y*.43f+11)-.5f;
            float value=Mathf.Clamp01(baseTone+broad*.10f+grain*.075f);
            pixels[y*size+x]=new Color(value,value,value);
        }
        texture.SetPixels(pixels);texture.Apply(true,false);AssetDatabase.CreateAsset(texture,path);
        return texture;
    }
    static Material Solid(string name,Color color)
    {
        var path=Materials+"/"+name+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(mat==null){var shader=Shader.Find("Universal Render Pipeline/Lit");if(shader==null)throw new Exception("Falta URP/Lit");mat=new Material(shader);mat.name=name;AssetDatabase.CreateAsset(mat,path);}
        mat.SetColor("_BaseColor",color);mat.SetFloat("_Smoothness",.18f);EditorUtility.SetDirty(mat);return mat;
    }
    static void SetMaterial(Transform target,Material mat)
    { if(target!=null){var r=target.GetComponent<Renderer>();if(r!=null)r.sharedMaterial=mat;} }
    static GameObject Cube(string name,Transform parent,Vector3 position,Vector3 size,Material mat,bool collider=true)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent);go.transform.position=position;go.transform.localScale=size;
        go.GetComponent<Renderer>().sharedMaterial=mat;if(!collider)UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());return go;
    }
    static GameObject PlaceWarehouse(string path,string name,Transform parent,Vector3 pos)
    {var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(asset==null){Debug.LogWarning("Falta "+path);return null;}var go=(GameObject)PrefabUtility.InstantiatePrefab(asset);go.name=name;go.transform.SetParent(parent);go.transform.position=pos;return go;}
    static GameObject PlaceIndustrial(string path,string name,Transform parent,Vector3 pos)
    {var go=PlaceWarehouse(path,name,parent,pos);if(go!=null)ConvertMaterials(go);return go;}
    static void Duplicate(Transform source,string name,Transform parent,Vector3 pos)
    {if(source==null)return;var go=UnityEngine.Object.Instantiate(source.gameObject,parent);go.name=name;go.transform.position=pos;}
    static void ConvertMaterials(GameObject go)
    {
        var shader=Shader.Find("Universal Render Pipeline/Lit");
        foreach(var renderer in go.GetComponentsInChildren<Renderer>(true))
        {
            var mats=renderer.sharedMaterials;bool changed=false;
            for(int i=0;i<mats.Length;i++)
            {
                var old=mats[i];if(old==null || (old.shader!=null && old.shader.name.StartsWith("Universal Render Pipeline/")))continue;
                var guid=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(old));
                var path=Materials+"/URP_"+(string.IsNullOrEmpty(guid)?old.name:guid)+".mat";
                var next=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(next==null)
                {
                    next=new Material(shader);next.name="URP_"+old.name;
                    if(old.mainTexture!=null)next.SetTexture("_BaseMap",old.mainTexture);
                    next.SetColor("_BaseColor",old.HasProperty("_Color")?old.color:Color.white);
                    next.SetFloat("_Smoothness",.12f);AssetDatabase.CreateAsset(next,path);
                }
                mats[i]=next;changed=true;
            }
            if(changed)renderer.sharedMaterials=mats;
        }
    }
    static void Gantry(Transform parent,Vector3 center,Material steel,Material caution,Material galvanized)
    {
        foreach(float side in new[]{-26f,26f})
        {
            Cube("GantryColumn",parent,center+new Vector3(side,4.3f,0),new Vector3(.65f,8.6f,.65f),steel);
            Cube("GantryFoot",parent,center+new Vector3(side,.25f,0),new Vector3(1.5f,.5f,1.5f),caution);
            for(int i=0;i<4;i++)
            {
                var brace=Cube("GantryBrace",parent,center+new Vector3(side,1.5f+i*1.7f,.05f),new Vector3(.18f,2.5f,.18f),galvanized,false);
                brace.transform.rotation=Quaternion.Euler(0,0,i%2==0?30:-30);
            }
        }
        Cube("GantryMainBeam",parent,center+new Vector3(0,8.6f,0),new Vector3(53,1,.75f),caution,false);
        Cube("GantryRail",parent,center+new Vector3(0,9.22f,0),new Vector3(53,.22f,.4f),steel,false);
        for(int i=-4;i<=4;i++)
            Cube("GantryGirder",parent,center+new Vector3(i*6,8.6f,.55f),new Vector3(.28f,1.2f,.2f),steel,false);
        Cube("GantryTrolley",parent,center+new Vector3(0,8.05f,0),new Vector3(3,1.2f,1.5f),steel,false);
        Cube("GantryCable",parent,center+new Vector3(0,6.35f,0),new Vector3(.07f,2.4f,.07f),galvanized,false);
        Cube("GantryHook",parent,center+new Vector3(0,5.05f,0),new Vector3(.6f,.35f,.6f),caution,false);
    }
}
