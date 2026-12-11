using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Unity'nin üst menüsüne "Zombi Odev" menüsü ekler.
// Hafta 9 ve Hafta 10'da elle yapılan Inspector/Animator/Ragdoll Wizard
// adımlarını bizim projedeki modellere (Swat ve ZombieMale) göre yapar.
// Her adım Console'a ne yaptığını yazar.
public static class ZombiOdevKurulum
{
    const string ModelsDir = "Assets/TheGame/Models/";
    const string SwatModelPath = ModelsDir + "Swat@Standing W_Briefcase Idle.fbx";
    const string SwatIdlePath = ModelsDir + "Swat@Idle.fbx";
    const string SwatWalkPath = ModelsDir + "Swat@Pistol Walk.fbx";
    const string XBotWalkPath = ModelsDir + "X Bot@Walking.fbx";
    // Mixamo'dan indirilecek (isteğe bağlı) animasyonlar
    const string StrafeLeftPath = ModelsDir + "Swat@Pistol Left.fbx";
    const string StrafeRightPath = ModelsDir + "Swat@Pistol Right.fbx";
    const string WalkBackPath = ModelsDir + "Swat@Pistol Walk Backward.fbx";
    const string PlayerControllerPath = ModelsDir + "PlayerAnimatorController.controller";
    const string OldZombieControllerPath = ModelsDir + "ZombieAnimatorController.controller";
    // Resources klasöründe ki EnemyAnimation gerekirse kendisi bulabilsin
    const string ZombieControllerPath = "Assets/TheGame/Resources/ZombieAnimatorController.controller";
    const string EnemyPrefabPath = "Assets/TheGame/Prefabs/Enemy.prefab";

    const string GameOverPath = "Assets/TheGame/Gui/GameOverScreen.png";
    const string WinPath = "Assets/TheGame/Gui/WinScreen.png";
    const string HeliModelPath = "Assets/OH-1_Basic/FBX/OH-1_Ninja.fbx";
    const string HeliMaterialsDir = "Assets/OH-1_Basic/Materials/metallic";
    const string HeliAnimDir = "Assets/TheGame/Models/Helicopter";

    const int RagdollLayer = 8;
    const int CharacterLayer = 9;

    // =====================================================================
    // HAFTA 9: 3D Modeller ve Animasyonlar
    // =====================================================================
    [MenuItem("Zombi Odev/1 - Hafta 9 Animasyonlari Kur")]
    public static void Hafta9()
    {
        try
        {
            // --- 1) Oyuncu animasyonlarının import ayarları ---
            Avatar swatAvatar = AssetDatabase.LoadAllAssetsAtPath(SwatModelPath).OfType<Avatar>().FirstOrDefault();
            if (swatAvatar == null)
            {
                Debug.LogError("[Hafta 9] Swat modelinin Avatar'ı bulunamadı: " + SwatModelPath);
                return;
            }

            // Swat@Idle: Humanoid, kendi avatar'ını oluştursun (Create From This Model),
            // döngüsel (Loop Time) "Idle" klibi
            ModelImporter idleImp = (ModelImporter)AssetImporter.GetAtPath(SwatIdlePath);
            idleImp.sourceAvatar = null;
            idleImp.animationType = ModelImporterAnimationType.Human;
            idleImp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            idleImp.SaveAndReimport();
            SetSingleLoopingClip(idleImp, "Idle");

            // Swat@Pistol Walk: döngüsel "Walk" klibi
            ModelImporter walkImp = (ModelImporter)AssetImporter.GetAtPath(SwatWalkPath);
            SetSingleLoopingClip(walkImp, "Walk");

            AnimationClip idleClip = LoadClip(SwatIdlePath, "Idle");
            if (idleClip == null)
            {
                // Yedek plan: Swat modelinin kendi içindeki çantalı bekleme animasyonu
                Debug.LogWarning("[Hafta 9] Swat@Idle kullanılamadı, modelin kendi bekleme animasyonu kullanılacak.");
                ModelImporter modelImp = (ModelImporter)AssetImporter.GetAtPath(SwatModelPath);
                SetSingleLoopingClip(modelImp, "Idle");
                idleClip = LoadClip(SwatModelPath, "Idle");
            }
            AnimationClip walkClip = LoadClip(SwatWalkPath, "Walk");
            if (idleClip == null || walkClip == null)
            {
                Debug.LogError("[Hafta 9] Idle veya Walk klibi oluşturulamadı.");
                return;
            }
            Debug.Log("[Hafta 9] Oyuncu klipleri hazır: Idle, Walk (Loop Time açık).");

            // Sağa/sola/geri animasyonları (Mixamo'dan indirildiyse kullan, yoksa Walk)
            AnimationClip leftClip = PrepareOptionalClip(FindModel(StrafeLeftPath, "left"), "StrafeLeft");
            AnimationClip rightClip = PrepareOptionalClip(FindModel(StrafeRightPath, "right"), "StrafeRight");
            AnimationClip backClip = PrepareOptionalClip(FindModel(WalkBackPath, "back"), "WalkBack");

            // --- 2) PlayerAnimatorController'ı PDF'teki gibi düzelt ---
            FixPlayerController(idleClip, walkClip, leftClip, rightClip, backClip);

            // --- 3) Zombi yürüme animasyonu ---
            // X Bot@Walking'i Humanoid yapıyoruz ki zombi modeline uyabilsin (retarget)
            ModelImporter xbotImp = (ModelImporter)AssetImporter.GetAtPath(XBotWalkPath);
            AnimationClip zombieWalk = null;
            if (xbotImp != null)
            {
                xbotImp.animationType = ModelImporterAnimationType.Human;
                xbotImp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                xbotImp.SaveAndReimport();
                SetSingleLoopingClip(xbotImp, "ZombieWalk");
                zombieWalk = LoadClip(XBotWalkPath, "ZombieWalk");
            }
            if (zombieWalk == null || !zombieWalk.isHumanMotion)
            {
                Debug.LogWarning("[Hafta 9] X Bot yürümesi Humanoid olamadı, zombi için Swat'ın Walk klibi kullanılacak.");
                zombieWalk = walkClip;
            }

            if (!AssetDatabase.IsValidFolder("Assets/TheGame/Resources"))
            {
                AssetDatabase.CreateFolder("Assets/TheGame", "Resources");
            }
            // Eski yerdeki controller'ı (varsa) taşı; silip yeniden oluşturmuyoruz ki bağlantılar kopmasın
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(OldZombieControllerPath) != null &&
                AssetDatabase.LoadAssetAtPath<AnimatorController>(ZombieControllerPath) == null)
            {
                AssetDatabase.MoveAsset(OldZombieControllerPath, ZombieControllerPath);
            }
            AnimatorController zombieCtrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ZombieControllerPath);
            if (zombieCtrl == null)
            {
                zombieCtrl = AnimatorController.CreateAnimatorControllerAtPath(ZombieControllerPath);
            }
            AnimatorStateMachine zsm = zombieCtrl.layers[0].stateMachine;
            foreach (ChildAnimatorState cs in zsm.states.ToArray())
            {
                zsm.RemoveState(cs.state);
            }
            AnimatorState walkState = zsm.AddState("Walk");
            walkState.motion = zombieWalk;
            zsm.defaultState = walkState;
            EditorUtility.SetDirty(zombieCtrl);
            Debug.Log("[Hafta 9] ZombieAnimatorController oluşturuldu (tek state: Walk).");

