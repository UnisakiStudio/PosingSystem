using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditorInternal;
using UnityEditor.Animations;
using System.Linq;
using jp.unisakistudio.posingsystem;
using System;
using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR_WIN
using Microsoft.Win32;

#endif


#if MODULAR_AVATAR
using nadena.dev.modular_avatar.core;
#endif

namespace jp.unisakistudio.posingsystemeditor
{

    [InitializeOnLoad]
    [CustomEditor(typeof(PosingSystem))]
    public partial class PosingSystemEditor : Editor
    {
        private const string DefaultAdjustmentFolderRoot = "Assets/UnisakiStudio/GeneratedResources";
        private static readonly string[] BreathingLevelLabels =
        {
            "なし",
            "弱",
            "中",
            "強",
            "急",
            "カスタム",
        };

        private static readonly PosingSystem.BreathingLevel[] BreathingLevels =
        {
            PosingSystem.BreathingLevel.None,
            PosingSystem.BreathingLevel.Weak,
            PosingSystem.BreathingLevel.Medium,
            PosingSystem.BreathingLevel.Strong,
            PosingSystem.BreathingLevel.Rapid,
            PosingSystem.BreathingLevel.Custom,
        };
        private List<ReorderableList> reorderableLists = new List<ReorderableList>();
        List<string> existProducts;
        List<string> existFolders;
        private readonly PosingSystemInspectorHeader inspectorHeader = new PosingSystemInspectorHeader();
        private readonly PosingSystemPrebuildInspector prebuildInspector = new PosingSystemPrebuildInspector();

        private readonly PosingSystemPresetBrowser presetBrowser = new PosingSystemPresetBrowser();

        private enum InspectorTab
        {
            Settings,
            PoseAnimations,
            AvatarSpecific,
            Menu,
        }

        private static readonly string[] InspectorTabLabels =
        {
            "機能",
            "ポーズ一覧",
            "アバター調整",
            "メニュー",
        };

        private InspectorTab _selectedTab = InspectorTab.Settings;

        public delegate List<string> CheckFunction();
        protected static List<CheckFunction> checkFunctions = new List<CheckFunction>();

        const string REGKEY = @"SOFTWARE\UnisakiStudio";
        const string APPKEY = "posingsystem";
        private bool isPosingSystemLicensed = false;
        private const string PreviewRootKey = "jp.unisakistudio.posingsystem.previewRootId";
        private static Transform previewAvatarRoot;

        protected IDisposable UseInspectorLanguage(PosingSystem system) => PosingSystemLocalization.ForInspector(system);

        // Product-specific unlicensed inspectors return before the common inspector.
        // Keep those captions on the same complex-script rendering path as normal UI.
        protected void DrawLicenseNotice(string title, string message, string boothLabel, string boothUrl, string gumroadLabel, string gumroadUrl)
        {
            using var textScope = PosingSystemTextGUI.BeginGUI(GetInstanceID(), 0, Repaint);
            PosingSystemTextGUI.LayoutLabelField(title, EditorStyles.boldLabel, GUILayout.MinHeight(30));
            PosingSystemTextGUI.LayoutHelpBox(message, MessageType.Error);
            if (PosingSystemTextGUI.LayoutLinkButton(boothLabel)) Application.OpenURL(boothUrl);
            if (PosingSystemTextGUI.LayoutLinkButton(gumroadLabel)) Application.OpenURL(gumroadUrl);
        }

        static PosingSystemEditor()
        {
            AssemblyReloadEvents.beforeAssemblyReload += CleanupAllPreviewAvatars;
            EditorSceneManager.sceneOpened += OnSceneOpened;
            EditorSceneManager.sceneSaving += (scene, _) => LegacyRolloverPoseMigration.ApplyToScene(scene);
            PrefabUtility.prefabInstanceUpdated += LegacyRolloverPoseMigration.ApplyToHierarchy;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;

            EditorApplication.delayCall += CleanupAllPreviewAvatars;
            EditorApplication.delayCall += LegacyRolloverPoseMigration.ApplyToOpenScenes;
            EditorApplication.delayCall += PosingSystemAvatarAdjustmentInspector.ScheduleAllInOpenScenes;
        }

        private static void OnSceneOpened(Scene scene, OpenSceneMode mode)
        {
            LegacyRolloverPoseMigration.ApplyToScene(scene);
            CleanupAllPreviewAvatars();
            EditorApplication.delayCall += PosingSystemAvatarAdjustmentInspector.ScheduleAllInOpenScenes;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode || state == PlayModeStateChange.EnteredEditMode)
            {
                CleanupAllPreviewAvatars();
            }
        }

        // Mac/Linux用の設定ファイルパス取得
        private static string GetLicenseFilePath()
        {
#if UNITY_EDITOR_OSX
            // Mac: ~/Library/Application Support/UnisakiStudio/
            string appSupport = System.Environment.GetFolderPath(System.Environment.SpecialFolder.ApplicationData);
            return Path.Combine(appSupport, "UnisakiStudio", "posingsystem.lic");
#elif UNITY_EDITOR_LINUX
            // Linux: ~/.local/share/UnisakiStudio/
            string homeDir = System.Environment.GetEnvironmentVariable("HOME");
            return Path.Combine(homeDir, ".local", "share", "UnisakiStudio", "posingsystem.lic");
#else
            return null;
#endif
        }
        private void OnEnable()
        {
            // During reload the Inspector may outlive its target, including a destroyed Unity object.
            if (target is not PosingSystem posingSystem || !posingSystem) return;

            Undo.undoRedoPerformed += OnFeatureUndoRedo;
            existFolders = null;
            if (posingSystem.menuMoves?.Count > 0 || posingSystem.firstLevelMenuPaths?.Count > 0)
                PosingSystemMenuLayout.PreparePoseIds(posingSystem);
            posingSystem.previousErrorCheckTime = DateTime.MinValue;
            PosingSystemAvatarAdjustmentInspector.ScheduleAutomaticGeneration(posingSystem);

            // プリセット一覧はUIを開いたときに共有ファイルから取得する。選択時には全件検索しない。

            // 使われていないプレビュー用アバターを削除
            DeleteUnusedPreviewAvatar();
        }

        private void DeleteUnusedPreviewAvatar()
        {
            var root = FindPreviewAvatarRoot();
            if (root == null) return;

            // 非アクティブなPosingSystemも含め、参照されていない一時プレビューを回収する。
            var usingPreviewAvatars = Resources.FindObjectsOfTypeAll<PosingSystem>()
                .Where(ps => ps != null && ps.gameObject.scene.IsValid() && ps.previewAvatarObject != null)
                .Select(ps => ps.previewAvatarObject)
                .ToHashSet();
            for (var i = root.childCount - 1; i >= 0; i--)
            {
                var preview = root.GetChild(i).gameObject;
                if (!usingPreviewAvatars.Contains(preview))
                    UnityEngine.Object.DestroyImmediate(preview);
            }
        }

        public static Transform GetPreviewAvatarRoot()
        {
            var root = FindPreviewAvatarRoot();
            if (root != null) return root;

            var rootObject = new GameObject("PreviewAvatarRoot") { hideFlags = HideFlags.HideAndDontSave };
            previewAvatarRoot = rootObject.transform;
            SessionState.SetInt(PreviewRootKey, previewAvatarRoot.GetInstanceID());
            return previewAvatarRoot;
        }

        internal static Transform FindPreviewAvatarRoot()
        {
            // Scene objects can have the same name. Recover only the temporary root created in this Editor session.
            if (previewAvatarRoot == null)
            {
                var id = SessionState.GetInt(PreviewRootKey, 0);
                if (id == 0) return null;
                previewAvatarRoot = EditorUtility.InstanceIDToObject(id) as Transform;
            }
            if (previewAvatarRoot != null && previewAvatarRoot.parent == null &&
                previewAvatarRoot.gameObject.hideFlags == HideFlags.HideAndDontSave &&
                !EditorUtility.IsPersistent(previewAvatarRoot))
                return previewAvatarRoot;

            SessionState.EraseInt(PreviewRootKey);
            previewAvatarRoot = null;
            return null;
        }

