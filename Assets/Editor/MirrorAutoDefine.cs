using System;
using UnityEditor;
using UnityEditor.Build;

[InitializeOnLoad]
public static class MirrorAutoDefine
{
    private const string MirrorDefine = "MIRROR_PRESENT";

    static MirrorAutoDefine()
    {
        EditorApplication.delayCall += SyncMirrorDefineSymbol;
    }

    public static void SyncMirrorDefineSymbol()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            return;

        bool hasMirror = false;
        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            string asmName = asm.GetName().Name;
            if (string.Equals(asmName, "Mirror", StringComparison.Ordinal))
            {
                hasMirror = true;
                break;
            }
        }

        BuildTargetGroup group = EditorUserBuildSettings.selectedBuildTargetGroup;
        if (group == BuildTargetGroup.Unknown)
            group = BuildTargetGroup.Standalone;

        NamedBuildTarget target = NamedBuildTarget.FromBuildTargetGroup(group);
        string defines = PlayerSettings.GetScriptingDefineSymbols(target);
        var list = new System.Collections.Generic.List<string>(
            defines.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries));

        bool currentlyDefined = list.Contains(MirrorDefine);
        if (hasMirror && !currentlyDefined)
        {
            list.Add(MirrorDefine);
            PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", list));
        }
        else if (!hasMirror && currentlyDefined)
        {
            list.Remove(MirrorDefine);
            PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", list));
        }
    }
}