            // --- 4) Enemy prefab'ına EnemyAnimation ekle ---
            GameObject root = PrefabUtility.LoadPrefabContents(EnemyPrefabPath);
            try
            {
                // Eski küpten kalan, Mesh Filter'ı olmayan boş Mesh Renderer'ı sil
                MeshRenderer leftover = root.GetComponent<MeshRenderer>();
                if (leftover != null && root.GetComponent<MeshFilter>() == null)
                {
                    UnityEngine.Object.DestroyImmediate(leftover);
                }

                EnemyAnimation ea = root.GetComponent<EnemyAnimation>();
                if (ea == null) ea = root.AddComponent<EnemyAnimation>();
                SerializedObject so = new SerializedObject(ea);
                so.FindProperty("_controller").objectReferenceValue = zombieCtrl;
                so.FindProperty("_walkState").stringValue = "Walk";
                so.ApplyModifiedPropertiesWithoutUndo();

                Animator zAnim = root.GetComponentInChildren<Animator>();
                if (zAnim != null)
                {
                    zAnim.runtimeAnimatorController = zombieCtrl;
                    zAnim.applyRootMotion = false;
                }

                PrefabUtility.SaveAsPrefabAsset(root, EnemyPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log("[Hafta 9] Enemy prefab'ına EnemyAnimation eklendi.");

            // --- 5) Oyuncunun Animator'ü: root motion kapalı ---
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                Animator pAnim = player.GetComponentInChildren<Animator>();
                if (pAnim != null)
                {
                    pAnim.applyRootMotion = false;
                    EditorUtility.SetDirty(pAnim);
                }

                // Enemy (1) ve Enemy (2)'ye yanlışlıkla ikinci bir Health eklenmiş; fazlasını sil
                foreach (EnemyMovement em in UnityEngine.Object.FindObjectsByType<EnemyMovement>(FindObjectsSortMode.None))
                {
                    Health[] hs = em.GetComponents<Health>();
                    for (int i = 1; i < hs.Length; i++)
                    {
                        UnityEngine.Object.DestroyImmediate(hs[i]);
                        Debug.Log("[Hafta 9] " + em.name + " üzerindeki fazladan Health silindi.");
                    }
                }

                EditorSceneManager.MarkSceneDirty(player.scene);
                EditorSceneManager.SaveScene(player.scene);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("<b>[Hafta 9] TAMAM.</b> Play'e basıp oyuncunun ve zombilerin animasyonlarını test et.");
        }
        catch (Exception e)
        {
            Debug.LogError("[Hafta 9] Hata: " + e);
        }
    }

    static void FixPlayerController(AnimationClip idleClip, AnimationClip walkClip,
        AnimationClip leftClip, AnimationClip rightClip, AnimationClip backClip)
    {
        AnimatorController ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(PlayerControllerPath);
        if (ctrl == null)
        {
            Debug.LogError("[Hafta 9] PlayerAnimatorController bulunamadı: " + PlayerControllerPath);
            return;
        }

        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState idle = FindState(sm, "Idle");
        AnimatorState fwd = FindState(sm, "RunForward");
        AnimatorState back = FindState(sm, "RunBackward");
        if (idle == null || fwd == null || back == null)
        {
            Debug.LogError("[Hafta 9] Controller'da Idle / RunForward / RunBackward state'leri bulunamadı.");
            return;
        }

        // Entry'deki kapalı (mute) geçişi temizle, varsayılan state Idle
        foreach (AnimatorTransition t in sm.entryTransitions.ToArray())
        {
            sm.RemoveEntryTransition(t);
        }
        sm.defaultState = idle;

        // Idle state'ine Idle animasyonu
        idle.motion = idleClip;

        // RunForward blend tree: RunLeft(-1,0) RunForward(0,1) RunRight(1,0)
        // Sağa/sola animasyon yoksa onların yerine de ileri yürüme (Walk) kullanılır.
        Motion left = leftClip != null ? (Motion)leftClip : walkClip;
        Motion right = rightClip != null ? (Motion)rightClip : walkClip;
        FillBlendTree(ctrl, fwd, new[]
        {
            Child(left, -1, 0, 1f),
            Child(walkClip, 0, 1, 1f),
            Child(right, 1, 0, 1f),
        });

        // RunBackward blend tree: geri-sağ = geri + sağa, geri-sol = geri + sola.
        // Geri yürüme animasyonu yoksa Walk'u ters oynatıyoruz (Time Scale = -1).
        Motion backMotion = backClip != null ? (Motion)backClip : walkClip;
        float backScale = backClip != null ? 1f : -1f;
        FillBlendTree(ctrl, back, new[]
        {
            Child(right, 1, 0, rightClip != null ? 1f : -1f),
            Child(backMotion, 0, -1, backScale),
            Child(left, -1, 0, leftClip != null ? 1f : -1f),
        });

        Debug.Log("[Hafta 9] Sola: " + (leftClip != null ? "StrafeLeft" : "Walk (yedek)") +
                  ", Sağa: " + (rightClip != null ? "StrafeRight" : "Walk (yedek)") +
                  ", Geri: " + (backClip != null ? "WalkBack" : "Walk ters (yedek)"));

        // Geçişleri PDF'teki gibi sıfırdan kur (Solo/Mute/Exit Time sorunları gitsin)
        ClearTransitions(idle);
        ClearTransitions(fwd);
        ClearTransitions(back);

        // Sıra önemli: önce RunBackward kontrol edilir
        AddTransition(idle, back, AnimatorConditionMode.Less, -0.01f, "Vertical");
        AddTransition(idle, fwd, AnimatorConditionMode.If, 0f, "Motion");
        AddTransition(fwd, idle, AnimatorConditionMode.IfNot, 0f, "Motion");
        AddTransition(back, idle, AnimatorConditionMode.IfNot, 0f, "Motion");
        AddTransition(fwd, back, AnimatorConditionMode.Less, -0.01f, "Vertical");
        AddTransition(back, fwd, AnimatorConditionMode.Greater, -0.01f, "Vertical");

        EditorUtility.SetDirty(ctrl);
        Debug.Log("[Hafta 9] PlayerAnimatorController düzeltildi (Idle, RunForward, RunBackward + 6 geçiş).");
    }

    static AnimatorState FindState(AnimatorStateMachine sm, string name)
    {
        foreach (ChildAnimatorState cs in sm.states)
        {
            if (cs.state.name == name) return cs.state;
        }
        return null;
    }

    static ChildMotion Child(Motion m, float x, float y, float timeScale)
    {
        ChildMotion c = new ChildMotion();
        c.motion = m;
        c.position = new Vector2(x, y);
        c.timeScale = timeScale;
        c.threshold = 0f;
        c.directBlendParameter = "Horizontal";
        return c;
    }

    static void FillBlendTree(AnimatorController ctrl, AnimatorState state, ChildMotion[] children)
    {
        BlendTree tree = state.motion as BlendTree;
        if (tree == null)
        {
            tree = new BlendTree();
            tree.name = "Blend Tree";
            tree.hideFlags = HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(tree, ctrl);
            state.motion = tree;
        }
        tree.blendType = BlendTreeType.FreeformCartesian2D;
        tree.blendParameter = "Horizontal";
        tree.blendParameterY = "Vertical";
        tree.children = children;
        EditorUtility.SetDirty(tree);
    }

    static void ClearTransitions(AnimatorState s)
    {
        foreach (AnimatorStateTransition t in s.transitions.ToArray())
        {
            s.RemoveTransition(t);
        }
    }

    static void AddTransition(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, float threshold, string param)
    {
        AnimatorStateTransition t = from.AddTransition(to);
        t.hasExitTime = false;
        t.hasFixedDuration = true;
        t.duration = 0.15f;
        t.AddCondition(mode, threshold, param);
    }

    static void SetSingleLoopingClip(ModelImporter imp, string clipName)
    {
        ModelImporterClipAnimation[] defaults = imp.defaultClipAnimations;
        if (defaults == null || defaults.Length == 0)
        {
            Debug.LogError("[Hafta 9] Animasyon bulunamadı: " + imp.assetPath);
            return;
        }

        // Mixamo dosyalarında asıl animasyonun adı "mixamo.com"
        ModelImporterClipAnimation c = defaults.FirstOrDefault(d => d.takeName == "mixamo.com") ?? defaults[0];
        c.name = clipName;
        c.loopTime = true;              // PDF: "Loop Time" işaretle
        c.loopPose = true;
        c.lockRootRotation = true;      // Bake Into Pose: karakter kendi kendine dönmesin
        c.lockRootHeightY = true;       // yukarı/aşağı kaymasın
        c.lockRootPositionXZ = true;    // ileri kaymasın (hareketi kod yapıyor)
        c.keepOriginalOrientation = true;
        c.keepOriginalPositionY = true;
        imp.clipAnimations = new[] { c };
        imp.SaveAndReimport();
    }

