using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Creates the artifact assets once (never overwrites: values may be hand-tuned):
/// ScriptableObjects/Artifacts/*.asset (10 artifacts) + ArtifactSettings.asset (pool, max 4 held).
/// Missing artifacts are appended to an existing pool. Menu: Tools/Survivors/Build Artifact Assets.
/// </summary>
public static class ArtifactAssetsGenerator
{
    private const string Folder = "Assets/_Project/ScriptableObjects/Artifacts";

    [MenuItem("Tools/Survivors/Build Artifact Assets")]
    public static void Build()
    {
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/_Project/ScriptableObjects", "Artifacts");

        var all = new List<ArtifactData>
        {
            Ensure("ArtifactOfRuin", "Artifact of Ruin", ArtifactKind.Ruin, "Damage", 0.03f, 5),
            Ensure("ArtifactOfKnowledge", "Artifact of Knowledge", ArtifactKind.Knowledge, "EXP", 0.03f, 5),
            Ensure("ArtifactOfExpansion", "Artifact of Expansion", ArtifactKind.Expansion, "Size", 0.03f, 5),
            Ensure("ArtifactOfAgility", "Artifact of Agility", ArtifactKind.Agility, "Fire rate", 0.03f, 5),
            Ensure("ArtifactOfVitality", "Artifact of Vitality", ArtifactKind.Vitality, "Max HP", 0.03f, 5),
            Ensure("ArtifactOfCreation", "Artifact of Creation", ArtifactKind.Creation, "Projectiles", 1f, 1),
            Ensure("ArtifactOfSlaying", "Artifact of Slaying", ArtifactKind.Slaying, "Boss + elite damage", 0.03f, 5),
            Ensure("ArtifactOfHaste", "Artifact of Haste", ArtifactKind.Haste, "Projectile speed", 0.03f, 5),
            Ensure("ArtifactOfForce", "Artifact of Force", ArtifactKind.Force, "Knockback", 0.10f, 5),
            Ensure("ArtifactOfEternity", "Artifact of Eternity", ArtifactKind.Eternity, "Duration", 0.05f, 5),
        };

        string settingsPath = Folder + "/ArtifactSettings.asset";
        var settings = AssetDatabase.LoadAssetAtPath<ArtifactSettings>(settingsPath);
        if (settings == null)
        {
            settings = ScriptableObject.CreateInstance<ArtifactSettings>();
            settings.artifactPool = all.ToArray();
            AssetDatabase.CreateAsset(settings, settingsPath);
        }
        else
        {
            var pool = new List<ArtifactData>(settings.artifactPool ?? new ArtifactData[0]);
            bool changed = false;
            foreach (ArtifactData a in all)
                if (!pool.Contains(a))
                {
                    pool.Add(a);
                    changed = true;
                }
            if (changed)
            {
                settings.artifactPool = pool.ToArray();
                EditorUtility.SetDirty(settings);
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log("Artifact assets ready: " + Folder);
    }

    private static ArtifactData Ensure(string file, string displayName, ArtifactKind kind, string statLabel,
                                       float amountPerLevel, int maxUpgrades)
    {
        string path = Folder + "/" + file + ".asset";
        var artifact = AssetDatabase.LoadAssetAtPath<ArtifactData>(path);
        if (artifact != null)
            return artifact;
        artifact = ScriptableObject.CreateInstance<ArtifactData>();
        artifact.displayName = displayName;
        artifact.kind = kind;
        artifact.statLabel = statLabel;
        artifact.amountPerLevel = amountPerLevel;
        artifact.maxUpgrades = maxUpgrades;
        AssetDatabase.CreateAsset(artifact, path);
        return artifact;
    }
}
