using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Detalle visual repetible dentro del perímetro de ZonaIndustrial.</summary>
public static class PolishZonaIndustrialScene
{
    const string ScenePath = "Assets/Scenes/ZonaIndustrial.unity";
    const string MaterialFolder = "Assets/Materials/ZonaIndustrial";
    const string Warehouse = "Assets/WarehousePack/Prefabs/URP/";

    [MenuItem("Tools/Zona Industrial/Mejorar escena existente")]
    public static void ApplyToScene()
    {
        var scene = EditorSceneManager.GetActiveScene().path == ScenePath
            ? EditorSceneManager.GetActiveScene()
            : EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var root = GameObject.Find("ZonaIndustrial");
        if (root == null) throw new Exception("Falta la raíz ZonaIndustrial.");
        Apply(root.transform);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("ZonaIndustrial mejorada dentro de su perímetro original.");
    }

    public static void Apply(Transform root)
    {
        if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder("Assets/Materials", "ZonaIndustrial");
        var terrain = Mat("ZI_Terrain", new Color(.38f,.43f,.40f));
        var concrete = Mat("ZI_Concrete", new Color(.48f,.52f,.52f));
        var dark = Mat("ZI_Steel", new Color(.10f,.18f,.21f));
        var light = Mat("ZI_MarkingWhite", new Color(.89f,.90f,.78f));
        var yellow = Mat("ZI_MarkingYellow", new Color(1f,.71f,.12f));
        var blue = Mat("ZI_CargoBlue", new Color(.09f,.42f,.57f));
        var red = Mat("ZI_HazardRed", new Color(.68f,.19f,.13f));

        var roads = Find(root,"Environment/GroundAndRoads");
        var signs = Find(root,"Environment/FencesAndSigns");
        var background = Find(root,"Environment/BackgroundProps");
        if (roads == null || signs == null || background == null) throw new Exception("Faltan grupos del escenario.");
        var terrainObject = roads.Find("Terrain_160x130");
        var yard = roads.Find("ServiceYard");
        if (terrainObject != null) terrainObject.GetComponent<Renderer>().sharedMaterial = terrain;
        if (yard != null) yard.GetComponent<Renderer>().sharedMaterial = concrete;

        var old = roads.Find("DetailPass");
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        old = signs.Find("DetailPass");
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        old = background.Find("DetailPass");
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        var paint = Group("DetailPass",roads);
        var wayfinding = Group("DetailPass",signs);
        var props = Group("DetailPass",background);

        // Plaza de maniobra: cuatro áreas de preparación que dejan libre el cruce central.
        foreach (float x in new[]{-15f,15f})
        foreach (float z in new[]{-13f,13f})
        {
            Cube("StagingBay",paint,new Vector3(x,.117f,z),new Vector3(11,.012f,9),dark,false);
            Cube("BayStripe_Left",paint,new Vector3(x-5.45f,.128f,z),new Vector3(.16f,.012f,9),yellow,false);
            Cube("BayStripe_Right",paint,new Vector3(x+5.45f,.128f,z),new Vector3(.16f,.012f,9),yellow,false);
            Cube("BayStripe_Back",paint,new Vector3(x,.128f,z+4.4f),new Vector3(11,.012f,.16f),yellow,false);
            RoadText((z>0?"N":"S")+(x>0?"-02":"-01"),paint,new Vector3(x,.15f,z-2.4f),.45f,light.color);
        }
        // Flechas y rayado de cruces; son marcas de suelo sin colisión.
        for (int i=-2;i<=2;i++)
        {
            Cube("NorthCenterLine_"+i,paint,new Vector3(i*10,.121f,24),new Vector3(4,.015f,.15f),light,false);
            Cube("SouthCenterLine_"+i,paint,new Vector3(i*10,.121f,-24),new Vector3(4,.015f,.15f),light,false);
            Cube("CenterConnector_"+i,paint,new Vector3(i*10,.121f,0),new Vector3(4,.015f,.15f),light,false);
        }
        foreach (float x in new[]{-32f,32f})
        foreach (float z in new[]{-24f,0f,24f})
        {
            for(int i=0;i<5;i++)
                Cube("Crosswalk",paint,new Vector3(x-2.2f+i*1.1f,.128f,z+4.5f),new Vector3(.48f,.012f,1.7f),light,false);
        }
        Arrow(paint,new Vector3(-18,.14f,24),-1,yellow);
        Arrow(paint,new Vector3(18,.14f,-24),1,yellow);
        Arrow(paint,new Vector3(-15,.14f,0),1,yellow);
        Arrow(paint,new Vector3(15,.14f,0),-1,yellow);
        for(int i=0;i<8;i++)
        {
            Cube("Depot_HazardStripe",paint,new Vector3(-42+i*1.3f,.14f,-31.5f),new Vector3(.5f,.01f,1.5f),yellow,false).transform.rotation=Quaternion.Euler(0,35,0);
            Cube("Assembly_HazardStripe",paint,new Vector3(-5+i*1.4f,.14f,30),new Vector3(.5f,.01f,1.5f),yellow,false).transform.rotation=Quaternion.Euler(0,35,0);
        }

        // Utilería concentrada en las bahías, con el eje del anillo y el cruce despejados.
        string pallet = Warehouse+"EuroPallet.prefab";
        string parcel = Warehouse+"ShippedParcel.prefab";
        string tote = Warehouse+"StackingTote.prefab";
        string rack = Warehouse+"PalletRack_StartBay.prefab";
        foreach (var item in new[]{
            new Vector3(-17,0,14),new Vector3(13,0,14),
            new Vector3(-17,0,-13),new Vector3(13,0,-13)})
        {
            var p=Place(pallet,"StagingPallet",props,item);
            if(p!=null) Place(parcel,"DecorativeParcel",props,item+new Vector3(0,.35f,0));
        }
        Place(tote,"Tote_North",props,new Vector3(-12,0,13));
        Place(tote,"Tote_South",props,new Vector3(18,0,-13));
        Place(rack,"Rack_WestYard",props,new Vector3(-63,0,7));
        Place(rack,"Rack_EastWorkshop",props,new Vector3(63,0,12));

        // Hitos, bolardos y farolas marcan sectores sin invadir los triggers.
        SectorSign(wayfinding,"01  DEPÓSITO",new Vector3(-22,0,-29),dark,yellow);
        SectorSign(wayfinding,"02  CONTENEDORES",new Vector3(-43,0,17),dark,blue);
        SectorSign(wayfinding,"03-04  ENSAMBLAJE",new Vector3(-6,0,29),dark,yellow);
        SectorSign(wayfinding,"05  TALLER",new Vector3(44,0,17),dark,red);
        SectorSign(wayfinding,"06  OFICINAS",new Vector3(16,0,-37),dark,blue);
        SectorSign(wayfinding,"07  SALIDA",new Vector3(58,0,-31),dark,yellow);
        foreach(var pos in new[]{new Vector3(-44,0,-21),new Vector3(-44,0,21),new Vector3(44,0,-21),new Vector3(44,0,21),new Vector3(-8,0,-33),new Vector3(8,0,33)})
            Lamp(props,pos,dark,yellow);
        foreach(float x in new[]{-50f,-47f,47f,50f})
            Cube("SafetyBollard",props,new Vector3(x,.5f,-30),new Vector3(.4f,1,.4f),yellow);

        // Contenedores numerados y edificio administrativo más fácil de reconocer.
        foreach (var pair in new[]{new{n="A1",p=new Vector3(-57,3.2f,13)},new{n="A2",p=new Vector3(-47,3.2f,13)},new{n="B1",p=new Vector3(-57,3.2f,-13)},new{n="B2",p=new Vector3(-47,3.2f,-13)}})
            SignText(pair.n,wayfinding,pair.p,.38f,light.color,0);
        var office=Find(root,"Buildings/Offices");
        if(office!=null)
        {
            var oldOffice=office.Find("DetailPass");if(oldOffice!=null)UnityEngine.Object.DestroyImmediate(oldOffice.gameObject);
            var detail=Group("DetailPass",office);
            Cube("OfficeBlueBand",detail,new Vector3(18,5.1f,-41.83f),new Vector3(14,.55f,.1f),blue,false);
            Cube("OfficeEntrance",detail,new Vector3(18,1.15f,-41.78f),new Vector3(2.4f,2.3f,.12f),dark,false);
            SignText("OFICINAS",detail,new Vector3(18,5.45f,-41.7f),.3f,light.color,180);
        }
    }