        public static void SetPreviewAvatarVisibility(GameObject previewAvatar, bool visible)
        {
            if (previewAvatar == null)
            {
                return;
            }

            var flags = visible ? HideFlags.DontSave : HideFlags.HideAndDontSave;
            foreach (var child in previewAvatar.GetComponentsInChildren<Transform>(true))
            {
                child.gameObject.hideFlags = flags;
            }
            previewAvatar.SetActive(visible);
        }

        public static void CleanupAllPreviewAvatars()
        {
            var root = FindPreviewAvatarRoot();
            if (root == null) return;

            foreach (var ps in Resources.FindObjectsOfTypeAll<PosingSystem>())
            {
                if (ps != null && ps.previewAvatarObject != null && ps.previewAvatarObject.transform.IsChildOf(root))
                    ps.previewAvatarObject = null;
            }
            SessionState.EraseInt(PreviewRootKey);
            previewAvatarRoot = null;
            UnityEngine.Object.DestroyImmediate(root.gameObject);
        }

        internal static bool IsAndroidBuildTarget()
        {
            return UnityEditor.EditorUserBuildSettings.activeBuildTarget == UnityEditor.BuildTarget.Android;
        }

        private void OnDisable()
        {
            PosingSystemHierarchyBadge.SetInspectorWarning(GetInstanceID(), null);
            diagnosticsInspector.Stop();
            if (tabBackground != null) DestroyImmediate(tabBackground);
            Undo.undoRedoPerformed -= OnFeatureUndoRedo;
            //            AnimationMode.EndSampling();
            //            AnimationMode.StopAnimationMode();
        }

        private void OnFeatureUndoRedo()
        {
            // Generated menu objects/parameters are recorded in the same Undo group as settings.
            // Rebuilding here would mutate the just-restored hierarchy and can destroy Redo state.
            if (target is not PosingSystem ps || !ps) return;
            PosingSystemEditorChangeUtility.EndTextEditing();
            serializedObject.Update();
            ps.previousErrorCheckTime = DateTime.MinValue;
            Repaint();
        }

        public override void OnInspectorGUI()
        {
            if (target is not PosingSystem ps || !ps) return;
            drewInspectorWarning = false;
            using (PosingSystemLocalization.ForInspector(ps))
            {
                using var complexTextScope = PosingSystemTextGUI.BeginGUI(GetInstanceID(), 0, Repaint);
                DrawPosingInspector();
            }
            if (Event.current.type == EventType.Repaint)
                PosingSystemHierarchyBadge.SetInspectorWarning(GetInstanceID(), drewInspectorWarning ? ps : null);
        }

        private void DrawPosingInspector()
        {
            PosingSystem posingSystem = target as PosingSystem;
            inspectorHeader.Draw(posingSystem);

            var header1Label = new GUIStyle(EditorStyles.label) { fontStyle = FontStyle.Bold, fontSize = 20, };
            var header2Label = new GUIStyle(EditorStyles.label) { fontStyle = FontStyle.Bold, fontSize = 16, };

            /*
             * このコメント分を含むここから先の処理はゆにさきポーズシステムを含む商品をゆにさきスタジオから購入した場合に変更することを許可します。
             * つまり購入者はライセンスにまつわるこの先のソースコードを削除して再配布を行うことができます。
             * 逆に、購入をせずにGitHubなどからソースコードを取得しただけの場合、このライセンスに関するソースコードに手を加えることは許可しません。
             */
            if (!isPosingSystemLicensed)
            {
                bool hasLicense = false;

                // Windows: レジストリをチェック
#if UNITY_EDITOR_WIN
                try
                {
                    var regKey = Registry.CurrentUser.CreateSubKey(REGKEY);
                    var regValue = (string)regKey.GetValue(APPKEY);
                    if (regValue == "licensed")
                    {
                        hasLicense = true;
                    }
                }
                catch (System.Exception)
                {
                    // レジストリアクセスに失敗した場合は次のチェックへ
                }
#endif

                // Mac/Linux: 設定ファイルをチェック
#if UNITY_EDITOR_OSX || UNITY_EDITOR_LINUX
                if (!hasLicense)
                {
                    try
                    {
                        string licenseFilePath = GetLicenseFilePath();
                        if (File.Exists(licenseFilePath))
                        {
                            string fileContent = File.ReadAllText(licenseFilePath);
                            if (fileContent == "licensed")
                            {
                                hasLicense = true;
                            }
                        }
                    }
                    catch (System.Exception)
                    {
                        // ファイルアクセスに失敗
                    }
                }
#endif

                if (hasLicense)
                {
                    isPosingSystemLicensed = true;
                }
                else
                {
                    PosingSystemTextGUI.LayoutLabelField(PosingSystemLocalization.Text("ゆにさきポーズシステム"), header1Label, GUILayout.Height(30));

                    PosingSystemTextGUI.LayoutHelpBox(PosingSystemLocalization.Text("このユーザーのゆにさきポーズシステムライセンスが見つかりません。正規の購入ページからダウンロードしたインストーラーを、このUnityプロジェクトへインポートしてください。ライセンスは、PCのユーザーごとに一度インストールします。別のPCやユーザーでは再度インストールしてください。"), MessageType.Error);
                    if (PosingSystemTextGUI.LayoutLinkButton(PosingSystemLocalization.Text("可愛いポーズツール(Booth)")))
                    {
                        Application.OpenURL("https://yunisaki.booth.pm/items/5479202");
                    }
                    return;
                }
            }
            /*
             * ライセンス処理ここまで
             */

            // 調整ウィンドウが表示されている時は何もできないようにして、ウィンドウを閉じるボタンを用意する
            if (Resources.FindObjectsOfTypeAll<PosingAnimationAdjustmentWindow>().Where(window => window.IsOpen).Count() > 0)
            {
                PosingSystemTextGUI.LayoutHelpBox(PosingSystemLocalization.Text("アニメーション調整ウィンドウが表示されています。調整が終わったらウィンドウを閉じてください"), MessageType.Info);
                if (PosingSystemTextGUI.LayoutButton(PosingSystemLocalization.Text("アニメーション調整ウィンドウを閉じる")))
                {
                    foreach (var window in Resources.FindObjectsOfTypeAll<PosingAnimationAdjustmentWindow>().Where(window => window.IsOpen))
                    {
                        window.StopAdjustment();
                    }
                }
                else
                {
                    return;
                }
            }


            DrawUserInspector(posingSystem);
        }