    // Önce tam ismi dener; yoksa Models klasöründe adında anahtar kelime geçen
    // (büyük/küçük harf fark etmez) bir Swat@ / .fbx dosyası arar.
    static string FindModel(string exactPath, string keyword)
    {
        if (AssetImporter.GetAtPath(exactPath) is ModelImporter)
        {
            Debug.Log("[Hafta 9] '" + keyword + "' için bulunan dosya: " + exactPath);
            return exactPath;
        }

        // Klasördeki .fbx dosyalarına doğrudan bak
        foreach (string full in System.IO.Directory.GetFiles(ModelsDir, "*.fbx"))
        {
            string path = full.Replace('\\', '/');
            string file = System.IO.Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
            if (file.Contains(keyword))
            {
                Debug.Log("[Hafta 9] '" + keyword + "' için bulunan dosya: " + path);
                return path;
            }
        }
        Debug.Log("[Hafta 9] Adında '" + keyword + "' geçen .fbx bulunamadı (" + ModelsDir + ").");
        return null;
    }

    static AnimationClip PrepareOptionalClip(string path, string clipName)
    {
        if (string.IsNullOrEmpty(path)) return null;
        ModelImporter imp = AssetImporter.GetAtPath(path) as ModelImporter;
        if (imp == null) return null; // dosya yok, sorun değil

        imp.sourceAvatar = null;
        imp.animationType = ModelImporterAnimationType.Human;
        imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        imp.SaveAndReimport();
        SetSingleLoopingClip(imp, clipName);

        AnimationClip clip = LoadClip(path, clipName);
        if (clip == null)
        {
            Debug.LogWarning("[Hafta 9] " + path + " bulundu ama animasyonu okunamadı.");
        }
        return clip;
    }

