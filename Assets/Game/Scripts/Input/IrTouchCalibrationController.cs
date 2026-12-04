using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FPSGame
{
    /// <summary>
    /// Full-screen IR calibration (no buttons).
    /// Left press/hold tracks and captures; right = undo; Space = reset; Esc = back.
    /// Auto-saves after four valid corners.
    /// </summary>
    public class IrTouchCalibrationController : MonoBehaviour
    {
        [SerializeField] TMPro.TMP_FontAsset _font;

        IrTouchCalibrationData m_Working = new IrTouchCalibrationData();
        int m_NextCorner;
        bool m_Complete;
        bool m_Saved;
        bool m_UiBuilt;
        float[] m_LiveHomography;
        TMPro.TextMeshProUGUI m_State;
        RectTransform m_CanvasRoot;
        RectTransform[] m_GuideMarkers = new RectTransform[4];
        RectTransform[] m_SampleMarkers = new RectTransform[4];
        Image[] m_QuadEdges = new Image[4];
        RectTransform m_RawHit;
        RectTransform m_MappedHit;
        Image m_LinkEdge;
        readonly List<GameObject> m_Trail = new List<GameObject>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void RegisterBootstrap()
        {
            SceneManager.sceneLoaded -= BootstrapOnSceneLoaded;
            SceneManager.sceneLoaded += BootstrapOnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void BootstrapFirstScene() => EnsureControllerInActiveScene();

        static void BootstrapOnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!IsIrScene(scene)) return;
            EnsureControllerInActiveScene();
        }

        static bool IsIrScene(Scene scene)
        {
            if (!scene.IsValid()) return false;
            if (scene.name == IrTouchCalibration.SceneName) return true;
            var path = scene.path != null ? scene.path.Replace('\\', '/') : string.Empty;
            return path.EndsWith("/IrTouchCalibration.unity", System.StringComparison.OrdinalIgnoreCase);
        }

        static void EnsureControllerInActiveScene()
        {
            var scene = SceneManager.GetActiveScene();
            if (!IsIrScene(scene)) return;
            if (ObjectFind.Any<IrTouchCalibrationController>(includeInactive: true) != null) return;
            var go = new GameObject("IrTouchCalibration");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<IrTouchCalibrationController>();
        }

        void Awake()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            ResolveFont();
            EnsureCamera();
            BuildUi();
            RefreshState();
            StartCoroutine(ReleaseFaderAfterLoad());
            Debug.Log("[IrTouch] Calibration controller ready.");
        }

        IEnumerator ReleaseFaderAfterLoad()
        {
            // Let SceneFader finish its fade-in, then guarantee the overlay cannot block clicks.
            yield return new WaitForSecondsRealtime(0.75f);
            if (SceneFader.Instance != null)
                SceneFader.Instance.ReleaseInputBlock();
        }

        void ResolveFont()
        {
            if (_font != null) return;
            _font = TMPro.TMP_Settings.defaultFontAsset;
            if (_font != null) return;
            _font = Resources.Load<TMPro.TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        }

        void EnsureCamera()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("IrTouchCamera");
                cam = go.AddComponent<Camera>();
                go.tag = "MainCamera";
                if (go.GetComponent<AudioListener>() == null)
                    go.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.55f, 0.22f, 1f);
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.rect = new Rect(0f, 0f, 1f, 1f);
            cam.enabled = true;
        }

        void BuildUi()
        {
            if (m_UiBuilt) return;
            m_UiBuilt = true;

            TacticalUI.EnsureEventSystem();
            m_CanvasRoot = TacticalUI.Canvas(transform, "IrTouchCanvas");
            var canvas = m_CanvasRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 800;
            canvas.enabled = true;

            // Light green veil so camera green still reads clearly.
            var veil = TacticalUI.Box("Veil", m_CanvasRoot, Vector2.zero, Vector2.one, new Color(0.08f, 0.42f, 0.16f, 0.25f));
            veil.raycastTarget = false;

            m_State = TacticalUI.Label("State", m_CanvasRoot, "CORNER 1 / 4", 42, _font, Color.white,
                new Vector2(0.12f, 0.40f), new Vector2(0.88f, 0.60f), TMPro.TextAlignmentOptions.Center);
            m_State.fontStyle = TMPro.FontStyles.Bold;
            m_State.enableAutoSizing = true;
            m_State.fontSizeMin = 24f;
            m_State.fontSizeMax = 42f;
            m_State.overflowMode = TMPro.TextOverflowModes.Overflow;
            m_State.outlineWidth = 0.22f;
            m_State.outlineColor = new Color(0.02f, 0.12f, 0.04f, 0.95f);
            m_State.raycastTarget = false;

            var quad = TacticalUI.Rect("Quad", m_CanvasRoot, Vector2.zero, Vector2.one);
            for (int i = 0; i < 4; i++)
            {
                // White quad edges for contrast on green.
                var edge = TacticalUI.Box("Edge" + i, quad, Vector2.zero, Vector2.zero, new Color(1f, 1f, 1f, 0.95f));
                edge.raycastTarget = false;
                m_QuadEdges[i] = edge;
            }

            for (int i = 0; i < 4; i++)
            {
                // High-contrast on green: white guides, cyan corner samples.
                m_GuideMarkers[i] = MakeDot(m_CanvasRoot, "Guide" + i, IrTouchCalibration.IdealCorner(i), 24f,
                    new Color(1f, 1f, 1f, 0.55f));
                m_SampleMarkers[i] = MakeDot(m_CanvasRoot, "Sample" + i, new Vector2(0.5f, 0.5f), 34f,
                    new Color(0.05f, 0.95f, 1f, 1f));
                m_SampleMarkers[i].gameObject.SetActive(false);
            }

            // Raw = white, mapped = yellow.
            m_RawHit = MakeDot(m_CanvasRoot, "RawHit", new Vector2(0.5f, 0.5f), 28f, new Color(1f, 1f, 1f, 1f));
            m_RawHit.gameObject.SetActive(false);
            m_MappedHit = MakeDot(m_CanvasRoot, "MappedHit", new Vector2(0.5f, 0.5f), 42f, new Color(1f, 0.92f, 0.05f, 1f));
            m_MappedHit.gameObject.SetActive(false);

            m_LinkEdge = TacticalUI.Box("Link", m_CanvasRoot, Vector2.zero, Vector2.zero, new Color(1f, 0.92f, 0.05f, 0.9f));
            m_LinkEdge.raycastTarget = false;
            m_LinkEdge.enabled = false;
        }

        RectTransform MakeDot(Transform parent, string name, Vector2 anchor, float size, Color color)
        {
            var marker = TacticalUI.Rect(name, parent, anchor, anchor);
            marker.sizeDelta = new Vector2(size, size);
            var ring = TacticalUI.Box("Ring", marker, Vector2.zero, Vector2.one, color);
            ring.sprite = MainMenuController.SoftDotSprite();
            ring.raycastTarget = false;
            return marker;
        }

        void Update()
        {
            if (!m_UiBuilt) BuildUi();

            if (ReadBack())
            {
                ReturnToMenu();
                return;
            }
            if (ReadReset())
                OnReset();
            if (ReadUndo())
                OnUndo();

            if (ReadPointer(out var pos, out var pressed, out var held))
            {
                if (held)
                    TrackPointer(pos);

                if (pressed)
                {
                    if (!m_Complete)
                        CaptureCorner(pos);
                    else
                        CaptureMappedClick(pos);
                }
            }

            DrawQuad();
            RefreshGuideColors();
        }

        static bool ReadBack()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) return true;