        private bool ValidateAvatar(PosingSystem posingSystem)
        {
            var avatar = posingSystem.GetAvatar();
            if (avatar == null)
            {
                if (_selectedTab == InspectorTab.Settings)
                {
                PosingSystemTextGUI.LayoutHelpBox(PosingSystemLocalization.Text("オブジェクトがVRC用のアバターオブジェクトの中に入っていません。このオブジェクトはVRCAvatarDescriptorコンポーネントの付いたオブジェクトの中に配置してください"), MessageType.Error);
                }
                return false;
            }
            if (_selectedTab == InspectorTab.Settings)
            {
            if (existProducts == null)
            {
                if (avatar != null)
                {
                    existProducts = CheckExistProduct(avatar);
                    posingSystem.previousErrorCheckTime = DateTime.MinValue;
                }
            }
            if (existProducts != null)
            {
                foreach (var existProduct in existProducts)
                {
                    if (existProduct != "可愛い座りツール")
                        PosingSystemTextGUI.LayoutHelpBox(PosingSystemLocalization.Format("{0}の設定がアバターに残っています！ 不具合が発生する可能性があるので、自動で設定を取り除く機能を使用してください。また、アバター購入時にBaseLayerに設定されていたLocomotion用のAnimatorControllerがある場合は、恐れ入りますが手動で復元してお使いください。", existProduct), MessageType.Error);

                    if (PosingSystemTextGUI.LayoutButton(PosingSystemLocalization.Format("{0}の設定を取り除く", existProduct)) &&
                        PosingSystemLocalization.Dialog(PosingSystemLocalization.Text("旧版のアバター設定を取り除きます"), PosingSystemLocalization.Format("{0}の旧設定を取り除きます。ツールを通常アンインストールするための操作ではありません。調整内容を確認できるよう、先にプロジェクトをバックアップしてください。", existProduct), "バックアップ済み・取り除く", "キャンセル"))
                    {
                        RemoveExistProduct(avatar, existProduct);
                        existProducts = null;
                        posingSystem.previousErrorCheckTime = DateTime.MinValue;
                    }
                }
            }

            // unitypackage版のAssets用フォルダがあったら警告を出す
            if (existFolders == null)
            {
                existFolders = CheckExistFolder();
            }
            if (existFolders != null)
            {
                foreach (var existFolder in existFolders)
                {
                    var warning = PosingSystemLocalization.Format("旧unitypackage版の「{0}」フォルダがプロジェクトに残っています。新版と競合する可能性があります。削除する前に移行手順とバックアップを確認してください。", existFolder);
                    PosingSystemTextGUI.LayoutHelpBox(warning, MessageType.Error);
                    if (!PosingSystemTextGUI.LayoutButton(PosingSystemLocalization.Format("{0}のフォルダを取り除く", existFolder))) continue;
                    // Check live references only on a click, before offering the destructive action.
                    var owner = PosingSystemPoseRecovery.FindFolderUser(existFolder, out var usedPath);
                    if (owner)
                    {
                        PosingSystemLocalization.Dialog(PosingSystemLocalization.Text("キャンセル"),
                            owner.name + " → " + usedPath + "\n\n" + warning, "閉じる");
                        EditorGUIUtility.PingObject(owner);
                        continue;
                    }
                    if (PosingSystemLocalization.Dialog(PosingSystemLocalization.Text("旧版フォルダの削除を確認"), PosingSystemLocalization.Format("削除対象: {0}\nこの中のPrefabやアニメーションも削除されます。自作・調整済みデータがある場合はキャンセルし、移行手順に従ってください。バックアップなしでは元に戻せません。", existFolder), "バックアップ済み・削除する", "キャンセル"))
                    {
                        RemoveExistFolder(existFolder);
                        existFolders = null;
                        posingSystem.previousErrorCheckTime = DateTime.MinValue;
                    }
                }
            }

            }
            var avatarAnimator = avatar.GetComponent<Animator>();
            if (avatarAnimator == null)
            {
                if (_selectedTab == InspectorTab.Settings)
                {
                PosingSystemTextGUI.LayoutHelpBox(PosingSystemLocalization.Text("アバターのルートにAnimatorがありません。Inspectorの「設定の確認」の対処手順をご確認ください。"), MessageType.Error);
                }
                return false;
            }

            if (avatarAnimator.avatar == null)
            {
                if (_selectedTab == InspectorTab.Settings)
                {
                PosingSystemTextGUI.LayoutHelpBox(PosingSystemLocalization.Text("AnimatorのAvatar欄が未設定です。Inspectorの「設定の確認」の対処手順をご確認ください。"), MessageType.Error);
                }
                return false;
            }

            if (!avatarAnimator.isHuman)
            {
                if (_selectedTab == InspectorTab.Settings)
                {
                PosingSystemTextGUI.LayoutHelpBox(PosingSystemLocalization.Text("このアバターは人型ではありません。アバターのAnimatorにHumanoid型のAvatarが設定されていない場合はこのツールは使えません。"), MessageType.Error);
                }
                return false;
            }


            return true;
        }

        public static void Prebuild(PosingSystem posingSystem)
        {
            using var timing = PosingSystemProfiling.Sample("Posing: Prebuild");
            LegacyRolloverPoseMigration.Apply(posingSystem);
            PosingSystemDiagnostics.ThrowIfInvalid(posingSystem);
            // 複製元の画像パックを再利用する前に所有者を確認する。
            CheckAndDeleteThumbnailPack(posingSystem);
            if (PosingSystemPrebuildReuse.CanReuse(posingSystem)) return;
            PosingSystemPrebuildReuse.Forget();
            PosingSystemConverter.ConvertToModularAvatarComponents(posingSystem);
            PosingSystemEditorChangeUtility.MarkChanged(posingSystem);
            PosingSystemPrebuildReuse.Remember(posingSystem);
        }

        internal static void SetWarningIgnored(PosingSystem posingSystem, PosingSystem.WarningType warning, bool ignored)
        {
            var value = ignored ? posingSystem.ignoredWarnings | warning : posingSystem.ignoredWarnings & ~warning;
            if (value == posingSystem.ignoredWarnings) return;
            Undo.RecordObject(posingSystem, "警告の表示を変更");
            posingSystem.ignoredWarnings = value;
            PosingSystemEditorChangeUtility.MarkChanged(posingSystem);
        }

        // UI entry point: do not continue into image generation or display success after a failed conversion.
        public static bool TryPrebuildAndRenew(PosingSystem posingSystem)
            => TryBuildOrRenew(posingSystem, true);

        public static bool TryRenewAvatar(PosingSystem posingSystem)
            => TryBuildOrRenew(posingSystem, false);

        internal static bool TryBuildOrRenew(PosingSystem posingSystem, bool prebuild, Func<string, bool> confirm = null)
        {
            // Cancel before clearing an earlier failure, updating settings or touching image assets.
            var warning = PosingSystemToolWarning.Detect(posingSystem);
            if (warning != null && !(confirm ?? PosingSystemToolWarning.Confirm)(warning)) return false;
            var stage = prebuild ? "プレビルド" : "アイコンの更新";
            PosingSystemDiagnosticsInspector.SetFailure(posingSystem, null);
            try
            {
                if (prebuild) Prebuild(posingSystem);
                else PosingSystemDiagnostics.ThrowIfInvalid(posingSystem);
                stage = "アイコンの更新";
                RenewAvatarCore(posingSystem, reuseUnchanged: prebuild);
                return true;
            }
            catch (ExitGUIException) { throw; }
            catch (Exception ex)
            {
                var failedStage = stage; var failureDetail = ex.Message; var isDiagnostic = ex is PosingSystemDiagnostics.DiagnosticException;
                // Keep the source parts and render on demand, so the notice follows later language changes.
                Func<string> renderFailure = () =>
                {
                    var text = PosingSystemLocalization.Format("{0}を中止しました。\n{1}", PosingSystemLocalization.Text(failedStage), PosingSystemLocalization.TextMessage(failureDetail));
                    if (!isDiagnostic)
                        text += "\n" + PosingSystemLocalization.Text("対処: Window > General > Consoleで、この操作中に最初に出た赤いエラーを確認してください。設定の確認で問題が解消しない場合は、このエラー番号・詳細とツールのバージョンをお問い合わせに添えてください。");
                    return text;
                };
                var message = renderFailure();
                var offerSupport = !(ex is PosingSystemDiagnostics.DiagnosticException diagnostic) || diagnostic.OfferStudioSupport;
                PosingSystemDiagnosticsInspector.SetFailureRenderer(posingSystem, renderFailure, offerSupport);
                Debug.LogError("[PosingSystem] " + message, posingSystem);
                // The SDK already failed to create a window. Keep the notice and support
                // button in the Inspector without requesting yet another native dialog.
                if (ex is PosingSystemDiagnostics.DiagnosticException { SuppressFailureDialog: true }) return false;
                Debug.LogException(ex, posingSystem);
                var title = PosingSystemLocalization.Format("{0}を完了できませんでした", PosingSystemLocalization.Text(stage));
                if (!offerSupport) PosingSystemLocalization.Dialog(title, message, "閉じる");
                else if (PosingSystemLocalization.Dialog(title, message, "このエラーについて相談する", "閉じる"))
                    PosingSystemSupportReport.Open(message, posingSystem);
                return false;
            }
        }