    static Transform Find(Transform root,string path) => root.Find(path);
    static Transform Group(string name,Transform parent) { var o=new GameObject(name);o.transform.SetParent(parent,false);return o.transform; }
    static Material Mat(string name,Color color)
    {
        string path=MaterialFolder+"/"+name+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(mat==null)
        {
            var shader=Shader.Find("Universal Render Pipeline/Lit");
            if(shader==null)throw new Exception("Falta URP/Lit.");
            mat=new Material(shader);mat.name=name;AssetDatabase.CreateAsset(mat,path);
        }
        mat.SetColor("_BaseColor",color);mat.SetFloat("_Smoothness",.15f);
        EditorUtility.SetDirty(mat);return mat;
    }
    static GameObject Cube(string name,Transform parent,Vector3 pos,Vector3 size,Material mat,bool solid=true)
    {
        var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=name;o.transform.SetParent(parent);o.transform.position=pos;o.transform.localScale=size;
        o.GetComponent<Renderer>().sharedMaterial=mat;
        if(!solid)UnityEngine.Object.DestroyImmediate(o.GetComponent<Collider>());
        return o;
    }
    static GameObject Place(string path,string name,Transform parent,Vector3 pos)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if(prefab==null){Debug.LogWarning("Falta prefab: "+path);return null;}
        var o=(GameObject)PrefabUtility.InstantiatePrefab(prefab);o.name=name;o.transform.SetParent(parent);o.transform.position=pos;return o;
    }
    static void Arrow(Transform parent,Vector3 pos,int direction,Material mat)
    {
        Cube("RoadArrow_Shaft",parent,pos,new Vector3(3,.01f,.22f),mat,false);
        var a=Cube("RoadArrow_Head",parent,pos+new Vector3(direction*1.55f,0,.5f),new Vector3(1.2f,.01f,.18f),mat,false);
        a.transform.rotation=Quaternion.Euler(0,direction>0?45:-45,0);
        a=Cube("RoadArrow_Head",parent,pos+new Vector3(direction*1.55f,0,-.5f),new Vector3(1.2f,.01f,.18f),mat,false);
        a.transform.rotation=Quaternion.Euler(0,direction>0?-45:45,0);
    }
    static void RoadText(string text,Transform parent,Vector3 pos,float size,Color color)
    {
        var o=new GameObject("Paint_"+text);o.transform.SetParent(parent);o.transform.position=pos;o.transform.rotation=Quaternion.Euler(90,0,0);
        var mesh=o.AddComponent<TextMesh>();mesh.text=text;mesh.anchor=TextAnchor.MiddleCenter;mesh.alignment=TextAlignment.Center;
        mesh.fontSize=80;mesh.characterSize=size/8f;mesh.color=color;
    }
    static void SectorSign(Transform parent,string text,Vector3 pos,Material plate,Material accent)
    {
        Cube("SignPost_"+text,parent,pos+new Vector3(0,1.2f,0),new Vector3(.2f,2.4f,.2f),plate);
        Cube("SignPlate_"+text,parent,pos+new Vector3(0,2.65f,0),new Vector3(6,.9f,.18f),plate,false);
        Cube("SignAccent_"+text,parent,pos+new Vector3(0,2.18f,0),new Vector3(6,.12f,.2f),accent,false);
        SignText(text,parent,pos+new Vector3(0,2.64f,-.14f),.18f,Color.white,0);
    }
    static void SignText(string text,Transform parent,Vector3 pos,float size,Color color,float yaw)
    {
        var o=new GameObject("Text_"+text);o.transform.SetParent(parent);o.transform.position=pos;o.transform.rotation=Quaternion.Euler(0,yaw,0);
        var mesh=o.AddComponent<TextMesh>();mesh.text=text;mesh.anchor=TextAnchor.MiddleCenter;mesh.alignment=TextAlignment.Center;
        mesh.fontSize=80;mesh.characterSize=size/8f;mesh.color=color;
    }
    static void Lamp(Transform parent,Vector3 pos,Material steel,Material lit)
    {
        Cube("LampPost",parent,pos+new Vector3(0,3,0),new Vector3(.18f,6,.18f),steel);
        Cube("LampArm",parent,pos+new Vector3(1.2f,5.9f,0),new Vector3(2.5f,.15f,.15f),steel);
        Cube("LampEmissive",parent,pos+new Vector3(2.35f,5.75f,0),new Vector3(.7f,.08f,.35f),lit,false);
    }
}