    static AnimationClip LoadClip(string path, string name)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path)
            .OfType<AnimationClip>()
            .FirstOrDefault(c => c.name == name);
    }

    // =====================================================================
    // HAFTA 11: Düşmanın Hasar Vermesi
    // =====================================================================
    [MenuItem("Zombi Odev/4 - Hafta 11 Saldiri ve Game Over Kur")]
    public static void Hafta11()
    {
        try
        {
            // --- 1) GameOverScreen: Texture Type = "GUI (Editor \ Legacy)" ---
            TextureImporter ti = AssetImporter.GetAtPath(GameOverPath) as TextureImporter;
            if (ti == null)
            {
                Debug.LogError("[Hafta 11] Game Over resmi bulunamadı: " + GameOverPath);
                return;
            }
            ti.textureType = TextureImporterType.GUI;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.SaveAndReimport();
            Texture2D gameOver = AssetDatabase.LoadAssetAtPath<Texture2D>(GameOverPath);
            Debug.Log("[Hafta 11] GameOverScreen: Texture Type = GUI (Editor \\ Legacy).");

            // --- 2) Enemy prefab'ına "EnemyAttack" child objesi ---
            GameObject root = PrefabUtility.LoadPrefabContents(EnemyPrefabPath);
            try
            {
                Transform existing = root.transform.Find("EnemyAttack");
                GameObject atk = existing != null ? existing.gameObject : new GameObject("EnemyAttack");
                atk.transform.SetParent(root.transform, false);

                // PDF: Transform > Reset
                atk.transform.localPosition = Vector3.zero;
                atk.transform.localRotation = Quaternion.identity;
                atk.transform.localScale = Vector3.one;

                // PDF: Sphere Collider, göbek hizasında, Radius 0.78, Is Trigger
                SphereCollider sc = atk.GetComponent<SphereCollider>();
                if (sc == null) sc = atk.AddComponent<SphereCollider>();
                sc.isTrigger = true;
                sc.radius = 0.78f;
                sc.center = new Vector3(0f, 1f, 0f);

                // PDF: Layer = Ignore Raycast (mermi bu küreye çarpmasın)
                atk.layer = 2;

                if (atk.GetComponent<EnemyAttack>() == null) atk.AddComponent<EnemyAttack>();

                PrefabUtility.SaveAsPrefabAsset(root, EnemyPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log("[Hafta 11] Enemy prefab'ına EnemyAttack objesi eklendi (Sphere Collider, Radius 0.78, Is Trigger, Ignore Raycast).");

            // --- 3) Sahneye "CombatGui" objesi ---
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
            {
                Debug.LogError("[Hafta 11] Sahnede 'Player' tag'li obje yok. SampleScene açık mı?");
                return;
            }
            if (player.GetComponent<Health>() == null)
            {
                player.AddComponent<Health>();
            }

            GameObject cgObj = GameObject.Find("CombatGui");
            if (cgObj == null)
            {
                cgObj = new GameObject("CombatGui");
                SceneManager.MoveGameObjectToScene(cgObj, player.scene);
            }
            CombatGui cg = cgObj.GetComponent<CombatGui>();
            if (cg == null) cg = cgObj.AddComponent<CombatGui>();
            SerializedObject so = new SerializedObject(cg);
            so.FindProperty("_gameOverImage").objectReferenceValue = gameOver;
            so.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("[Hafta 11] Sahneye CombatGui objesi eklendi, Game Over Image bağlandı.");

            EditorSceneManager.MarkSceneDirty(player.scene);
            EditorSceneManager.SaveScene(player.scene);
            AssetDatabase.SaveAssets();

            Debug.Log("<b>[Hafta 11] TAMAM.</b> Play'e bas: sol üstte can yazmalı, zombi yanına gelince her saniye 5 can gitmeli, ölünce GAME OVER çıkmalı.");
        }
        catch (Exception e)
        {
            Debug.LogError("[Hafta 11] Hata: " + e);
        }
    }

    // =====================================================================
    // HAFTA 12: Düşmanların Spawn Olması
    // =====================================================================
    [MenuItem("Zombi Odev/5 - Hafta 12 Spawn Kur")]
    public static void Hafta12()
    {
        try
        {
            GameObject enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPrefabPath);
            if (enemyPrefab == null)
            {
                Debug.LogError("[Hafta 12] Enemy prefab'ı bulunamadı: " + EnemyPrefabPath);
                return;
            }

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
            {
                Debug.LogError("[Hafta 12] Sahnede 'Player' tag'li obje yok. SampleScene açık mı?");
                return;
            }

            // PDF: sahnede "EnemySpawnManager" adında boş bir obje
            GameObject mgrObj = GameObject.Find("EnemySpawnManager");
            if (mgrObj == null)
            {
                mgrObj = new GameObject("EnemySpawnManager");
                SceneManager.MoveGameObjectToScene(mgrObj, player.scene);
            }
            EnemySpawnManager mgr = mgrObj.GetComponent<EnemySpawnManager>();
            if (mgr == null) mgr = mgrObj.AddComponent<EnemySpawnManager>();

            SerializedObject so = new SerializedObject(mgr);
            // PDF: Enemy To Spawn = Project panelindeki Enemy prefab'ı
            so.FindProperty("_enemyToSpawn").objectReferenceValue = enemyPrefab;
            // PDF: Spawn Layer = sadece "Default" (zemin). Character/Ragdoll layer'ındaki zombilere çarpmasın.
            so.FindProperty("_spawnLayer").intValue = 1 << 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("[Hafta 12] Sahneye EnemySpawnManager eklendi: Enemy To Spawn = Enemy, Spawn Layer = Default, " +
                      "Spawn Delay = 1 sn, Enemy Limit = 30.");

            EditorSceneManager.MarkSceneDirty(player.scene);
            EditorSceneManager.SaveScene(player.scene);

            Debug.Log("<b>[Hafta 12] TAMAM.</b> Play'e bas: ekranın sağından/solundan her saniye bir zombi gelmeli. " +
                      "En iyi sonuç için Game penceresinde 'Maximize on Play' seçili olsun.");
        }
        catch (Exception e)
        {
            Debug.LogError("[Hafta 12] Hata: " + e);
        }
    }

    // =====================================================================
    // HAFTA 13: Oyunu Kazanmak (helikopter)
    // =====================================================================
    [MenuItem("Zombi Odev/6 - Hafta 13 Helikopter ve Kazanma Kur")]
    public static void Hafta13()
    {
        try
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
            {
                Debug.LogError("[Hafta 13] Sahnede 'Player' tag'li obje yok. SampleScene açık mı?");
                return;
            }

            // --- 1) WinScreen: Texture Type = GUI (Editor \ Legacy) ---
            TextureImporter ti = AssetImporter.GetAtPath(WinPath) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.GUI;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.npotScale = TextureImporterNPOTScale.None;
                ti.SaveAndReimport();
            }
            Texture2D win = AssetDatabase.LoadAssetAtPath<Texture2D>(WinPath);

            // --- 2) PlayerStats -> Player ---
            if (player.GetComponent<PlayerStats>() == null) player.AddComponent<PlayerStats>();
            Debug.Log("[Hafta 13] Player'a PlayerStats eklendi.");

            // --- 3) CombatGui -> Win Image ---
            CombatGui cg = UnityEngine.Object.FindFirstObjectByType<CombatGui>();
            if (cg == null)
            {
                Debug.LogError("[Hafta 13] Sahnede CombatGui yok. Önce 'Zombi Odev > 4' menüsünü çalıştır.");
                return;
            }
            SerializedObject cgSo = new SerializedObject(cg);
            cgSo.FindProperty("_winImage").objectReferenceValue = win;
            cgSo.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("[Hafta 13] CombatGui: Win Image = WinScreen.");

            // --- 4) GameManager objesi (PDF'teki gibi) ---
            if (GameObject.Find("GameManager") == null)
            {
                GameObject gm = new GameObject("GameManager");
                SceneManager.MoveGameObjectToScene(gm, player.scene);
                gm.AddComponent<GameManager>();
            }

            // --- 5) Helikopter modeli: Rig = Legacy, pervane animasyonları ---
            ModelImporter mi = AssetImporter.GetAtPath(HeliModelPath) as ModelImporter;
            if (mi == null)
            {
                Debug.LogError("[Hafta 13] Helikopter modeli bulunamadı: " + HeliModelPath);
                return;
            }
            if (mi.animationType != ModelImporterAnimationType.Legacy)
            {
                // PDF çevirmen notu: Rig > Animation Type = Legacy
                mi.animationType = ModelImporterAnimationType.Legacy;
                mi.SaveAndReimport();
            }
            System.Collections.Generic.List<ModelImporterClipAnimation> clips = new System.Collections.Generic.List<ModelImporterClipAnimation>();
            foreach (ModelImporterClipAnimation c in mi.defaultClipAnimations)
            {
                string take = (c.takeName ?? "") + " " + (c.name ?? "");
                if (take.Contains("Main_Rotor"))
                {
                    c.name = "Flying";      // PDF'teki "Flying": pervane döner
                    c.wrapMode = WrapMode.Loop;
                    clips.Add(c);
                }
                else if (take.Contains("Tail_Rotor"))
                {
                    c.name = "TailRotor";
                    c.wrapMode = WrapMode.Loop;
                    clips.Add(c);
                }
            }
            if (clips.Count > 0)
            {
                mi.clipAnimations = clips.ToArray();
                mi.SaveAndReimport();
            }
            Debug.Log("[Hafta 13] Helikopter modeli: Rig = Legacy, " + clips.Count + " pervane animasyonu (Flying, TailRotor).");

            // --- 6) Malzemeleri URP'ye çevir (yoksa pembe görünür) ---
            int matCount = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { HeliMaterialsDir }))
            {
                Material m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (m != null && ConvertToUrpLit(m)) matCount++;
            }
            Debug.Log("[Hafta 13] Helikopter malzemeleri URP Lit'e çevrildi: " + matCount);

            // --- 7) Sahnede helikopteri oluştur ---
            GameObject old = GameObject.Find("Helicopter");
            if (old != null) UnityEngine.Object.DestroyImmediate(old);

            GameObject heli = new GameObject("Helicopter");
            SceneManager.MoveGameObjectToScene(heli, player.scene);

            // Oyuncunun 30 metre önünde, zeminde
            Vector3 fwd = player.transform.forward; fwd.y = 0;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            fwd.Normalize();
            Vector3 groundPos = GroundPoint(player.transform.position + fwd * 30f);
            heli.transform.position = groundPos;
            heli.transform.rotation = Quaternion.identity;

            // Body: iniş animasyonu bu objeyi yukarıdan aşağı indirecek
            GameObject body = new GameObject("Body");
            body.transform.SetParent(heli.transform, false);

            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(HeliModelPath);
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, player.scene);
            model.transform.SetParent(body.transform, false);
            model.transform.localPosition = Vector3.zero;

            // Boyut: helikopter ~12 metre olsun (PDF: Scale Factor ayarı)
            Bounds b = WorldBounds(model);
            float len = Mathf.Max(b.size.x, b.size.z);
            if (len > 0.01f && (len < 8f || len > 20f))
            {
                model.transform.localScale *= 12f / len;
                b = WorldBounds(model);
            }
            // Tekerlekler yere değsin
            model.transform.position += Vector3.up * (groundPos.y - b.min.y);
            b = WorldBounds(model);

            // Gövde ve kokpit sınırları
            Bounds fb = RendererBoundsByName(model, "Fuselage", b);
            Bounds cb = RendererBoundsByName(model, "Cockpit", fb);
            bool lengthIsX = fb.size.x > fb.size.z;
            Vector3 widthAxis = lengthIsX ? Vector3.forward : Vector3.right;
            float halfWidth = lengthIsX ? fb.extents.z : fb.extents.x;
            float cockpitLen = Mathf.Max(3f, lengthIsX ? cb.size.x : cb.size.z);

            // PDF: "Helicopter Collider" - gövdeye Box Collider (içinden geçilmesin)
            GameObject col = new GameObject("Helicopter Collider");
            col.transform.SetParent(body.transform, false);
            BoxCollider bc = col.AddComponent<BoxCollider>();
            bc.center = fb.center - heli.transform.position;
            bc.size = fb.size * 0.95f;

            // PDF: DoorsRight / DoorsLeft - kapılarda "Is Trigger" collider + HelicopterDoors
            for (int side = 0; side < 2; side++)
            {
                float sgn = side == 0 ? 1f : -1f;
                GameObject door = new GameObject(side == 0 ? "DoorsRight" : "DoorsLeft");
                door.transform.SetParent(body.transform, false);
                BoxCollider dc = door.AddComponent<BoxCollider>();
                dc.isTrigger = true;
                Vector3 c = cb.center - heli.transform.position + widthAxis * sgn * (halfWidth + 0.75f);
                c.y = (fb.min.y - heli.transform.position.y) + 1.25f;
                dc.center = c;
                Vector3 size = new Vector3(1.5f, 2.5f, 1.5f);
                if (lengthIsX) size.x = cockpitLen; else size.z = cockpitLen;
                dc.size = size;
                door.AddComponent<HelicopterDoors>();
            }

            // Mermiler ve zombi spawn ışını helikoptere takılmasın
            foreach (Transform t in heli.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.layer = 2; // Ignore Raycast
            }

            // --- 8) PDF: "Landing" animasyonu (5 saniyede yere iniş) ---
            if (!AssetDatabase.IsValidFolder(HeliAnimDir))
            {
                AssetDatabase.CreateFolder("Assets/TheGame/Models", "Helicopter");
            }
            string clipPath = HeliAnimDir + "/Landing.anim";
            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath) != null) AssetDatabase.DeleteAsset(clipPath);
            AnimationClip landing = new AnimationClip();
            landing.name = "Landing";
            landing.legacy = true; // PDF çevirmen notu: Animation component'i Legacy klip ister
            landing.SetCurve("Body", typeof(Transform), "localPosition.x", AnimationCurve.Constant(0f, 5f, 0f));
            landing.SetCurve("Body", typeof(Transform), "localPosition.y", AnimationCurve.EaseInOut(0f, 40f, 5f, 0f));
            landing.SetCurve("Body", typeof(Transform), "localPosition.z", AnimationCurve.Constant(0f, 5f, 0f));
            AssetDatabase.CreateAsset(landing, clipPath);

            Animation anim = heli.AddComponent<Animation>();
            anim.AddClip(landing, "Landing");
            anim.clip = landing;
            anim.playAutomatically = false;

            // --- 9) Helicopter scripti ---
            Helicopter h = heli.AddComponent<Helicopter>();
            SerializedObject hso = new SerializedObject(h);
            hso.FindProperty("_secondsToLand").floatValue = 180f;
            Transform rotor = FindChildByName(model.transform, "Rotor");
            hso.FindProperty("_rotor").objectReferenceValue = rotor;
            hso.ApplyModifiedPropertiesWithoutUndo();

            // Kapı tarafı oyuncuya baksın
            heli.transform.rotation = Quaternion.LookRotation(lengthIsX ? fwd : Vector3.Cross(Vector3.up, fwd));

            // Ekstra: iniş alanı (ağaçları temizle, "H" pisti, ışık sütunu)
            PrepareLandingZone(heli);

            EditorSceneManager.MarkSceneDirty(player.scene);
            EditorSceneManager.SaveScene(player.scene);
            AssetDatabase.SaveAssets();

            Selection.activeGameObject = heli;
            Debug.Log("<b>[Hafta 13] TAMAM.</b> Helikopter oyuncunun 30 m önüne kondu. Test için Hierarchy'de Helicopter'ı seç, " +
                      "Inspector'da 'Seconds To Land'i 10 yap. Play: geri sayım -> iniş -> kapının yanına git -> KURTULDUN.");
        }
        catch (Exception e)
        {
            Debug.LogError("[Hafta 13] Hata: " + e);
        }
    }

    // Helikopterin ineceği yeri belli eder:
    //  - 16 m içindeki ağaçları kaldırır (helikopter ağaçların arasına inmesin)
    //  - yere sarı "H" iniş pisti koyar
    //  - iniş başlayınca yanan turuncu ışık sütunu ekler (Helicopter scripti yakar)
    static void PrepareLandingZone(GameObject heli)
    {
        // 1) Ağaçları temizle
        Terrain terrain = Terrain.activeTerrain;
        if (terrain != null)
        {
            TerrainData td = terrain.terrainData;
            Vector3 tPos = terrain.transform.position;
            Vector3 c = heli.transform.position;
            float r2 = 16f * 16f;
            TreeInstance[] trees = td.treeInstances;
            System.Collections.Generic.List<TreeInstance> keep = new System.Collections.Generic.List<TreeInstance>(trees.Length);
            foreach (TreeInstance t in trees)
            {
                Vector3 tp = Vector3.Scale(t.position, td.size) + tPos;
                float dx = tp.x - c.x, dz = tp.z - c.z;
                if (dx * dx + dz * dz >= r2) keep.Add(t);
            }
            int removed = trees.Length - keep.Count;
            if (removed > 0)
            {
                Undo.RecordObject(td, "İniş alanındaki ağaçları kaldır");
                td.treeInstances = keep.ToArray();
                terrain.Flush();
                TerrainCollider tc = terrain.GetComponent<TerrainCollider>();
                if (tc != null) tc.terrainData = td;
                EditorUtility.SetDirty(td);
            }
            Debug.Log("[İniş alanı] Helikopterin çevresinden " + removed + " ağaç kaldırıldı.");
        }

        if (!AssetDatabase.IsValidFolder(HeliAnimDir))
        {
            AssetDatabase.CreateFolder("Assets/TheGame/Models", "Helicopter");
        }

        // Eski pist/ışık varsa sil (menü tekrar çalışırsa çift olmasın)
        foreach (string n in new[] { "Helipad", "Beacon" })
        {
            Transform old = heli.transform.Find(n);
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        }

        // 2) "H" iniş pisti
        string padTexPath = HeliAnimDir + "/Helipad.png";
        TextureImporter ti = AssetImporter.GetAtPath(padTexPath) as TextureImporter;
        if (ti != null)
        {
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.SaveAndReimport();
        }
        Texture2D padTex = AssetDatabase.LoadAssetAtPath<Texture2D>(padTexPath);
        Material padMat = MakeUnlitMaterial(HeliAnimDir + "/Helipad.mat", padTex, Color.white, false, true);

        GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        pad.name = "Helipad";
        UnityEngine.Object.DestroyImmediate(pad.GetComponent<Collider>());
        pad.transform.SetParent(heli.transform, false);
        pad.transform.localPosition = new Vector3(0f, 0.15f, 0f);
        pad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        pad.transform.localScale = new Vector3(14f, 14f, 1f);
        Renderer pr = pad.GetComponent<Renderer>();
        pr.sharedMaterial = padMat;
        pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        pad.layer = 2;

        // 3) Işık sütunu (80 m boyunda, yarı saydam turuncu)
        Material beamMat = MakeUnlitMaterial(HeliAnimDir + "/Beacon.mat", null, new Color(1f, 0.55f, 0f, 0.35f), true, false);
        GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        beam.name = "Beacon";
        UnityEngine.Object.DestroyImmediate(beam.GetComponent<Collider>());
        beam.transform.SetParent(heli.transform, false);
        beam.transform.localPosition = new Vector3(0f, 40f, 0f);
        beam.transform.localScale = new Vector3(1.2f, 40f, 1.2f);
        Renderer br = beam.GetComponent<Renderer>();
        br.sharedMaterial = beamMat;
        br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        beam.layer = 2;

        Helicopter h = heli.GetComponent<Helicopter>();
        if (h != null)
        {
            SerializedObject so = new SerializedObject(h);
            SerializedProperty bp = so.FindProperty("_beacon");
            if (bp != null) bp.objectReferenceValue = beam;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        AssetDatabase.SaveAssets();
        Debug.Log("[İniş alanı] 'H' iniş pisti ve ışık sütunu eklendi.");
    }

    static Material MakeUnlitMaterial(string path, Texture tex, Color color, bool transparent, bool alphaClip)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, path);
        }
        else if (sh != null)
        {
            m.shader = sh;
        }

        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Surface", transparent ? 1f : 0f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_AlphaClip", alphaClip ? 1f : 0f);
        m.SetFloat("_Cutoff", 0.5f);
        m.SetFloat("_Cull", 0f); // iki taraflı

        if (!TryUrpSetKeywords(m))
        {
            if (transparent)
            {
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
            else
            {
                m.SetOverrideTag("RenderType", alphaClip ? "TransparentCutout" : "Opaque");
                m.renderQueue = alphaClip ? (int)UnityEngine.Rendering.RenderQueue.AlphaTest : -1;
                SetKeyword(m, "_ALPHATEST_ON", alphaClip);
            }
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    static Vector3 GroundPoint(Vector3 around)
    {
        Physics.SyncTransforms();
        RaycastHit hit;
        if (Physics.Raycast(around + Vector3.up * 300f, Vector3.down, out hit, 1000f, 1 << 0, QueryTriggerInteraction.Ignore))
        {
            return hit.point;
        }
        Terrain t = Terrain.activeTerrain;
        if (t != null)
        {
            around.y = t.SampleHeight(around) + t.transform.position.y;
        }
        return around;
    }

    static Bounds WorldBounds(GameObject go)
    {
        Renderer[] rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
        Bounds b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        return b;
    }

    static Bounds RendererBoundsByName(GameObject go, string name, Bounds fallback)
    {
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
        {
            if (r.name == name) return r.bounds;
        }
        return fallback;
    }

    static Transform FindChildByName(Transform root, string name)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == name) return t;
        }
        return null;
    }

    // Eski "Standard" malzemeyi URP Lit'e çevirir (dokuları ve ayarları korur)
    static bool ConvertToUrpLit(Material m)
    {
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null || m.shader == lit) return false;

        Texture main = GetTex(m, "_MainTex");
        Color color = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
        Texture metal = GetTex(m, "_MetallicGlossMap");
        float metallic = GetFloat(m, "_Metallic", 0f);
        float gloss = GetFloat(m, "_Glossiness", 0.5f);
        float glossScale = GetFloat(m, "_GlossMapScale", 1f);
        Texture bump = GetTex(m, "_BumpMap");
        float bumpScale = GetFloat(m, "_BumpScale", 1f);
        Texture occ = GetTex(m, "_OcclusionMap");
        float occStrength = GetFloat(m, "_OcclusionStrength", 1f);
        Texture emi = GetTex(m, "_EmissionMap");
        Color emiColor = m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.black;
        bool emissionOn = m.IsKeywordEnabled("_EMISSION");
        float mode = GetFloat(m, "_Mode", 0f); // 0 opaque, 1 cutout, 2 fade, 3 transparent
        float cutoff = GetFloat(m, "_Cutoff", 0.5f);

        m.shader = lit;
        m.SetFloat("_WorkflowMode", 1f);
        m.SetTexture("_BaseMap", main);
        m.SetColor("_BaseColor", color);
        m.SetTexture("_MetallicGlossMap", metal);
        m.SetFloat("_Metallic", metallic);
        m.SetFloat("_Smoothness", metal != null ? glossScale : gloss);
        m.SetTexture("_BumpMap", bump);
        m.SetFloat("_BumpScale", bumpScale);
        m.SetTexture("_OcclusionMap", occ);
        m.SetFloat("_OcclusionStrength", occStrength);
        m.SetTexture("_EmissionMap", emi);
        m.SetColor("_EmissionColor", emissionOn ? emiColor : Color.black);

        if (mode >= 2f)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_AlphaClip", 0f);
        }
        else
        {
            m.SetFloat("_Surface", 0f);
            m.SetFloat("_AlphaClip", mode >= 1f ? 1f : 0f);
            m.SetFloat("_Cutoff", cutoff);
        }

        SetKeyword(m, "_METALLICSPECGLOSSMAP", metal != null);
        SetKeyword(m, "_NORMALMAP", bump != null);
        SetKeyword(m, "_OCCLUSIONMAP", occ != null);
        SetKeyword(m, "_EMISSION", emissionOn);

        if (!TryUrpSetKeywords(m))
        {
            // URP'nin kendi ayarlayıcısı bulunamazsa saydamlığı elle kur
            if (mode >= 2f)
            {
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetShaderPassEnabled("ShadowCaster", false);
            }
            else
            {
                m.SetOverrideTag("RenderType", "Opaque");
                m.renderQueue = -1;
                m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                SetKeyword(m, "_ALPHATEST_ON", mode >= 1f);
            }
        }

        EditorUtility.SetDirty(m);
        return true;
    }

    static bool TryUrpSetKeywords(Material m)
    {
        try
        {
            Type gui = AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetType("UnityEditor.BaseShaderGUI"))
                .FirstOrDefault(t => t != null);
            if (gui == null) return false;
            foreach (MethodInfo mi in gui.GetMethods(BindingFlags.Public | BindingFlags.Static))
            {
                if (mi.Name != "SetMaterialKeywords") continue;
                ParameterInfo[] ps = mi.GetParameters();
                if (ps.Length == 0 || ps[0].ParameterType != typeof(Material)) continue;
                object[] args = new object[ps.Length];
                args[0] = m;
                mi.Invoke(null, args);
                return true;
            }
        }
        catch (Exception)
        {
        }
        return false;
    }

    static Texture GetTex(Material m, string p) { return m.HasProperty(p) ? m.GetTexture(p) : null; }
    static float GetFloat(Material m, string p, float d) { return m.HasProperty(p) ? m.GetFloat(p) : d; }
    static void SetKeyword(Material m, string k, bool on) { if (on) m.EnableKeyword(k); else m.DisableKeyword(k); }

    // =====================================================================
    // EKSTRA: Oyuncuyu, helikopteri ve zombileri arazinin ortasına taşı
    // =====================================================================
    [MenuItem("Zombi Odev/7 - Oyuncuyu ve Helikopteri Ortaya Al")]
    public static void OrtayaAl()
    {
        try
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            Terrain terrain = Terrain.activeTerrain;
            if (player == null || terrain == null)
            {
                Debug.LogError("[Ortala] Sahnede Player ya da Terrain bulunamadı.");
                return;
            }

            TerrainData td = terrain.terrainData;
            Vector3 tPos = terrain.transform.position;
            Vector3 size = td.size;
            Vector3 center = tPos + new Vector3(size.x * 0.5f, 0f, size.z * 0.5f);
            Physics.SyncTransforms();

            // Arazinin ortasına yakın, düz, ağaçsız ve engelsiz bir yer ara.
            // Oyuncunun 30 m önünde de helikopter için düz bir yer olmalı.
            float step = Mathf.Max(5f, size.x / 60f);
            float radius = Mathf.Min(size.x, size.z) * 0.35f;
            float lowest = float.MaxValue, highest = float.MinValue;
            for (float x = -radius; x <= radius; x += step)
                for (float z = -radius; z <= radius; z += step)
                {
                    float h = terrain.SampleHeight(center + new Vector3(x, 0, z));
                    lowest = Mathf.Min(lowest, h);
                    highest = Mathf.Max(highest, h);
                }
            // En alçak yerler (kıyı / su) seçilmesin
            float minHeight = lowest + (highest - lowest) * 0.1f;

            bool found = false;
            float bestScore = float.MaxValue;
            Vector3 bestPlayer = center, bestDir = Vector3.forward;
            Vector3[] dirs = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left,
                               new Vector3(1,0,1).normalized, new Vector3(-1,0,1).normalized,
                               new Vector3(1,0,-1).normalized, new Vector3(-1,0,-1).normalized };

            for (float x = -radius; x <= radius; x += step)
            {
                for (float z = -radius; z <= radius; z += step)
                {
                    Vector3 p = center + new Vector3(x, 0, z);
                    if (!IsGoodSpot(terrain, p, minHeight, 4f)) continue;

                    foreach (Vector3 d in dirs)
                    {
                        Vector3 hp = p + d * 30f;
                        if (!IsGoodSpot(terrain, hp, minHeight, 9f)) continue;
                        if (!IsGoodSpot(terrain, p + d * 15f, minHeight, 2f)) continue; // arada da yol olsun

                        float score = new Vector2(x, z).magnitude;
                        if (score < bestScore)
                        {
                            bestScore = score;
                            bestPlayer = p;
                            bestDir = d;
                            found = true;
                        }
                        break;
                    }
                }
            }

            if (!found)
            {
                Debug.LogWarning("[Ortala] Ortada uygun düz bir yer bulunamadı, tam ortaya taşınıyor.");
            }

            // Oyuncu
            bestPlayer.y = terrain.SampleHeight(bestPlayer) + tPos.y + 0.1f;
            player.transform.position = bestPlayer;
            player.transform.rotation = Quaternion.LookRotation(bestDir);
            EditorUtility.SetDirty(player.transform);
            Debug.Log("[Ortala] Oyuncu taşındı: " + bestPlayer);

            // Helikopter (varsa): oyuncunun 30 m önü
            GameObject heli = GameObject.Find("Helicopter");
            if (heli != null)
            {
                Vector3 hp = bestPlayer + bestDir * 30f;
                hp.y = terrain.SampleHeight(hp) + tPos.y;
                // Body'nin tabanı Helicopter objesinin hizasında; yere otursun
                heli.transform.position = hp;
                bool lengthIsX = false;
                Collider bodyCol = heli.transform.Find("Body/Helicopter Collider") != null
                    ? heli.transform.Find("Body/Helicopter Collider").GetComponent<BoxCollider>() : null;
                BoxCollider bc = bodyCol as BoxCollider;
                if (bc != null) lengthIsX = bc.size.x > bc.size.z;
                heli.transform.rotation = Quaternion.LookRotation(lengthIsX ? bestDir : Vector3.Cross(Vector3.up, bestDir));
                EditorUtility.SetDirty(heli.transform);
                PrepareLandingZone(heli);
                Debug.Log("[Ortala] Helikopter taşındı: " + hp);
            }

            // Sahnedeki baştan duran zombiler: oyuncunun etrafına, 25 m uzağa
            EnemyMovement[] enemies = UnityEngine.Object.FindObjectsByType<EnemyMovement>(FindObjectsSortMode.None);
            for (int i = 0; i < enemies.Length; i++)
            {
                float ang = (i + 1) * 360f / (enemies.Length + 1) + 180f;
                Vector3 dir = Quaternion.Euler(0, ang, 0) * bestDir;
                Vector3 ep = bestPlayer + dir * 25f;
                ep.y = terrain.SampleHeight(ep) + tPos.y;
                Undo.RecordObject(enemies[i].transform, "Zombi taşı");
                enemies[i].transform.position = ep;
                EditorUtility.SetDirty(enemies[i].transform);
            }
            Debug.Log("[Ortala] " + enemies.Length + " zombi oyuncunun çevresine taşındı.");

            EditorSceneManager.MarkSceneDirty(player.scene);
            EditorSceneManager.SaveScene(player.scene);
            Selection.activeGameObject = player;
            if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.FrameSelected();

            Debug.Log("<b>[Ortala] TAMAM.</b> Yeri beğenmezsen Scene penceresinde Capsule ve Helicopter'ı elle taşıyabilirsin.");
        }
        catch (Exception e)
        {
            Debug.LogError("[Ortala] Hata: " + e);
        }
    }

    // Düz mü, çok alçakta mı (su/kıyı), yakınında ağaç ya da başka bir obje var mı?
    static bool IsGoodSpot(Terrain terrain, Vector3 p, float minHeight, float clearRadius)
    {
        TerrainData td = terrain.terrainData;
        Vector3 tPos = terrain.transform.position;
        float nx = (p.x - tPos.x) / td.size.x;
        float nz = (p.z - tPos.z) / td.size.z;
        if (nx < 0.05f || nx > 0.95f || nz < 0.05f || nz > 0.95f) return false;

        float h = terrain.SampleHeight(p);
        if (h < minHeight) return false;
        if (td.GetSteepness(nx, nz) > 12f) return false;

        // Etrafı da düz olsun (helikopter eğik durmasın)
        float r = clearRadius;
        if (Mathf.Abs(terrain.SampleHeight(p + new Vector3(r, 0, 0)) - h) > 1.5f) return false;
        if (Mathf.Abs(terrain.SampleHeight(p + new Vector3(-r, 0, 0)) - h) > 1.5f) return false;
        if (Mathf.Abs(terrain.SampleHeight(p + new Vector3(0, 0, r)) - h) > 1.5f) return false;
        if (Mathf.Abs(terrain.SampleHeight(p + new Vector3(0, 0, -r)) - h) > 1.5f) return false;

        // Ağaç var mı
        float r2 = (clearRadius + 2f) * (clearRadius + 2f);
        foreach (TreeInstance tree in td.treeInstances)
        {
            Vector3 tp = Vector3.Scale(tree.position, td.size) + tPos;
            float dx = tp.x - p.x, dz = tp.z - p.z;
            if (dx * dx + dz * dz < r2) return false;
        }

        // Kaya / bina gibi collider'lı başka obje var mı (arazi, oyuncu, zombi, helikopter hariç)
        Vector3 c = new Vector3(p.x, h + tPos.y + 1.5f, p.z);
        foreach (Collider col in Physics.OverlapSphere(c, clearRadius, ~0, QueryTriggerInteraction.Ignore))
        {
            if (col is TerrainCollider) continue;
            Transform root = col.transform.root;
            if (root.CompareTag("Player")) continue;
            if (root.GetComponent<EnemyMovement>() != null) continue;
            if (root.name == "Helicopter") continue;
            return false;
        }
        return true;
    }

    // =====================================================================
    // EKSTRA: Askerin (Swat) kıyafet texture'ları
    // PDF: "Player isimli kaplamayı (texture) materyale sürükleyin" adımı.
    // Mixamo modelinde resimler FBX'in içine gömülü; onları dışarı çıkarıp
    // URP Lit materyallere bağlıyoruz.
    // =====================================================================
    [MenuItem("Zombi Odev/3 - Asker Kiyafetini Duzelt")]
    public static void AskerKiyafeti()
    {
        try
        {
            ModelImporter imp = (ModelImporter)AssetImporter.GetAtPath(SwatModelPath);
            string parent = ModelsDir.TrimEnd('/');
            string texDir = parent + "/SwatTextures";
            string matDir = parent + "/SwatMaterials";
            if (!AssetDatabase.IsValidFolder(texDir)) AssetDatabase.CreateFolder(parent, "SwatTextures");
            if (!AssetDatabase.IsValidFolder(matDir)) AssetDatabase.CreateFolder(parent, "SwatMaterials");

            // 1) Gömülü resimleri dışarı çıkar
            if (!imp.ExtractTextures(texDir))
            {
                Debug.LogWarning("[Asker] Texture'lar çıkarılamadı (zaten çıkarılmış olabilir).");
            }
            AssetDatabase.Refresh();

            // Normal map'leri "Normal map" olarak işaretle
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { texDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.ToLowerInvariant().Contains("normal"))
                {
                    TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (ti != null && ti.textureType != TextureImporterType.NormalMap)
                    {
                        ti.textureType = TextureImporterType.NormalMap;
                        ti.SaveAndReimport();
                    }
                }
            }
            imp.SaveAndReimport();

            // 2) Materyalleri FBX'in dışına çıkar ki düzenleyebilelim
            Material[] embedded = AssetDatabase.LoadAllAssetsAtPath(SwatModelPath).OfType<Material>().ToArray();
            foreach (Material m in embedded)
            {
                string safe = string.Join("_", m.name.Split(System.IO.Path.GetInvalidFileNameChars()));
                string dst = matDir + "/" + safe + ".mat";
                if (AssetDatabase.LoadAssetAtPath<Material>(dst) != null) continue;
                string err = AssetDatabase.ExtractAsset(m, dst);
                if (!string.IsNullOrEmpty(err)) Debug.LogWarning("[Asker] " + err);
            }
            AssetDatabase.WriteImportSettingsIfDirty(SwatModelPath);
            AssetDatabase.ImportAsset(SwatModelPath, ImportAssetOptions.ForceUpdate);

            // 3) Materyallere doğru resimleri ver (URP Lit)
            Texture2D[] texs = AssetDatabase.FindAssets("t:Texture2D", new[] { texDir })
                .Select(g => AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(t => t != null).ToArray();
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");

            int count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { matDir }))
            {
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (mat == null) continue;

                string key = mat.name.ToLowerInvariant().Contains("head") ? "head" : "body";
                Texture2D diffuse = texs.FirstOrDefault(t => t.name.ToLowerInvariant().Contains(key) && t.name.ToLowerInvariant().Contains("diffuse"));
                Texture2D normal = texs.FirstOrDefault(t => t.name.ToLowerInvariant().Contains(key) && t.name.ToLowerInvariant().Contains("normal"));

                if (lit != null) mat.shader = lit;
                mat.SetColor("_BaseColor", Color.white);
                mat.SetColor("_Color", Color.white);
                if (diffuse != null)
                {
                    mat.SetTexture("_BaseMap", diffuse);
                    mat.SetTexture("_MainTex", diffuse);
                }
                if (normal != null)
                {
                    mat.SetTexture("_BumpMap", normal);
                    mat.EnableKeyword("_NORMALMAP");
                }
                // Beyaz parlamayı kapat
                mat.SetColor("_EmissionColor", Color.black);
                mat.DisableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
                mat.SetFloat("_Metallic", 0f);
                mat.SetFloat("_Smoothness", 0.25f);
                EditorUtility.SetDirty(mat);

                Debug.Log("[Asker] " + mat.name + " -> " + (diffuse != null ? diffuse.name : "RESİM BULUNAMADI"));
                count++;
            }

            AssetDatabase.SaveAssets();
            Debug.Log("<b>[Asker] TAMAM.</b> " + count + " materyal düzeltildi. Asker artık renkli görünmeli.");
        }
        catch (Exception e)
        {
            Debug.LogError("[Asker] Hata: " + e);
        }
    }

    // =====================================================================
    // HAFTA 10: Ragdoll Sistemi
    // =====================================================================
    [MenuItem("Zombi Odev/2 - Hafta 10 Ragdoll Kur")]
    public static void Hafta10()
    {
        try
        {
            // --- 1) Layer'lar: 8 = Ragdoll, 9 = Character ---
            if (!SetupLayers()) return;

            // --- 2) Layer Collision Matrix: Ragdoll x Character çarpışmasın ---
            SetupCollisionMatrix();

            // --- 3) Zombi (Enemy prefab) ---
            bool zombieOk;
            GameObject root = PrefabUtility.LoadPrefabContents(EnemyPrefabPath);
            try
            {
                zombieOk = SetupCharacterRagdoll(root, "Zombi");
                if (zombieOk) PrefabUtility.SaveAsPrefabAsset(root, EnemyPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            // --- 4) Oyuncu (sahnedeki Player tag'li obje = Capsule) ---
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
            {
                Debug.LogError("[Hafta 10] Sahnede 'Player' tag'li obje yok. SampleScene açık mı?");
                return;
            }
            bool playerOk = SetupCharacterRagdoll(player, "Oyuncu");
            if (player.GetComponent<Health>() == null)
            {
                player.AddComponent<Health>();
                Debug.Log("[Hafta 10] Oyuncuya Health eklendi.");
            }

            EditorSceneManager.MarkSceneDirty(player.scene);
            EditorSceneManager.SaveScene(player.scene);
            AssetDatabase.SaveAssets();

            if (!zombieOk || !playerOk)
            {
                Debug.LogWarning("<b>[Hafta 10] YARIM KALDI.</b> " + (zombieOk ? "" : "Zombi ") + (playerOk ? "" : "Oyuncu ") +
                                 "için ragdoll'u elle oluşturup menüyü tekrar çalıştır.");
                return;
            }

            Debug.Log("<b>[Hafta 10] TAMAM.</b> Play'e bas, zombi öldür. Oyuncuyu test etmek için: Play modunda Capsule'u seç, " +
                      "Inspector'da Health'e sağ tıkla -> 'Test: Hemen Öldür'.");
        }
        catch (Exception e)
        {
            Debug.LogError("[Hafta 10] Hata: " + e);
        }
    }

    static bool SetupLayers()
    {
        UnityEngine.Object tagManager = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0];
        SerializedObject so = new SerializedObject(tagManager);
        SerializedProperty layers = so.FindProperty("layers");

        if (!SetLayerName(layers, RagdollLayer, "Ragdoll")) return false;
        if (!SetLayerName(layers, CharacterLayer, "Character")) return false;

        so.ApplyModifiedPropertiesWithoutUndo();
        Debug.Log("[Hafta 10] Layer'lar hazır: 8 = Ragdoll, 9 = Character.");
        return true;
    }

    static bool SetLayerName(SerializedProperty layers, int index, string name)
    {
        SerializedProperty p = layers.GetArrayElementAtIndex(index);
        if (!string.IsNullOrEmpty(p.stringValue) && p.stringValue != name)
        {
            Debug.LogError("[Hafta 10] User Layer " + index + " zaten '" + p.stringValue + "' olarak kullanılıyor. " +
                           "Edit > Project Settings > Tags and Layers'tan boşalt ve tekrar dene.");
            return false;
        }
        p.stringValue = name;
        return true;
    }

    static void SetupCollisionMatrix()
    {
        Physics.IgnoreLayerCollision(RagdollLayer, CharacterLayer, true);

        // Ayarın projeye kaydedildiğinden emin olmak için dosyaya da yazıyoruz
        UnityEngine.Object[] dyn = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/DynamicsManager.asset");
        if (dyn != null && dyn.Length > 0)
        {
            SerializedObject so = new SerializedObject(dyn[0]);
            SerializedProperty matrix = so.FindProperty("m_LayerCollisionMatrix");
            if (matrix != null && matrix.isArray && matrix.arraySize > CharacterLayer)
            {
                SerializedProperty r = matrix.GetArrayElementAtIndex(RagdollLayer);
                SerializedProperty c = matrix.GetArrayElementAtIndex(CharacterLayer);
                r.uintValue = r.uintValue & ~(1u << CharacterLayer);
                c.uintValue = c.uintValue & ~(1u << RagdollLayer);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
        Debug.Log("[Hafta 10] Layer Collision Matrix: Ragdoll ile Character artık çarpışmıyor.");
    }

    // Ragdoll Wizard'ı çalıştırır, layer'ları ayarlar, Ragdoll scriptini ekler.
    static bool SetupCharacterRagdoll(GameObject root, string label)
    {
        Animator anim = root.GetComponentInChildren<Animator>();
        if (anim == null || !anim.isHuman)
        {
            Debug.LogError("[Hafta 10] " + label + ": Humanoid Animator bulunamadı.");
            return false;
        }

        bool hasRagdoll = anim.GetComponentsInChildren<CharacterJoint>(true).Length > 0;
        if (hasRagdoll)
        {
            Debug.Log("[Hafta 10] " + label + ": ragdoll zaten var (elle oluşturulmuş), wizard atlanıyor.");
        }
        else if (!RunRagdollWizard(anim, label))
        {
            Debug.LogWarning("[Hafta 10] " + label + ": Ragdoll otomatik oluşturulamadı. " +
                             "Ragdoll'u GameObject > 3D Object > Ragdoll... ile ELLE oluştur, sonra bu menüyü tekrar çalıştır.");
            return false;
        }

        // 3D model ve tüm kemikleri -> Ragdoll layer'ı ("Yes, change children")
        foreach (Transform t in anim.GetComponentsInChildren<Transform>(true))
        {
            t.gameObject.layer = RagdollLayer;
        }
        // Character Controller'ı tutan parent -> Character layer'ı ("No, this object only")
        root.layer = CharacterLayer;

        if (root.GetComponent<Ragdoll>() == null)
        {
            root.AddComponent<Ragdoll>();
        }

        Debug.Log("[Hafta 10] " + label + ": ragdoll oluşturuldu, layer'lar ayarlandı, Ragdoll scripti eklendi.");
        return true;
    }

    static bool RunRagdollWizard(Animator anim, string label)
    {
        // Unity'nin GameObject > 3D Object > Ragdoll... penceresinin arkasındaki sınıf
        Type wizardType = AppDomain.CurrentDomain.GetAssemblies()
            .Select(a => a.GetType("UnityEditor.RagdollBuilder"))
            .FirstOrDefault(t => t != null);
        if (wizardType == null) return false;

        object wizard = null;
        try
        {
            if (typeof(ScriptableObject).IsAssignableFrom(wizardType) && !wizardType.IsAbstract)
            {
                // Bazı Unity sürümlerinde bu da hata verir; o zaman aşağıda yakalanır
                wizard = ScriptableObject.CreateInstance(wizardType);
            }
            if (wizard == null && !wizardType.IsAbstract && wizardType.GetConstructor(
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null) != null)
            {
                wizard = Activator.CreateInstance(wizardType, true);
            }
        }
        catch (Exception)
        {
            wizard = null;
        }
        if (wizard == null) return false;

        try
        {
            Transform spine = anim.GetBoneTransform(HumanBodyBones.Chest);
            if (spine == null) spine = anim.GetBoneTransform(HumanBodyBones.Spine);

            bool ok =
                SetField(wizard, "pelvis", anim.GetBoneTransform(HumanBodyBones.Hips)) &
                SetField(wizard, "leftHips", anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg)) &
                SetField(wizard, "leftKnee", anim.GetBoneTransform(HumanBodyBones.LeftLowerLeg)) &
                SetField(wizard, "leftFoot", anim.GetBoneTransform(HumanBodyBones.LeftFoot)) &
                SetField(wizard, "rightHips", anim.GetBoneTransform(HumanBodyBones.RightUpperLeg)) &
                SetField(wizard, "rightKnee", anim.GetBoneTransform(HumanBodyBones.RightLowerLeg)) &
                SetField(wizard, "rightFoot", anim.GetBoneTransform(HumanBodyBones.RightFoot)) &
                SetField(wizard, "leftArm", anim.GetBoneTransform(HumanBodyBones.LeftUpperArm)) &
                SetField(wizard, "leftElbow", anim.GetBoneTransform(HumanBodyBones.LeftLowerArm)) &
                SetField(wizard, "rightArm", anim.GetBoneTransform(HumanBodyBones.RightUpperArm)) &
                SetField(wizard, "rightElbow", anim.GetBoneTransform(HumanBodyBones.RightLowerArm)) &
                SetField(wizard, "middleSpine", spine) &
                SetField(wizard, "head", anim.GetBoneTransform(HumanBodyBones.Head));
            SetField(wizard, "totalMass", 20f);
            SetField(wizard, "strength", 0f);
            if (!ok) return false;

            TryInvoke(wizard, "OnWizardUpdate");
            if (!TryInvoke(wizard, "OnWizardCreate")) return false;

            return anim.GetComponentsInChildren<CharacterJoint>(true).Length > 0;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Hafta 10] " + label + " otomatik ragdoll denemesi başarısız: " + e.Message);
            return false;
        }
        finally
        {
            UnityEngine.Object uo = wizard as UnityEngine.Object;
            if (uo != null) UnityEngine.Object.DestroyImmediate(uo);
        }
    }

    static bool SetField(object target, string name, object value)
    {
        FieldInfo f = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (f == null) return false;
        f.SetValue(target, value);
        return true;
    }

    static bool TryInvoke(object target, string method)
    {
        MethodInfo m = target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            null, Type.EmptyTypes, null);
        if (m == null) return false;
        m.Invoke(target, null);
        return true;
    }
}
