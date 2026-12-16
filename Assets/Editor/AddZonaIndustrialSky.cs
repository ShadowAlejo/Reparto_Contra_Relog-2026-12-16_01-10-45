using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class AddZonaIndustrialSky
{
    const string ScenePath = "Assets/Scenes/ZonaIndustrial.unity";
    const string SkyMaterialPath = "Assets/Materials/ZonaIndustrial/ZI_AtmosphereSky.mat";

    [MenuItem("Tools/Zona Industrial/Agregar cielo")]
    public static void ApplyToScene()
    {
        var scene = EditorSceneManager.GetActiveScene().path == ScenePath
            ? EditorSceneManager.GetActiveScene()
            : EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var root = GameObject.Find("ZonaIndustrial");
        if (root == null) throw new Exception("No se encontró ZonaIndustrial.");
        Apply(root.transform);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Cielo diurno agregado a ZonaIndustrial.");
    }

    public static void Apply(Transform root)
    {
        var lighting = root.Find("Environment/LightingAndSky");
        if (lighting == null) throw new Exception("Falta Environment/LightingAndSky.");
        var old = lighting.Find("SkyPass");
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        var group = new GameObject("SkyPass").transform;
        group.SetParent(lighting,false);

        var shader = Shader.Find("Skybox/Procedural");
        if (shader == null) throw new Exception("No está disponible Skybox/Procedural.");
        var sky = AssetDatabase.LoadAssetAtPath<Material>(SkyMaterialPath);
        if (sky == null)
        {
            sky = new Material(shader) { name = "ZI_AtmosphereSky" };
            AssetDatabase.CreateAsset(sky,SkyMaterialPath);
        }
        sky.shader = shader;
        sky.SetColor("_SkyTint",new Color(.48f,.67f,.86f));
        sky.SetColor("_GroundColor",new Color(.38f,.46f,.51f));
        sky.SetFloat("_AtmosphereThickness",.7f);
        sky.SetFloat("_Exposure",1.15f);
        sky.SetFloat("_SunDisk",1f);
        sky.SetFloat("_SunSize",.035f);
        EditorUtility.SetDirty(sky);
        RenderSettings.skybox = sky;

        var sun = lighting.Find("Sun_Directional");
        if (sun != null)
        {
            sun.rotation = Quaternion.Euler(52f,-38f,0f);
            var light = sun.GetComponent<Light>();
            if (light != null)
            {
                light.color = new Color(1f,.94f,.82f);
                light.intensity = 1.15f;
                RenderSettings.sun = light;
            }
        }
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.57f,.69f,.78f);
        RenderSettings.ambientEquatorColor = new Color(.47f,.52f,.55f);
        RenderSettings.ambientGroundColor = new Color(.28f,.30f,.30f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = new Color(.60f,.70f,.75f);
        RenderSettings.fogDensity = .0015f;

        foreach(var camera in root.GetComponentsInChildren<Camera>(true))
            camera.clearFlags = CameraClearFlags.Skybox;
    }
}
