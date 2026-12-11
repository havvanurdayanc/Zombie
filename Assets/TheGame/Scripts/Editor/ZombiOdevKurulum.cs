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