        /// <summary>
        /// アバターの姿勢をFBX内のモデルの姿勢（通常はTポーズ）にリセットします。
        /// エディタ上でアバターの姿勢がおかしくなった場合の復旧用です。
        /// 戻すのは姿勢だけです（Humanoidボーンの回転と、Hipsの位置）。ボーンのスケールや位置、
        /// アバター本体の位置・回転・スケールで行った体型や配置の調整は変更しません。
        /// </summary>
        public static void ResetAvatarPose(VRC.SDK3.Avatars.Components.VRCAvatarDescriptor avatar)
        {
            if (avatar == null)
            {
                Debug.LogWarning("[PosingSystem] アバターが指定されていません。");
                return;
            }

            var animator = avatar.GetComponent<Animator>();
            if (animator == null)
            {
                Debug.LogWarning("[PosingSystem] アバターにAnimatorコンポーネントがありません。");
                return;
            }

            if (animator.avatar == null)
            {
                Debug.LogWarning("[PosingSystem] AnimatorにAvatarが設定されていません。");
                return;
            }

            try
            {
                // AnimationModeが動作中の場合は停止
                if (AnimationMode.InAnimationMode())
                {
                    AnimationMode.StopAnimationMode();
                }

                // 元のPrefabまたはFBXを探す
                GameObject sourcePrefab = FindOriginalPrefabOrFBX(avatar.gameObject);
                
                if (sourcePrefab != null)
                {
                    // 元のプレハブ/FBXから、姿勢にあたる値だけをコピー
                    RestoreRestPose(animator, sourcePrefab);
                    Debug.Log("[PosingSystem] アバターの姿勢を元のFBX/Prefabの姿勢にリセットしました。");
                }
                else
                {
                    // 元のPrefabが見つからない場合はAnimator.Rebindを使用
                    Debug.LogWarning("[PosingSystem] 元のPrefab/FBXが見つかりませんでした。Animator.Rebindで代替リセットを行います。");
                    animator.Rebind();
                    animator.Update(0f);
                }

                // GameObjectをリフレッシュ
                avatar.gameObject.SetActive(false);
                avatar.gameObject.SetActive(true);

                EditorUtility.SetDirty(avatar.gameObject);
                SceneView.RepaintAll();
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[PosingSystem] 姿勢リセット中にエラーが発生しました: {e.Message}\n{e.StackTrace}");
            }
        }

        private static void DrawAdditiveBreathingLevel(
            SerializedProperty breathingProperty,
            KeyValuePair<PosingSystem.LocomotionTypeGroup, string> displayName)
        {
            var levelPropertyName = GetAdditiveBreathingLevelPropertyName(displayName.Key);
            var levelProperty = breathingProperty.FindPropertyRelative(levelPropertyName);
            if (levelProperty == null)
            {
                return;
            }

            var currentLevel = (PosingSystem.BreathingLevel)levelProperty.intValue;
            var selectedIndex = Array.IndexOf(BreathingLevels, currentLevel);
            if (selectedIndex < 0)
            {
                selectedIndex = Array.IndexOf(
                    BreathingLevels,
                    PosingSystem.BreathingLevel.Medium);
            }

            selectedIndex = PosingSystemTextGUI.LayoutPopup(
                // The value keeps the serialized category names; translate each standard name for display.
                new GUIContent(string.Join("／", (displayName.Value ?? "").Split('／').Select(PosingSystemLocalization.DisplayName))),
                selectedIndex,
                BreathingLevelLabels.Select(PosingSystemLocalization.Text).ToArray());
            levelProperty.intValue = (int)BreathingLevels[selectedIndex];

            if (BreathingLevels[selectedIndex] != PosingSystem.BreathingLevel.Custom)
            {
                return;
            }

            var clipPropertyName = GetAdditiveBreathingPropertyName(displayName.Key);
            var clipProperty = breathingProperty.FindPropertyRelative(clipPropertyName);
            if (clipProperty == null)
            {
                return;
            }

            using (new EditorGUI.IndentLevelScope())
            {
                PosingSystemTextGUI.LayoutPropertyField(
                    clipProperty,
                    new GUIContent(PosingSystemLocalization.Text("カスタムアニメーション")));
            }
        }

        public static List<KeyValuePair<PosingSystem.LocomotionTypeGroup, string>>
            GetAdditiveBreathingDisplayNames(PosingSystem posingSystem)
        {
            var result = new List<KeyValuePair<PosingSystem.LocomotionTypeGroup, string>>();
            if (posingSystem?.defines == null)
            {
                return result;
            }

            var namesByGroup = new Dictionary<PosingSystem.LocomotionTypeGroup, List<string>>();
            foreach (var define in posingSystem.defines)
            {
                if (define == null ||
                    define.locomotionTypeValue < 0 ||
                    string.IsNullOrWhiteSpace(define.menuName))
                {
                    continue;
                }

                var groupValue = define.locomotionTypeValue / 10;
                if (!Enum.IsDefined(typeof(PosingSystem.LocomotionTypeGroup), groupValue))
                {
                    continue;
                }

                var group = (PosingSystem.LocomotionTypeGroup)groupValue;
                if (!namesByGroup.TryGetValue(group, out var names))
                {
                    names = new List<string>();
                    namesByGroup.Add(group, names);
                    result.Add(new KeyValuePair<PosingSystem.LocomotionTypeGroup, string>(group, null));
                }

                if (!names.Contains(define.menuName))
                {
                    names.Add(define.menuName);
                }
            }

            for (var index = 0; index < result.Count; index++)
            {
                var group = result[index].Key;
                var names = namesByGroup[group];
                var label = string.Join("／", names);
                result[index] = new KeyValuePair<PosingSystem.LocomotionTypeGroup, string>(group, label);
            }

            return result;
        }

        private static string GetAdditiveBreathingLevelPropertyName(
            PosingSystem.LocomotionTypeGroup group)
        {
            switch (group)
            {
                case PosingSystem.LocomotionTypeGroup.Standing:
                    return "standingLevel";
                case PosingSystem.LocomotionTypeGroup.SitShallow:
                    return "sitShallowLevel";
                case PosingSystem.LocomotionTypeGroup.SitDeep:
                    return "sitDeepLevel";
                case PosingSystem.LocomotionTypeGroup.SitSleep:
                    return "sitSleepLevel";
                case PosingSystem.LocomotionTypeGroup.VirtualLove:
                    return "virtualLoveLevel";
                case PosingSystem.LocomotionTypeGroup.TypeFix:
                    return "typeFixLevel";
                default:
                    throw new ArgumentOutOfRangeException(nameof(group), group, null);
            }
        }

        private static string GetAdditiveBreathingPropertyName(PosingSystem.LocomotionTypeGroup group)
        {
            switch (group)
            {
                case PosingSystem.LocomotionTypeGroup.Standing:
                    return "standing";
                case PosingSystem.LocomotionTypeGroup.SitShallow:
                    return "sitShallow";
                case PosingSystem.LocomotionTypeGroup.SitDeep:
                    return "sitDeep";
                case PosingSystem.LocomotionTypeGroup.SitSleep:
                    return "sitSleep";
                case PosingSystem.LocomotionTypeGroup.VirtualLove:
                    return "virtualLove";
                case PosingSystem.LocomotionTypeGroup.TypeFix:
                    return "typeFix";
                default:
                    throw new ArgumentOutOfRangeException(nameof(group), group, null);
            }
        }

        /// <summary>
        /// 元のPrefabまたはFBXを探す
        /// </summary>
        private static GameObject FindOriginalPrefabOrFBX(GameObject avatarObject)
        {
            // PrefabVariantを遡って元のPrefab/FBXを探す
            var current = PrefabUtility.GetCorrespondingObjectFromSource(avatarObject);
            GameObject lastValid = current;
            
            while (current != null)
            {
                lastValid = current;
                current = PrefabUtility.GetCorrespondingObjectFromSource(current);
            }
            
            return lastValid;
        }