#pragma warning disable CS0618
            return Input.GetKeyDown(KeyCode.Escape);
#pragma warning restore CS0618
        }

        static bool ReadReset()
        {
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) return true;
#pragma warning disable CS0618
            return Input.GetKeyDown(KeyCode.Space);
#pragma warning restore CS0618
        }

        static bool ReadUndo()
        {
            var mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.wasPressedThisFrame) return true;
#pragma warning disable CS0618
            return Input.GetMouseButtonDown(1);
#pragma warning restore CS0618
        }

        static bool ReadPointer(out Vector2 pos, out bool pressed, out bool held)
        {
            // Prefer Input System mouse.
            var mouse = Mouse.current;
            if (mouse != null)
            {
                pos = mouse.position.ReadValue();
                pressed = mouse.leftButton.wasPressedThisFrame;
                held = mouse.leftButton.isPressed;
                return true;
            }

            // Pen / generic pointer (some IR frames).
            var pen = Pen.current;
            if (pen != null)
            {
                pos = pen.position.ReadValue();
                pressed = pen.tip.wasPressedThisFrame;
                held = pen.tip.isPressed;
                return true;
            }

            var pointer = Pointer.current;
            if (pointer != null)
            {
                pos = pointer.position.ReadValue();
                pressed = pointer.press.wasPressedThisFrame;
                held = pointer.press.isPressed;
                return true;
            }

            var touch = Touchscreen.current;
            if (touch != null)
            {
                var t = touch.primaryTouch;
                pos = t.position.ReadValue();
                pressed = t.press.wasPressedThisFrame;
                held = t.press.isPressed;
                return true;
            }

            // Legacy Input Manager fallback (activeInputHandler = Both).
#pragma warning disable CS0618
            pos = Input.mousePosition;
            pressed = Input.GetMouseButtonDown(0);
            held = Input.GetMouseButton(0);
#pragma warning restore CS0618
            return true;
        }

        void TrackPointer(Vector2 rawPixels)
        {
            PlaceScreen(m_RawHit, rawPixels);
            m_RawHit.gameObject.SetActive(true);

            if (m_Complete && EnsureHomography())
            {
                var mapped = MapClamped(rawPixels);
                PlaceScreen(m_MappedHit, mapped);
                m_MappedHit.gameObject.SetActive(true);
                PlaceEdge(m_LinkEdge.rectTransform, rawPixels, mapped);
                m_LinkEdge.enabled = true;
                RefreshState(rawPixels, mapped);
            }
            else
            {
                m_MappedHit.gameObject.SetActive(false);
                m_LinkEdge.enabled = false;
                RefreshState(rawPixels);
            }
        }

        void CaptureCorner(Vector2 screenPixels)
        {
            if (m_NextCorner >= 4) return;

            var n = IrTouchCalibration.ScreenToNormalized(screenPixels);
            m_Working.SetCorner(m_NextCorner, n);
            PlaceNormalized(m_SampleMarkers[m_NextCorner], n);
            m_SampleMarkers[m_NextCorner].gameObject.SetActive(true);
            SpawnTrail(screenPixels, new Color(0.05f, 0.95f, 1f, 0.95f), 18f);

            PlaceScreen(m_RawHit, screenPixels);
            m_RawHit.gameObject.SetActive(true);
            m_MappedHit.gameObject.SetActive(false);
            m_LinkEdge.enabled = false;

            m_NextCorner++;
            if (m_NextCorner >= 4)
                CompleteCorners();
            else
                RefreshState(screenPixels);
        }

        void CompleteCorners()
        {
            m_Working.isValid = true;
            if (!IrTouchCalibration.TryBuildHomography(m_Working, out m_LiveHomography))
            {
                m_Complete = false;
                m_Working.isValid = false;
                m_LiveHomography = null;
                m_Saved = false;
                if (m_State != null) m_State.text = "INVALID QUAD";
                return;
            }

            m_Complete = true;
            m_Saved = IrTouchCalibration.Save(m_Working);
            RefreshState();
            Debug.Log($"[IrTouch] Four corners saved ({m_Saved}) to {IrTouchCalibration.FilePath}");
        }

        void CaptureMappedClick(Vector2 rawPixels)
        {
            if (!EnsureHomography())
            {
                RefreshState(rawPixels);
                return;
            }

            PlaceScreen(m_RawHit, rawPixels);
            m_RawHit.gameObject.SetActive(true);
            SpawnTrail(rawPixels, new Color(1f, 1f, 1f, 0.85f), 14f);

            var mapped = MapClamped(rawPixels);
            PlaceScreen(m_MappedHit, mapped);
            m_MappedHit.gameObject.SetActive(true);
            SpawnTrail(mapped, new Color(1f, 0.92f, 0.05f, 0.95f), 22f);
            PlaceEdge(m_LinkEdge.rectTransform, rawPixels, mapped);
            m_LinkEdge.enabled = true;
            RefreshState(rawPixels, mapped);
        }

        bool EnsureHomography()
        {
            if (m_LiveHomography != null) return true;
            return IrTouchCalibration.TryBuildHomography(m_Working, out m_LiveHomography);
        }

        Vector2 MapClamped(Vector2 rawPixels)
        {
            var mapped = IrTouchCalibration.MapWithHomography(m_LiveHomography, rawPixels);
            mapped.x = Mathf.Clamp(mapped.x, 0f, Screen.width);
            mapped.y = Mathf.Clamp(mapped.y, 0f, Screen.height);
            return mapped;
        }

        void SpawnTrail(Vector2 screenPixels, Color color, float size)
        {
            if (m_CanvasRoot == null) return;
            var n = IrTouchCalibration.ScreenToNormalized(screenPixels);
            var dot = MakeDot(m_CanvasRoot, "Trail", n, size, color);
            m_Trail.Add(dot.gameObject);
            while (m_Trail.Count > 24)
            {
                var old = m_Trail[0];
                m_Trail.RemoveAt(0);
                if (old != null) Destroy(old);
            }
        }

        static void PlaceNormalized(RectTransform rect, Vector2 normalized)
        {
            if (rect == null) return;
            rect.anchorMin = rect.anchorMax = normalized;
            rect.anchoredPosition = Vector2.zero;
        }

        static void PlaceScreen(RectTransform rect, Vector2 screenPixels)
        {
            PlaceNormalized(rect, IrTouchCalibration.ScreenToNormalized(screenPixels));
        }

        void OnUndo()
        {
            if (m_NextCorner <= 0) return;
            m_NextCorner--;
            m_Complete = false;
            m_Saved = false;
            m_Working.isValid = false;
            m_LiveHomography = null;
            if (m_SampleMarkers[m_NextCorner] != null)
                m_SampleMarkers[m_NextCorner].gameObject.SetActive(false);
            ClearTransientMarks();
            RebuildCornerTrails();
            RefreshState();
        }

        void OnReset()
        {
            m_Working = new IrTouchCalibrationData();
            m_NextCorner = 0;
            m_Complete = false;
            m_Saved = false;
            m_LiveHomography = null;
            for (int i = 0; i < 4; i++)
            {
                if (m_SampleMarkers[i] != null)
                    m_SampleMarkers[i].gameObject.SetActive(false);
            }
            ClearTransientMarks();
            ClearTrails();
            RefreshState();
        }

        void ClearTransientMarks()
        {
            if (m_RawHit != null) m_RawHit.gameObject.SetActive(false);
            if (m_MappedHit != null) m_MappedHit.gameObject.SetActive(false);
            if (m_LinkEdge != null) m_LinkEdge.enabled = false;
        }

        void ClearTrails()
        {
            for (int i = 0; i < m_Trail.Count; i++)
            {
                if (m_Trail[i] != null) Destroy(m_Trail[i]);
            }
            m_Trail.Clear();
        }

        void RebuildCornerTrails()
        {
            ClearTrails();
            for (int i = 0; i < m_NextCorner; i++)
            {
                var p = IrTouchCalibration.NormalizedToScreen(m_Working.Corners[i]);
                SpawnTrail(p, new Color(0.05f, 0.95f, 1f, 0.95f), 18f);
            }
        }

        void RefreshState(Vector2? raw = null, Vector2? mapped = null)
        {
            if (m_State == null) return;

            if (!m_Complete)
            {
                m_State.text = m_NextCorner >= 4 ? "INVALID QUAD" : $"CORNER {m_NextCorner + 1} / 4";
                return;
            }

            if (raw.HasValue)
            {
                var mappedPt = mapped ?? (EnsureHomography() ? MapClamped(raw.Value) : raw.Value);
                var r = IrTouchCalibration.ScreenToNormalized(raw.Value);
                var m = IrTouchCalibration.ScreenToNormalized(mappedPt);
                m_State.text = $"{(m_Saved ? "SAVED" : "MAP")}\n{r.x:0.00},{r.y:0.00} → {m.x:0.00},{m.y:0.00}";
                return;
            }

            m_State.text = m_Saved ? "SAVED" : "READY";
        }

        void RefreshGuideColors()
        {
            for (int i = 0; i < 4; i++)
            {
                if (m_GuideMarkers[i] == null) continue;
                var img = m_GuideMarkers[i].GetComponentInChildren<Image>();
                if (img == null) continue;
                bool current = i == m_NextCorner && !m_Complete;
                bool done = i < m_NextCorner || m_Complete;
                img.color = current
                    ? new Color(1f, 0.92f, 0.05f, 1f)
                    : done
                        ? new Color(0.05f, 0.95f, 1f, 0.85f)
                        : new Color(1f, 1f, 1f, 0.45f);
            }
        }

        void DrawQuad()
        {
            int count = Mathf.Min(m_NextCorner, 4);
            for (int i = 0; i < 4; i++)
            {
                if (m_QuadEdges[i] == null) continue;
                bool show = count >= 2 && i < count && (i + 1 < count || count == 4);
                m_QuadEdges[i].enabled = show;
                if (!show) continue;
                int a = i;
                int b = (i + 1) % 4;
                if (count < 4 && b >= count) { m_QuadEdges[i].enabled = false; continue; }
                PlaceEdge(
                    m_QuadEdges[i].rectTransform,
                    IrTouchCalibration.NormalizedToScreen(m_Working.Corners[a]),
                    IrTouchCalibration.NormalizedToScreen(m_Working.Corners[b]));
            }
        }

        static void PlaceEdge(RectTransform edge, Vector2 screenA, Vector2 screenB)
        {
            if (edge == null) return;
            float w = Mathf.Max(1, Screen.width);
            float h = Mathf.Max(1, Screen.height);
            var mid = (screenA + screenB) * 0.5f;
            var delta = screenB - screenA;
            edge.anchorMin = edge.anchorMax = new Vector2(mid.x / w, mid.y / h);
            edge.pivot = new Vector2(0.5f, 0.5f);
            edge.sizeDelta = new Vector2(Mathf.Max(1f, delta.magnitude), 3f);
            edge.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        }

        void ReturnToMenu()
        {
            SceneFader.Ensure().FadeToScene(GameManager.MainMenuSceneName);
        }
    }
}
