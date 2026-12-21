using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SkeletonEnemySetup
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";
    private const string GraphicsDir = "Assets/Graphics";
    private const string AnimDir = "Assets/Animate Animatioins";
    private const string ControllerPath = AnimDir + "/SkeletonAC.controller";

    private class Sheet
    {
        public readonly string File;
        public readonly string Clip;
        public readonly int Frames;
        public readonly bool Loop;

        public Sheet(string file, string clip, int frames, bool loop)
        {
            File = file;
            Clip = clip;
            Frames = frames;
            Loop = loop;
        }
    }

    private static readonly Sheet[] Sheets =
    {
        new Sheet("Skeleton Idle", "SkeletonIdle", 11, true),
        new Sheet("Skeleton Walk", "SkeletonWalk", 13, true),
        new Sheet("Skeleton Attack", "SkeletonAttack", 18, false)
    };

    private static string AutoRunKey
    {
        get { return "SkeletonEnemySetup.Done.v4:" + Application.dataPath; }
    }

    [InitializeOnLoadMethod]
    private static void AutoRunOnce()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorPrefs.GetBool(AutoRunKey, false))
                return;

            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            if (EditorSceneManager.GetActiveScene().path != ScenePath)
                return;

            if (RunSetup())
                EditorPrefs.SetBool(AutoRunKey, true);
        };
    }

    [MenuItem("Tools/Skeleton Enemy/一键装配到场景", false, 0)]
    public static void SetupMenu()
    {
        RunSetup();
    }

    [MenuItem("Tools/Skeleton Enemy/重建动画片段", false, 1)]
    public static void RebuildMenu()
    {
        if (!ValidateSprites())
            return;

        RebuildClips();
        Debug.Log("Skeleton 动画片段已重建。");
    }

    private static bool RunSetup()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("请先退出播放模式再执行装配。");
            return false;
        }

        if (!ValidateSprites())
            return false;

        RebuildClips();

        var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
        if (controller == null)
        {
            Debug.LogError("找不到 " + ControllerPath + "，请等 Unity 导入完成后再试。");
            return false;
        }

        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        Enemy_Skeleton enemy = Object.FindObjectOfType<Enemy_Skeleton>();
        if (enemy == null)
        {
            Debug.LogError("SampleScene 中没有找到 Enemy_Skeleton。");
            return false;
        }

        Animator animator = enemy.GetComponentInChildren<Animator>();
        if (animator == null)
        {
            Transform spriteRoot = enemy.transform.Find("Animator");
            GameObject host = spriteRoot != null ? spriteRoot.gameObject : enemy.gameObject;
            animator = host.AddComponent<Animator>();
        }

        var body = enemy.GetComponent<Rigidbody2D>();
        if (body != null)
            body.mass = 1000f;

        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;

        if (animator.GetComponent<EnemyAnimEvents>() == null)
            animator.gameObject.AddComponent<EnemyAnimEvents>();

        var spriteRenderer = animator.GetComponent<SpriteRenderer>();
        if (spriteRenderer != null && spriteRenderer.sprite == null)
        {
            var idleFrames = AssetDatabase.LoadAllAssetsAtPath(GraphicsDir + "/Skeleton Idle.png").OfType<Sprite>().ToList();
            if (idleFrames.Count > 0)
                spriteRenderer.sprite = idleFrames.Find(s => s.name.EndsWith("_0"));
        }

        Transform attackCheck = enemy.transform.Find("AttackCheck");
        if (attackCheck != null)
            Object.DestroyImmediate(attackCheck.gameObject);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Skeleton 敌人装配完成：Animator、EnemyAnimEvents、AttackCheck 已就位。");
        return true;
    }

    private static bool ValidateSprites()
    {
        bool ok = true;

        foreach (Sheet sheet in Sheets)
        {
            string path = GraphicsDir + "/" + sheet.File + ".png";
            var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToList();
            if (sprites.Count != sheet.Frames)
            {
                Debug.LogError(path + " 的切片数为 " + sprites.Count + "，期望 " + sheet.Frames +
                               "。请在 Sprite Editor 中按等宽重新切片。");
                ok = false;
            }
        }

        return ok;
    }

    private static void RebuildClips()
    {
        foreach (Sheet sheet in Sheets)
        {
            string texturePath = GraphicsDir + "/" + sheet.File + ".png";
            string clipPath = AnimDir + "/" + sheet.Clip + ".anim";

            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null)
            {
                clip = new AnimationClip { frameRate = 60 };
                AssetDatabase.CreateAsset(clip, clipPath);
            }

            var sprites = AssetDatabase.LoadAllAssetsAtPath(texturePath).OfType<Sprite>().ToList();
            sprites.Sort((a, b) => FrameIndex(a.name).CompareTo(FrameIndex(b.name)));

            var binding = new EditorCurveBinding
            {
                type = typeof(SpriteRenderer),
                path = "",
                propertyName = "m_Sprite"
            };

            var keys = new ObjectReferenceKeyframe[sheet.Frames];
            for (int i = 0; i < sheet.Frames; i++)
                keys[i] = new ObjectReferenceKeyframe { time = i / 12f, value = sprites[i] };

            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

            if (sheet.Clip == "SkeletonAttack")
            {
                AnimationUtility.SetAnimationEvents(clip, new[]
                {
                    new AnimationEvent { time = 0.5833333f, functionName = "AttackHitTrigger" },
                    new AnimationEvent { time = 1.25f, functionName = "AnimationTrigger" }
                });
            }

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = sheet.Loop;
            settings.stopTime = sheet.Frames / 12f;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            EditorUtility.SetDirty(clip);
        }

        AssetDatabase.SaveAssets();
    }

    private static int FrameIndex(string spriteName)
    {
        int underscore = spriteName.LastIndexOf('_');
        int index;
        return underscore >= 0 && int.TryParse(spriteName.Substring(underscore + 1), out index) ? index : 0;
    }
}