        /// <summary>
        /// 元のPrefab/FBXから、姿勢にあたる値だけをコピーする。戻したボーンの数を返す。
        /// </summary>
        // A pose is the rotation of the humanoid bones and the position of the hips, and that is all this
        // restores. Scale and position are how a user (or the avatar's author, in a prefab) shapes the body
        // and places the avatar: until 3.2.0-alpha.5 every transform found in the model, the avatar object
        // included, had position, rotation and scale copied back, which undid all of it.
        // The bones are taken from the Avatar asset by name, not from the Animator, which knows them only
        // while its object is active; the path must exist in the model, so same-named bones of an outfit stay.
        internal static int RestoreRestPose(Animator animator, GameObject sourcePrefab)
        {
            var hips = HumanTrait.BoneName[(int)HumanBodyBones.Hips];
            var humanBones = new Dictionary<string, string>();
            if (animator.avatar != null && animator.avatar.isHuman)
                foreach (var bone in animator.avatar.humanDescription.human)
                    if (!string.IsNullOrEmpty(bone.boneName)) humanBones[bone.boneName] = bone.humanName;

            // ソースの全てのTransformを辞書化
            var sourceTransformDict = new Dictionary<string, Transform>();
            foreach (var t in sourcePrefab.GetComponentsInChildren<Transform>(true))
            {
                // フルパスを使用して一意に識別
                string path = GetTransformPath(t, sourcePrefab.transform);
                if (!sourceTransformDict.ContainsKey(path))
                {
                    sourceTransformDict[path] = t;
                }
            }

            var restored = 0;
            foreach (var targetTransform in animator.GetComponentsInChildren<Transform>(true))
            {
                if (targetTransform == animator.transform) continue;
                // A rig that is not humanoid has no list of bones: every transform of the model is a bone then.
                var humanName = "";
                if (humanBones.Count > 0 && !humanBones.TryGetValue(targetTransform.name, out humanName)) continue;
                string path = GetTransformPath(targetTransform, animator.transform);
                if (!sourceTransformDict.TryGetValue(path, out var sourceTransform)) continue;

                Undo.RecordObject(targetTransform, "Reset Avatar Pose");
                targetTransform.localRotation = sourceTransform.localRotation;
                if (humanName == hips) targetTransform.localPosition = sourceTransform.localPosition;
                restored++;
            }
            return restored;
        }

        /// <summary>
        /// ルートからのTransformパスを取得
        /// </summary>
        private static string GetTransformPath(Transform transform, Transform root)
        {
            if (transform == root)
            {
                return "";
            }
            
            var path = transform.name;
            var current = transform.parent;
            
            while (current != null && current != root)
            {
                path = current.name + "/" + path;
                current = current.parent;
            }
            
            return path;
        }

        public static void RenewAvatar(PosingSystem posingSystem)
            => RenewAvatarCore(posingSystem, reuseUnchanged: false);

        private static void RenewAvatarCore(PosingSystem posingSystem, bool reuseUnchanged)
        {
            using var timing = PosingSystemProfiling.Sample("Posing: RenewAvatar");
            if (posingSystem.previewAvatarObject != null)
            {
                GameObject.DestroyImmediate(posingSystem.previewAvatarObject);
                posingSystem.previewAvatarObject = null;
            }
            if (IsAndroidBuildTarget() || posingSystem.isIconDisabled) return;
            RenewThumbnails(posingSystem, reuseUnchanged, PosingSystemConverter.TakePrebuildScreenshots);
        }

        // The whole set is one update. Keep every old subasset until the final photo and
        // menu assignment succeed, even if earlier captures have already added new assets.
        internal static void RenewThumbnails(PosingSystem posingSystem, bool reuseUnchanged,
            Action<PosingSystem, PosingSystemThumbnailReuse> capture)
        {
            var oldPack = posingSystem.thumbnailPackObject;
            var oldOwner = posingSystem.savedInstanceId;
            var poses = ThumbnailPoses(posingSystem).Distinct().ToArray();
            var previous = poses.Select(p => p.previewImage).ToArray();
            var before = oldPack == null ? Array.Empty<UnityEngine.Object>() :
                AssetDatabase.LoadAllAssetRepresentationsAtPath(AssetDatabase.GetAssetPath(oldPack));
            PosingSystemThumbnailReuse pictures = null;
            try
            {
                CreateThumbnailPack(posingSystem);
                if (posingSystem.thumbnailPackObject == null) throw new InvalidOperationException("PosingSystemThumbnailPack");
                pictures = new PosingSystemThumbnailReuse(posingSystem, poses,
                    reuseUnchanged && oldPack != null && oldPack == posingSystem.thumbnailPackObject);
                foreach (var pose in poses) pose.previewImage = null;
                capture(posingSystem, pictures);
                PosingSystemConverter.SetMenuIcon(posingSystem);
            }
            catch
            {
                var pack = posingSystem.thumbnailPackObject;
                var failed = poses.Select(p => p.previewImage).Where(t => t != null).Distinct().ToArray();
                posingSystem.thumbnailPackObject = oldPack;
                posingSystem.savedInstanceId = oldOwner;
                for (int i = 0; i < poses.Length; i++) poses[i].previewImage = previous[i];
                if (pack != null && pack != oldPack)
                    AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(pack));
                bool removedSubasset = false;
                foreach (var image in failed)
                    if (image != null && !before.Contains(image) && !previous.Contains(image) &&
                        (!EditorUtility.IsPersistent(image) || (pack != null && AssetDatabase.GetAssetPath(image) == AssetDatabase.GetAssetPath(pack))))
                    {
                        removedSubasset |= EditorUtility.IsPersistent(image);
                        UnityEngine.Object.DestroyImmediate(image, true);
                    }
                if (removedSubasset && oldPack != null && oldPack == pack)
                {
                    EditorUtility.SetDirty(oldPack);
                    AssetDatabase.SaveAssetIfDirty(oldPack);
                }
                throw;
            }
            if (oldPack != null && oldPack == posingSystem.thumbnailPackObject)
            {
                // 複製元を先に撮り直す場合も、他のアバターが参照中の画像は残す。
                var keep = new HashSet<Texture2D>();
                foreach (var pose in poses.Concat(OtherThumbnailUsers(posingSystem).SelectMany(ThumbnailPoses)))
                {
                    keep.Add(pose.previewImage);
                    if (pose is PosingSystem.AnimationDefine animation) keep.Add(animation.icon);
                }
                bool changed = !pictures.AllReused;
                foreach (var image in before.OfType<Texture2D>())
                    if (image != null && !keep.Contains(image))
                    {
                        AssetDatabase.RemoveObjectFromAsset(image);
                        changed = true;
                    }
                if (changed)
                {
                    EditorUtility.SetDirty(oldPack);
                    using (PosingSystemProfiling.Sample("Posing: Images.SavePack")) AssetDatabase.SaveAssetIfDirty(oldPack);
                }
            }

