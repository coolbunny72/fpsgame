using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FPSGame
{
    /// <summary>
    /// Red-cyan anaglyph stereo for red/blue (or red/cyan) 3D glasses.
    /// Left eye → red glass. Right eye → blue/cyan glass (UI is rendered with this eye).
    /// Enabled when config.json → "vr" is true.
    /// </summary>
    [DisallowMultipleComponent]
    public class Anaglyph3D : MonoBehaviour
    {
        const string ShaderName = "FPSGame/Anaglyph3D";
        const float DefaultEyeSeparation = 0.065f;
        const float DefaultConvergence = 12f;
        const float UiPlaneDistance = 0.5f;

        struct CanvasState
        {
            public Canvas canvas;
            public RenderMode mode;
            public Camera worldCamera;
            public float planeDistance;
        }

        Camera m_Source;
        Camera m_Left;
        Camera m_Right;
        RenderTexture m_LeftRt;
        RenderTexture m_RightRt;
        Material m_Material;
        Camera m_WeaponOverlay;
        int m_WeaponLayer = -1;
        int m_SavedCullingMask;
        CameraClearFlags m_SavedClearFlags;
        Color m_SavedBackgroundColor;
        bool m_Active;
        int m_RtWidth;
        int m_RtHeight;
        readonly List<CanvasState> m_BoundCanvases = new List<CanvasState>(16);
        float m_NextUiScan;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void BootstrapSceneCameras()
        {
            if (!Application.isPlaying) return;
            if (GameConfig.Current == null || !GameConfig.Current.vr) return;
            // IR calibration needs a clean mono view for corner markers / pointer accuracy.
            if (IrTouchCalibration.IsActiveScene) return;

            var main = Camera.main;
            if (main == null) return;
            if (main.GetComponent<CombatCamera>() != null) return;
            if (main.GetComponent<Anaglyph3D>() != null) return;
            main.gameObject.AddComponent<Anaglyph3D>();
        }

        void OnEnable()
        {
            if (!Application.isPlaying
                || GameConfig.Current == null
                || !GameConfig.Current.vr
                || IrTouchCalibration.IsActiveScene)
            {
                enabled = false;
                return;
            }

            m_Source = GetComponent<Camera>();
            if (m_Source == null)
            {
                enabled = false;
                return;
            }

            if (GetComponent<CombatCamera>() != null) return;
            Begin();
        }

        void OnDisable() => End();

        void OnDestroy() => End();

        /// <summary>Called by <see cref="CombatCamera"/> after the weapon overlay is ready.</summary>
        public void Begin()
        {
            if (!Application.isPlaying
                || GameConfig.Current == null
                || !GameConfig.Current.vr
                || IrTouchCalibration.IsActiveScene)
                return;

            m_Source = GetComponent<Camera>();
            if (m_Source == null) return;
            if (!EnsureMaterial())
            {
                Debug.LogWarning("[Anaglyph3D] Missing shader FPSGame/Anaglyph3D — leaving mono view.");
                return;
            }

            End();
            Activate();
        }

        void LateUpdate()
        {
            if (!m_Active || m_Source == null || m_Left == null || m_Right == null) return;

            EnsureRenderTextures();
            SyncEye(m_Left, -1f);
            SyncEye(m_Right, 1f);

            // HUD / menu canvases may spawn after Activate — keep them on the blue-eye camera.
            if (Time.unscaledTime >= m_NextUiScan)
            {
                m_NextUiScan = Time.unscaledTime + 0.5f;
                BindUiToBlueEye();
            }
        }

        void Activate()
        {
            if (m_Active) return;

            m_SavedCullingMask = m_Source.cullingMask;
            m_SavedClearFlags = m_Source.clearFlags;
            m_SavedBackgroundColor = m_Source.backgroundColor;
            m_WeaponLayer = LayerMask.NameToLayer(CombatCamera.WeaponLayerName);
            CacheWeaponOverlay();

            if (m_WeaponOverlay != null)
            {
                var stack = m_Source.GetUniversalAdditionalCameraData().cameraStack;
                if (stack != null) stack.Remove(m_WeaponOverlay);
                m_WeaponOverlay.enabled = false;
                if (m_WeaponLayer >= 0)
                    m_Source.cullingMask |= 1 << m_WeaponLayer;
            }

            m_Left = CreateEyeCamera("AnaglyphLeftEye");
            m_Right = CreateEyeCamera("AnaglyphRightEye");
            EnsureRenderTextures();
            m_Left.targetTexture = m_LeftRt;
            m_Right.targetTexture = m_RightRt;

            // Present camera: compose anaglyph. UI goes into the blue/right eye RT.
            m_Source.cullingMask = 0;
            m_Source.clearFlags = CameraClearFlags.SolidColor;
            m_Source.backgroundColor = Color.black;
            BindUiToBlueEye();
            m_NextUiScan = Time.unscaledTime + 0.25f;

            RenderPipelineManager.endCameraRendering += OnEndCameraRendering;
            m_Active = true;
            Debug.Log("[Anaglyph3D] Red-cyan stereo + UI on blue eye (config.json vr=true).");
        }

        void End()
        {
            if (!m_Active && m_Left == null && m_Right == null)
            {
                RestoreUiCanvases();
                return;
            }

            RenderPipelineManager.endCameraRendering -= OnEndCameraRendering;
            RestoreUiCanvases();

            if (m_Source != null)
            {
                if (m_SavedCullingMask != 0)
                    m_Source.cullingMask = m_SavedCullingMask;
                m_Source.clearFlags = m_SavedClearFlags;
                m_Source.backgroundColor = m_SavedBackgroundColor;
                if (m_WeaponLayer >= 0)
                    m_Source.cullingMask &= ~(1 << m_WeaponLayer);

                if (m_WeaponOverlay != null)
                {
                    m_WeaponOverlay.enabled = true;
                    var stack = m_Source.GetUniversalAdditionalCameraData().cameraStack;
                    if (stack != null && !stack.Contains(m_WeaponOverlay))
                        stack.Add(m_WeaponOverlay);
                }
            }

            DestroyEye(ref m_Left);
            DestroyEye(ref m_Right);
            ReleaseRt(ref m_LeftRt);
            ReleaseRt(ref m_RightRt);

            if (m_Material != null)
            {
                Destroy(m_Material);
                m_Material = null;
            }

            m_Active = false;
        }

        void BindUiToBlueEye()
        {
            if (m_Right == null) return;

            float plane = Mathf.Max(UiPlaneDistance, m_Right.nearClipPlane + 0.05f);
            var canvases = ObjectFind.All<Canvas>(includeInactive: true);
            for (int i = 0; i < canvases.Length; i++)
            {
                var canvas = canvases[i];
                if (canvas == null) continue;

                // Already on the blue-eye camera.
                if (canvas.renderMode == RenderMode.ScreenSpaceCamera && canvas.worldCamera == m_Right)
                {
                    canvas.planeDistance = plane;
                    continue;
                }

                // Only screen overlays (menus / HUD / fader). Leave world-space UI alone.
                if (canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;

                bool tracked = false;
                for (int t = 0; t < m_BoundCanvases.Count; t++)
                {
                    if (m_BoundCanvases[t].canvas == canvas)
                    {
                        tracked = true;
                        break;
                    }
                }
                if (!tracked)
                {
                    m_BoundCanvases.Add(new CanvasState
                    {
                        canvas = canvas,
                        mode = RenderMode.ScreenSpaceOverlay,
                        worldCamera = canvas.worldCamera,
                        planeDistance = canvas.planeDistance
                    });
                }

                // Blue/cyan glass eye — UI is encoded in the anaglyph G/B channels.
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = m_Right;
                canvas.planeDistance = plane;
            }
        }

        void RestoreUiCanvases()
        {
            for (int i = 0; i < m_BoundCanvases.Count; i++)
            {
                var state = m_BoundCanvases[i];
                if (state.canvas == null) continue;
                state.canvas.renderMode = state.mode;
                state.canvas.worldCamera = state.worldCamera;
                state.canvas.planeDistance = state.planeDistance;
            }
            m_BoundCanvases.Clear();
        }

        void CacheWeaponOverlay()
        {
            m_WeaponOverlay = null;
            var t = transform.Find("WeaponCamera");
            if (t != null) m_WeaponOverlay = t.GetComponent<Camera>();
        }

        Camera CreateEyeCamera(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var cam = go.AddComponent<Camera>();
            cam.CopyFrom(m_Source);
            cam.targetTexture = null;
            cam.enabled = true;
            cam.depth = m_Source.depth - 2f;
            cam.cullingMask = m_SavedCullingMask != 0 ? m_SavedCullingMask : ~0;
            if (m_WeaponLayer >= 0)
                cam.cullingMask |= 1 << m_WeaponLayer;
            cam.clearFlags = m_SavedClearFlags != 0 ? m_SavedClearFlags : CameraClearFlags.Skybox;
            cam.backgroundColor = m_SavedBackgroundColor;
            cam.allowHDR = m_Source.allowHDR;
            cam.allowMSAA = false;

            var data = cam.GetUniversalAdditionalCameraData();
            data.renderType = CameraRenderType.Base;
            data.renderPostProcessing = m_Source.GetUniversalAdditionalCameraData().renderPostProcessing;
            data.cameraStack.Clear();
            return cam;
        }

        void SyncEye(Camera eye, float side)
        {
            float half = DefaultEyeSeparation * 0.5f * side;
            eye.transform.localPosition = new Vector3(half, 0f, 0f);
            eye.fieldOfView = m_Source.fieldOfView;
            eye.nearClipPlane = m_Source.nearClipPlane;
            eye.farClipPlane = m_Source.farClipPlane;
            eye.orthographic = m_Source.orthographic;
            eye.orthographicSize = m_Source.orthographicSize;

            Vector3 converge = m_Source.transform.position + m_Source.transform.forward * DefaultConvergence;
            eye.transform.rotation = Quaternion.LookRotation(converge - eye.transform.position, m_Source.transform.up);
            eye.targetTexture = side < 0f ? m_LeftRt : m_RightRt;
        }

        void EnsureRenderTextures()
        {
            int w = Mathf.Max(8, Screen.width);
            int h = Mathf.Max(8, Screen.height);
            if (m_LeftRt != null && m_RtWidth == w && m_RtHeight == h) return;

            ReleaseRt(ref m_LeftRt);
            ReleaseRt(ref m_RightRt);
            m_RtWidth = w;
            m_RtHeight = h;
            m_LeftRt = CreateRt(w, h, "AnaglyphLeftRT");
            m_RightRt = CreateRt(w, h, "AnaglyphRightRT");
            if (m_Left != null) m_Left.targetTexture = m_LeftRt;
            if (m_Right != null) m_Right.targetTexture = m_RightRt;
        }

        static RenderTexture CreateRt(int w, int h, string name)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32)
            {
                name = name,
                antiAliasing = 1,
                filterMode = FilterMode.Bilinear
            };
            rt.Create();
            return rt;
        }

        static void ReleaseRt(ref RenderTexture rt)
        {
            if (rt == null) return;
            rt.Release();
            Destroy(rt);
            rt = null;
        }

        static void DestroyEye(ref Camera cam)
        {
            if (cam == null) return;
            if (cam.gameObject != null) Destroy(cam.gameObject);
            cam = null;
        }

        bool EnsureMaterial()
        {
            if (m_Material != null) return true;
            var shader = Shader.Find(ShaderName);
            if (shader == null) return false;
            m_Material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            return true;
        }

        void OnEndCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            if (!m_Active || camera != m_Source || m_Material == null) return;
            if (m_LeftRt == null || m_RightRt == null) return;
            if (m_Left == null || m_Right == null) return;

            m_Material.SetTexture("_LeftTex", m_LeftRt);
            m_Material.SetTexture("_RightTex", m_RightRt);

            var cmd = CommandBufferPool.Get("Anaglyph3D Present");
            RenderTargetIdentifier dest = m_Source.targetTexture != null
                ? m_Source.targetTexture
                : BuiltinRenderTextureType.CameraTarget;
            cmd.Blit(m_LeftRt, dest, m_Material);
            context.ExecuteCommandBuffer(cmd);
            CommandBufferPool.Release(cmd);
        }
    }
}