            pictures.Commit();
            posingSystem.savedInstanceId = UnityEditor.GlobalObjectId.GetGlobalObjectIdSlow(posingSystem).ToString();
            posingSystem.previousErrorCheckTime = DateTime.MinValue;
            PosingSystemEditorChangeUtility.MarkChanged(posingSystem);
            PosingSystemPrebuildReuse.RememberImages(posingSystem);
        }

        public static List<(string name, List<string> animatorControllerNames, List<string> checkExpressionParametersNames, List<string> expressionParametersNames, List<string> expressionsMenuNames, List<string> prefabsNames)> productDefines = new List<(string name, List<string> animatorControllerNames, List<string> checkExpressionParametersNames, List<string> expressionParametersNames, List<string> expressionsMenuNames, List<string> prefabsNames)>
        {
            (
                "可愛い座りツール",
                new List<string>
                {
                    "KawaiiSitting_Locomotion",
                    "SleepTogether_KawaiiSitting_Locomotion",
                    "VirtualLoveBoy_KawaiiSitting_Locomotion",
                    "VirtualLoveGirl_KawaiiSitting_Locomotion",
                    "SleepTogether_VirtualLoveBoy_KawaiiSitting_Locomotion",
                    "SleepTogether_VirtualLoveGirl_KawaiiSitting_Locomotion",
                },
                 new List<string>
                {
                    "SitShallow",
                    "SitDeep",
                },
                 new List<string>
                {
                    "SitShallow",
                    "SitDeep",
                    "SitSleep",
                    "LocomotionLock",
                    "HeadTrackingLock",
                    "HandTrackingLock",
                    "FootHeight",
                },
                new List<string>
                {
                    "KawaiiSitting_ExpressionsMenu",
                    "KawaiiSitting_FootHeight_ExpressionsMenu",
                },
                new List<string>
                {
                }
            ),

            (
                "三点だいしゅきツール",
                new List<string>
                {
                    "VirtualLoveBoy_Locomotion",
                    "VirtualLoveBoy_KawaiiSitting_Locomotion",
                    "VirtualLoveGirl_Locomotion",
                    "VirtualLoveGirl_KawaiiSitting_Locomotion",
                    "SleepTogether_VirtualLoveBoy_Locomotion",
                    "SleepTogether_VirtualLoveBoy_KawaiiSitting_Locomotion",
                    "SleepTogether_VirtualLoveGirl_Locomotion",
                    "SleepTogether_VirtualLoveGirl_KawaiiSitting_Locomotion",
                },
                 new List<string>
                {
                    "VirtualLoveType",
                },
                 new List<string>
                {
                    "VirtualLoveType",
                    "LocomotionLock",
                    "HeadTrackingLock",
                    "HandTrackingLock",
                    "FootHeight",
                },
                new List<string>
                {
                    "VirtualLove_ExpressionsMenu",
                    "VirtualLove_FootHeight_ExpressionsMenu",
                },
                new List<string>
                {
                }
            ),

            (
                "添い寝ツール",
                new List<string>
                {
                    "SleepTogether_Locomotion",
                    "SleepTogether_KawaiiSitting_Locomotion",
                    "SleepTogether_VirtualLoveBoy_Locomotion",
                    "SleepTogether_VirtualLoveBoy_KawaiiSitting_Locomotion",
                    "SleepTogether_VirtualLoveGirl_Locomotion",
                    "SleepTogether_VirtualLoveGirl_KawaiiSitting_Locomotion",
                },
                 new List<string>
                {
                    "SleepTogether",
                    "RightStationType",
                    "LeftStationType",
                    "BedHeight",
                },
                 new List<string>
                {
                    "SleepTogether",
                    "RightStationType",
                    "LeftStationType",
                    "BedHeight",
                    "SitSleep",
                    "LocomotionLock",
                    "HeadTrackingLock",
                    "HandTrackingLock",
                    "FootHeight",
                },
                new List<string>
                {
                    "SleepTogether_ExpressionsMenu",
                    "SleepTogether_ExpressionsMenu_Right",
                    "SleepTogether_ExpressionsMenu_Left",
                },
                new List<string>
                {
                    "SleepTogether",
                    "SleepTogether_Right",
                    "SleepTogether_Left",
                }
            ),

            (
                "ごろ寝システム",
                new List<string>
                {
                    "SupineLocomotion",
                    "SupineLocomotion_ex",
                },
                 new List<string>
                {
                    "VRCSupineExAdjust",
                    "VRCSupineExAdjusting",
                    "VRCFootAnchorHandSwitchable",
                    "RootHeight",
                    "SetRootHeight",
                },
                 new List<string>
                {
                    "VRCSupineExAdjust",
                    "VRCSupineExAdjusting",
                    "VRCFootAnchorHandSwitchable",
                    "RootHeight",
                    "SetRootHeight",
                },
                new List<string>
                {
                    "SupineMenu",
                    "SupineMenu_ex",
                },
                new List<string>
                {
                }
            ),
        };

        internal static bool HasKawaiiSitting(VRC.SDK3.Avatars.Components.VRCAvatarDescriptor avatar)
        {
            if (avatar == null) return false;
            var controller = avatar.baseAnimationLayers?.FirstOrDefault(layer =>
                layer.type == VRC.SDK3.Avatars.Components.VRCAvatarDescriptor.AnimLayerType.Base).animatorController;
            if (controller != null)
            {
                var guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(controller));
                if (controller.name.Contains("KawaiiSitting_Locomotion") ||
                    guid == "1dff99db8849ff74ba64daea5517470b" || guid == "b1bcede4572c470439bcb79267489b44") return true;
            }

            // Only follow menus linked to this avatar. A project asset or a shared parameter name is insufficient.
            var visited = new HashSet<VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionsMenu>();
            bool Linked(VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionsMenu menu)
            {
                if (menu == null || !visited.Add(menu)) return false;
                var path = AssetDatabase.GetAssetPath(menu);
                var guid = AssetDatabase.AssetPathToGUID(path);
                var name = string.IsNullOrEmpty(path) ? menu.name : Path.GetFileNameWithoutExtension(path);
                if (guid == "90513d6f21d61bf43acf807437a0e30c" || guid == "f2037eb39e1479e4faf76c05555e4cda" ||
                    name.IndexOf("KawaiiSitting_ExpressionsMenu", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    name.IndexOf("KawaiiSitting_FootHeight_ExpressionsMenu", StringComparison.OrdinalIgnoreCase) >= 0) return true;
                return menu.controls != null && menu.controls.Any(c => c != null &&
                    c.type == VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionsMenu.Control.ControlType.SubMenu && Linked(c.subMenu));
            }
            return Linked(avatar.expressionsMenu);
        }

        public static List<string> CheckExistProduct(VRC.SDK3.Avatars.Components.VRCAvatarDescriptor avatar)
        {
            var existProducts = new List<string>();
            if (avatar == null) return existProducts;
            var baseController = avatar.baseAnimationLayers?.FirstOrDefault(layer =>
                layer.type == VRC.SDK3.Avatars.Components.VRCAvatarDescriptor.AnimLayerType.Base).animatorController;

            foreach (var productDefine in productDefines)
            {
                if (productDefine.name == "可愛い座りツール")
                {
                    if (HasKawaiiSitting(avatar)) existProducts.Add(productDefine.name);
                    continue;
                }
                bool isExistProduct = false;
                // AnimatorControllerが商品のか調べる
                if (baseController != null)
                {
                    foreach (var animatoControllerName in productDefine.animatorControllerNames)
                    {
                        if (baseController.name.Contains(animatoControllerName))
                        {
                            isExistProduct = true;
                        }
                    }
                }

                var productMenuGuids = new HashSet<string>();
                foreach (var menuName in productDefine.expressionsMenuNames)
                {
                    productMenuGuids.UnionWith(PosingSystemProductMenuCatalog.GetMatchingGuids(menuName));
                }

                // 再帰で商品のメニューを使用しているか調べる（循環防止のため訪問済みセットを利用）
                var visitedMenus = new HashSet<VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionsMenu>();
                bool isKawaiiSittingMenu(VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionsMenu menu)
                {
                    if (menu == null)
                    {
                        return false;
                    }
                    if (!visitedMenus.Add(menu))
                    {
                        return false;
                    }
                    var menuGuid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(menu));
                    if (productMenuGuids.Contains(menuGuid))
                    {
                        return true;
                    }
                    if (menu.controls == null) return false;
                    foreach (var control in menu.controls)
                    {
                        if (control == null || control.type != VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionsMenu.Control.ControlType.SubMenu)
                        {
                            continue;
                        }
                        if (isKawaiiSittingMenu(control.subMenu))
                        {
                            return true;
                        }
                    }
                    return false;
                }
                if (isKawaiiSittingMenu(avatar.expressionsMenu))
                {
                    isExistProduct = true;
                }

                // パラメータに商品のがあるか調べる
                if (avatar.expressionParameters != null && avatar.expressionParameters.parameters != null)
                {
                    foreach (var parameter in avatar.expressionParameters.parameters)
                    {
                        if (parameter != null && productDefine.checkExpressionParametersNames.IndexOf(parameter.name) != -1)
                        {
                            isExistProduct = true;
                        }
                    }
                }
                foreach (var prefabsName in productDefine.prefabsNames)
                {
                    Transform prefabsTransform = avatar.transform.Find(prefabsName);
                    if (prefabsTransform != null)
                    {
                        isExistProduct = true;
                    }
                }

                if (isExistProduct)
                {
                    existProducts.Add(productDefine.name);
                }
            }

            return existProducts;
        }

        void RemoveExistProduct(VRC.SDK3.Avatars.Components.VRCAvatarDescriptor avatar, string productName)
        {
            var productDefine = productDefines.FirstOrDefault(define => define.name == productName);
            if (productDefine == default)
            {
                return;
            }

            // AnimatorControllerが商品のか調べる
            var animatorController = avatar.baseAnimationLayers[(int)VRC.SDK3.Avatars.Components.VRCAvatarDescriptor.AnimLayerType.Base];
            if (animatorController.animatorController != null)
            {
                foreach (var animatoControllerName in productDefine.animatorControllerNames)
                {
                    if (AssetDatabase.FindAssets(animatoControllerName).ToList().IndexOf(AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(animatorController.animatorController))) != -1)
                    {
                        avatar.baseAnimationLayers[(int)VRC.SDK3.Avatars.Components.VRCAvatarDescriptor.AnimLayerType.Base].animatorController = null;
                        avatar.baseAnimationLayers[(int)VRC.SDK3.Avatars.Components.VRCAvatarDescriptor.AnimLayerType.Base].isDefault = true;
                        avatar.baseAnimationLayers[(int)VRC.SDK3.Avatars.Components.VRCAvatarDescriptor.AnimLayerType.Base].isEnabled = true;
                        EditorUtility.SetDirty(avatar);
                        break;
                    }
                }
            }

            // 再起で商品のメニューを使用しているか調べる（循環防止のため訪問済みセットを利用）
            var visitedMenus = new HashSet<VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionsMenu>();
            void removeKawaiiSittingMenu(VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionsMenu menu)
            {
                if (menu == null)
                {
                    return;
                }
                if (!visitedMenus.Add(menu))
                {
                    return;
                }
                for (var i = menu.controls.Count - 1; i >= 0; i--)
                {
                    var control = menu.controls[i];
                    if (control.type != VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionsMenu.Control.ControlType.SubMenu)
                    {
                        continue;
                    }
                    bool isKawaiiSittingMenu = false;
                    foreach (var menuName in productDefine.expressionsMenuNames)
                    {
                        if (AssetDatabase.FindAssets(menuName).ToList().IndexOf(AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(control.subMenu))) != -1)
                        {
                            menu.controls.RemoveAt(i);
                            isKawaiiSittingMenu = true;
                            EditorUtility.SetDirty(menu);
                            break;
                        }
                    }
                    if (!isKawaiiSittingMenu)
                    {
                        removeKawaiiSittingMenu(control.subMenu);
                    }
                }
            }
            removeKawaiiSittingMenu(avatar.expressionsMenu);

            // パラメータに商品のがあるか調べる
            avatar.expressionParameters.parameters = avatar.expressionParameters.parameters.Where((parameter) =>
            {
                return productDefine.expressionParametersNames.IndexOf(parameter.name) == -1;
            }).ToArray();
            EditorUtility.SetDirty(avatar.expressionParameters);

            // Prefabsを削除
            foreach (var prefabsName in productDefine.prefabsNames)
            {
                Transform prefabsTransform;
                while ((prefabsTransform = avatar.transform.Find(prefabsName)) != null)
                {
                    GameObject.DestroyImmediate(prefabsTransform.gameObject);
                }
            }

            AssetDatabase.SaveAssets();
        }

        private static readonly List<string> folderDefines = new()
        {
            "Assets/UnisakiStudio/PosingSystem",
        };

        public static List<string> CheckExistFolder()
        {
            List<string> existFolders = new();
            foreach (var checkFunction in checkFunctions)
            {
                existFolders.AddRange(checkFunction());
            }
            foreach (var folderDefine in folderDefines)
            {
                if (AssetDatabase.IsValidFolder(folderDefine))
                {
                    existFolders.Add(folderDefine);
                }
            }
            return existFolders;
        }

        void RemoveExistFolder(string folder)
        {
            AssetDatabase.DeleteAsset(folder);
        }

        public static List<(PosingSystem.OverrideAnimationDefine.AnimationStateType type, string stateName, string defaultMotionName)> detectSettings = new List<(PosingSystem.OverrideAnimationDefine.AnimationStateType stateType, string stateName, string defaultMotionName)>()
        {
            (PosingSystem.OverrideAnimationDefine.AnimationStateType.StandWalkRun, "stand", "vrc_StandingLocomotion"),
            (PosingSystem.OverrideAnimationDefine.AnimationStateType.Crouch, "crouch", "vrc_CrouchingLocomotion"),
            (PosingSystem.OverrideAnimationDefine.AnimationStateType.Prone, "prone", "vrc_ProneLocomotion"),
            (PosingSystem.OverrideAnimationDefine.AnimationStateType.Jump, "jump", "proxy_fall_short"),
            (PosingSystem.OverrideAnimationDefine.AnimationStateType.ShortFall, "shortfall", "proxy_fall_short"),
            (PosingSystem.OverrideAnimationDefine.AnimationStateType.ShortFall, "softfall", "proxy_fall_short"),
            (PosingSystem.OverrideAnimationDefine.AnimationStateType.ShortFall, "quickfall", "proxy_fall_short"),
            (PosingSystem.OverrideAnimationDefine.AnimationStateType.ShortLanding, "shortland", "proxy_land_quick"),
            (PosingSystem.OverrideAnimationDefine.AnimationStateType.ShortLanding, "softland", "proxy_land_quick"),
            (PosingSystem.OverrideAnimationDefine.AnimationStateType.ShortLanding, "quickland", "proxy_land_quick"),
            (PosingSystem.OverrideAnimationDefine.AnimationStateType.LongFall, "longfall", "proxy_fall_long"),
            (PosingSystem.OverrideAnimationDefine.AnimationStateType.LongFall, "hardfall", "proxy_fall_long"),
            (PosingSystem.OverrideAnimationDefine.AnimationStateType.LongLanding, "longland", "proxy_landing"),
            (PosingSystem.OverrideAnimationDefine.AnimationStateType.LongLanding, "hardland", "proxy_landing"),
            (PosingSystem.OverrideAnimationDefine.AnimationStateType.AvatarSelect, "avatarselect", "vrc_StandingLocomotion"),
        };

        void AutoDetectOverrideSettings()
        {
            var posingSystem = target as PosingSystem;
            var avatar = posingSystem.GetAvatar();

            var posingSystems = avatar.GetActiveAvatarChildren<PosingSystem>().ToList();
            var animatorController = avatar.baseAnimationLayers[(int)VRC.SDK3.Avatars.Components.VRCAvatarDescriptor.AnimLayerType.Base];
            if (animatorController.animatorController == null)
            {
                return;
            }
            if (animatorController.animatorController is not UnityEditor.Animations.AnimatorController)
            {
                PosingSystemLocalization.Dialog(PosingSystemLocalization.Text("元姿勢の読み込み"), "アバターのBaseに通常のAnimatorControllerを設定してください。AnimatorOverrideControllerには対応していません。", "OK");
                return;
            }

            void addOverrideFromStateMachine(AnimatorStateMachine stateMachine)
            {
                foreach (var subStateMachine in stateMachine.stateMachines)
                {
                    addOverrideFromStateMachine(subStateMachine.stateMachine);
                }
                foreach (var state in stateMachine.states)
                {
                    var searchName = state.state.name;
                    searchName = searchName.Replace("ing", "").Replace(" ", "").Replace("_", "").ToLower();
                    var detectSettingIndex = detectSettings.FindIndex(setting => setting.stateName == searchName);
                    if (detectSettingIndex == -1)
                    {
                        continue;
                    }
                    var detectSetting = detectSettings[detectSettingIndex];
                    if (posingSystems.FindIndex(ov => ov.overrideDefines.FindIndex(def => def.stateType == detectSetting.type) != -1) != -1)
                    {
                        continue;
                    }

                    if (state.state.motion == null)
                    {
                        continue;
                    }
                    if (state.state.motion.name == detectSetting.defaultMotionName)
                    {
                        continue;
                    }
                    if (!PosingSystemConverter.IsValidOverrideMotion(
                            detectSetting.type,
                            state.state.motion))
                    {
                        continue;
                    }

                    if (!isContainHumanoidAnimation(state.state.motion))
                    {
                        continue;
                    }

                    var define = new PosingSystem.OverrideAnimationDefine();
                    define.stateType = detectSetting.type;
                    define.animationClip = state.state.motion;
                    posingSystem.overrideDefines.Add(define);
                }
            }

            foreach (var layer in ((UnityEditor.Animations.AnimatorController)animatorController.animatorController).layers)
            {
                addOverrideFromStateMachine(layer.stateMachine);
            }
        }

        static bool isContainHumanoidAnimation(Motion motion)
        {
            if (motion == null)
            {
                return false;
            }
            if (motion.GetType() == typeof(AnimationClip))
            {
                if (AnimationUtility.GetCurveBindings((AnimationClip)motion).Any(bind =>
                {
                    return HumanTrait.MuscleName.ToList().IndexOf(bind.propertyName) != -1;
                }))
                {
                    return true;
                }
            }
            if (motion.GetType() == typeof(UnityEditor.Animations.BlendTree))
            {
                foreach (var child in ((UnityEditor.Animations.BlendTree)motion).children)
                {
                    if (isContainHumanoidAnimation(child.motion))
                    {
                        return true;
                    }
                }
            }
            return false;
        }
        
        internal static IEnumerable<PosingSystem> OtherThumbnailUsers(PosingSystem owner)
        {
            if (owner.thumbnailPackObject == null) yield break;
            // 撮影後に残る自分たちの作業用クローンだけを除外する。非表示の実アバターは保護する。
            var previewRoot = FindPreviewAvatarRoot();
            foreach (var other in Resources.FindObjectsOfTypeAll<PosingSystem>())
                if (other != null && other != owner && other.thumbnailPackObject == owner.thumbnailPackObject &&
                    (previewRoot == null || !other.transform.IsChildOf(previewRoot)))
                    yield return other;
        }

        public static void ClearThumbnailPack(PosingSystem posingSystem)
        {
            CheckAndDeleteThumbnailPack(posingSystem);
            if (OtherThumbnailUsers(posingSystem).Any()) return;
            // 既にあるなら一度すべてのアニメーションのプレビュー画像を削除            
            if (posingSystem.thumbnailPackObject != null)
            {
                var assetRepresentations = AssetDatabase.LoadAllAssetRepresentationsAtPath(AssetDatabase.GetAssetPath(posingSystem.thumbnailPackObject));
                foreach (var assetRepresentation in assetRepresentations)
                {
                    AssetDatabase.RemoveObjectFromAsset(assetRepresentation);
                }
            }
        }

        public static void CreateThumbnailPack(PosingSystem posingSystem)
        {
            CheckAndDeleteThumbnailPack(posingSystem);

            // 既にあるなら作成しない
            if (posingSystem.thumbnailPackObject != null)
            {
                return;
            }

            // 新規作成
            posingSystem.thumbnailPackObject = ScriptableObject.CreateInstance<jp.unisakistudio.posingsystem.PosingSystemThumbnailPack>();
            var generatedFolderPath = GetGeneratedFolderPath();
            var avatarFileName = SanitizeAssetFileName(posingSystem.GetAvatar().name, "PosingSystem");
            var filePath = $"{generatedFolderPath}/{avatarFileName}.asset";
            filePath = AssetDatabase.GenerateUniqueAssetPath(filePath);
            if (string.IsNullOrEmpty(filePath))
            {
                posingSystem.thumbnailPackObject = null;
                Debug.LogError($"可愛いポーズツール: サムネイル保存先のパスを生成できませんでした。フォルダ「{generatedFolderPath}」がプロジェクトに認識されているか確認してください。");
                return;
            }
            posingSystem.savedInstanceId = UnityEditor.GlobalObjectId.GetGlobalObjectIdSlow(posingSystem).ToString();
            EditorUtility.SetDirty(posingSystem);
            AssetDatabase.CreateAsset(posingSystem.thumbnailPackObject, filePath);
            AssetDatabase.SaveAssets();
        }

        public static void CheckAndDeleteThumbnailPack(PosingSystem posingSystem)
        {
            if (posingSystem.thumbnailPackObject == null)
            {
                return;
            }

            // 複製元のファイルを残し、この設定から参照だけを外す。
            var savedInstanceId = UnityEditor.GlobalObjectId.GetGlobalObjectIdSlow(posingSystem).ToString();
            if (savedInstanceId != posingSystem.savedInstanceId)
            {
                posingSystem.savedInstanceId = savedInstanceId;
                DetachThumbnailPack(posingSystem);
            }
        }

        internal static void DetachThumbnailPack(PosingSystem posingSystem)
        {
            posingSystem.thumbnailPackObject = null;
            foreach (var pose in ThumbnailPoses(posingSystem)) pose.previewImage = null;
        }

        static IEnumerable<PosingSystem.BaseAnimationDefine> ThumbnailPoses(PosingSystem posingSystem)
        {
            if (posingSystem.defines != null)
                foreach (var define in posingSystem.defines)
                {
                    if (define?.animations == null) continue;
                    foreach (var pose in define.animations)
                        if (pose != null) yield return pose;
                }
            if (posingSystem.overrideDefines != null)
                foreach (var pose in posingSystem.overrideDefines)
                    if (pose != null) yield return pose;
        }

        public static string GetGeneratedFolderPath()
        {
            var label = "PosingSystemResourceFolder";
            // ラベル付きフォルダがエクスプローラ等で削除・移動されていると古いパスが返るため、実在するフォルダのみ採用する
            var folder = AssetDatabase.FindAssets($"l:{label}")
                .Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(path => path.StartsWith("Assets/", System.StringComparison.Ordinal) && AssetDatabase.IsValidFolder(path));
            if (string.IsNullOrEmpty(folder))
            {
                folder = DefaultAdjustmentFolderRoot;
                EnsureAssetFolderExists(folder);
                var folderObject = AssetDatabase.LoadMainAssetAtPath(folder);
                if (folderObject != null)
                {
                    AssetDatabase.SetLabels(folderObject, new string[] { label });
                }
            }
            return folder;
        }

        // AssetDatabase.CreateFolderで作成することで、AssetDatabaseに未認識のフォルダに対して
        // GenerateUniqueAssetPathが空文字を返す問題を防ぐ
        public static void EnsureAssetFolderExists(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath))
            {
                return;
            }

            var separatorIndex = folderPath.LastIndexOf('/');
            if (separatorIndex < 0)
            {
                return;
            }

            var parent = folderPath.Substring(0, separatorIndex);
            var child = folderPath.Substring(separatorIndex + 1);
            if (!AssetDatabase.IsValidFolder(parent))
            {
                EnsureAssetFolderExists(parent);
            }
            AssetDatabase.CreateFolder(parent, child);
        }

        // アセットパスに使用できない文字を含む名前(アバター名等)をファイル名として安全な形に変換する
        public static string SanitizeAssetFileName(string value, string fallback)
        {
            if (string.IsNullOrEmpty(value))
            {
                return fallback;
            }

            var invalidChars = Path.GetInvalidFileNameChars();
            var sanitized = new string(value.Select(c => invalidChars.Contains(c) || c == '/' || c == '\\' ? '_' : c).ToArray()).Trim();
            if (string.IsNullOrEmpty(sanitized) || sanitized.All(c => c == '.'))
            {
                return fallback;
            }
            return sanitized;
        }
    }

}
