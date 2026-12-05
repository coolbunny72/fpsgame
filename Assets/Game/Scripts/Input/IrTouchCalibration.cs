using System;
using System.IO;
using UnityEngine;

namespace FPSGame
{
    /// <summary>
    /// Four IR-touch-frame corner samples (normalized screen 0–1) mapped to the full computer screen.
    /// Corner order: TopLeft, TopRight, BottomRight, BottomLeft.
    /// </summary>
    [Serializable]
    public class IrTouchCalibrationData
    {
        public Vector2 topLeft;
        public Vector2 topRight;
        public Vector2 bottomRight;
        public Vector2 bottomLeft;
        public bool isValid;

        public Vector2[] Corners => new[] { topLeft, topRight, bottomRight, bottomLeft };

        public void SetCorner(int index, Vector2 normalized)
        {
            switch (index)
            {
                case 0: topLeft = normalized; break;
                case 1: topRight = normalized; break;
                case 2: bottomRight = normalized; break;
                case 3: bottomLeft = normalized; break;
            }
        }
    }

    /// <summary>
    /// Loads/saves IR frame calibration and maps raw pointer positions into screen space.
    /// </summary>
    public static class IrTouchCalibration
    {
        public const string FileName = "ir_touch_calibration.json";
        public const string SceneName = "IrTouchCalibration";
        public const string ScenePath = "Assets/Game/Scenes/IrTouchCalibration.unity";

        /// <summary>True when the active scene is the IR frame calibration scene.</summary>
        public static bool IsActiveScene
        {
            get
            {
                var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
                if (!scene.IsValid()) return false;
                if (scene.name == SceneName) return true;
                var path = scene.path != null ? scene.path.Replace('\\', '/') : string.Empty;
                return path.EndsWith("/IrTouchCalibration.unity", System.StringComparison.OrdinalIgnoreCase);
            }
        }

        static readonly string[] CornerLabels =
        {
            "TOP LEFT",
            "TOP RIGHT",
            "BOTTOM RIGHT",
            "BOTTOM LEFT"
        };

        static IrTouchCalibrationData s_Data;
        static float[] s_Homography; // 8 coeffs: a,b,c,d,e,f,g,h
        static bool s_HomographyReady;

        public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        public static string CornerLabel(int index)
        {
            if (index < 0 || index >= CornerLabels.Length) return "CORNER";
            return CornerLabels[index];
        }

        public static IrTouchCalibrationData Current
        {
            get
            {
                if (s_Data == null) Load();
                return s_Data;
            }
        }

        public static bool IsActive => Current != null && Current.isValid && s_HomographyReady;

        public static void Invalidate()
        {
            s_Data = null;
            s_Homography = null;
            s_HomographyReady = false;
        }

        public static void Load()
        {
            s_Data = new IrTouchCalibrationData();
            s_HomographyReady = false;
            try
            {
                if (File.Exists(FilePath))
                {
                    var loaded = JsonUtility.FromJson<IrTouchCalibrationData>(File.ReadAllText(FilePath));
                    if (loaded != null) s_Data = loaded;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[IrTouch] Failed to load calibration: {e.Message}");
            }
            RebuildHomography();
        }

        public static bool Save(IrTouchCalibrationData data)
        {
            if (data == null) return false;
            data.isValid = true;
            s_Data = data;
            try
            {
                var dir = Path.GetDirectoryName(FilePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
                File.WriteAllText(FilePath, JsonUtility.ToJson(data, true));
            }
            catch (Exception e)
            {
                Debug.LogError($"[IrTouch] Failed to save calibration: {e.Message}");
                return false;
            }
            RebuildHomography();
            return s_HomographyReady;
        }

        public static void Clear()
        {
            s_Data = new IrTouchCalibrationData();
            s_Homography = null;
            s_HomographyReady = false;
            try
            {
                if (File.Exists(FilePath)) File.Delete(FilePath);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[IrTouch] Failed to delete calibration: {e.Message}");
            }
        }

        /// <summary>
        /// Maps a raw screen-pixel pointer into corrected screen pixels.
        /// No-op unless config.json → irTouch is enabled and a valid calibration exists.
        /// </summary>
        public static Vector2 MapScreenPoint(Vector2 rawPixels)
        {
            if (GameConfig.Current == null || !GameConfig.Current.irTouch)
                return rawPixels;
            if (!IsActive || Screen.width < 1 || Screen.height < 1)
                return rawPixels;

            return MapWithHomography(s_Homography, rawPixels);
        }

        public static bool EventsEnabled =>
            GameConfig.Current != null && GameConfig.Current.irTouch;

        /// <summary>Build a temporary IR→screen homography from four sampled corners (no save).</summary>
        public static bool TryBuildHomography(IrTouchCalibrationData data, out float[] homography)
        {
            homography = null;
            if (data == null) return false;
            var src = data.Corners;
            var dst = new[] { IdealCorner(0), IdealCorner(1), IdealCorner(2), IdealCorner(3) };
            homography = SolveHomography(src, dst);
            return homography != null;
        }

        public static Vector2 MapWithHomography(float[] homography, Vector2 rawPixels)
        {
            if (homography == null || homography.Length < 8 || Screen.width < 1 || Screen.height < 1)
                return rawPixels;
            var n = new Vector2(rawPixels.x / Screen.width, rawPixels.y / Screen.height);
            var m = ApplyHomography(homography, n);
            return new Vector2(m.x * Screen.width, m.y * Screen.height);
        }

        public static Vector2 ScreenToNormalized(Vector2 pixels)
        {
            if (Screen.width < 1 || Screen.height < 1) return Vector2.zero;
            return new Vector2(pixels.x / Screen.width, pixels.y / Screen.height);
        }

        public static Vector2 NormalizedToScreen(Vector2 normalized)
        {
            return new Vector2(normalized.x * Screen.width, normalized.y * Screen.height);
        }

        /// <summary>Ideal screen corners in normalized Unity screen space (Y up).</summary>
        public static Vector2 IdealCorner(int index)
        {
            switch (index)
            {
                case 0: return new Vector2(0f, 1f); // TL
                case 1: return new Vector2(1f, 1f); // TR
                case 2: return new Vector2(1f, 0f); // BR
                default: return new Vector2(0f, 0f); // BL
            }
        }

        static void RebuildHomography()
        {
            s_HomographyReady = false;
            s_Homography = null;
            if (s_Data == null || !s_Data.isValid) return;

            var src = s_Data.Corners;
            var dst = new[]
            {
                IdealCorner(0), IdealCorner(1), IdealCorner(2), IdealCorner(3)
            };
            s_Homography = SolveHomography(src, dst);
            s_HomographyReady = s_Homography != null;
            if (!s_HomographyReady)
                Debug.LogWarning("[IrTouch] Homography solve failed — check that the four points form a valid quad.");
        }

        static Vector2 ApplyHomography(float[] h, Vector2 p)
        {
            float a = h[0], b = h[1], c = h[2];
            float d = h[3], e = h[4], f = h[5];
            float g = h[6], hh = h[7];
            float denom = g * p.x + hh * p.y + 1f;
            if (Mathf.Abs(denom) < 1e-8f) return p;
            return new Vector2((a * p.x + b * p.y + c) / denom, (d * p.x + e * p.y + f) / denom);
        }

        /// <summary>Perspective transform from src[i] → dst[i] (4 point pairs).</summary>
        static float[] SolveHomography(Vector2[] src, Vector2[] dst)
        {
            // 8x9 augmented matrix for [a b c d e f g h]
            var m = new float[8, 9];
            for (int i = 0; i < 4; i++)
            {
                float x = src[i].x, y = src[i].y;
                float u = dst[i].x, v = dst[i].y;
                int r0 = i * 2;
                int r1 = r0 + 1;

                m[r0, 0] = x; m[r0, 1] = y; m[r0, 2] = 1f;
                m[r0, 3] = 0f; m[r0, 4] = 0f; m[r0, 5] = 0f;
                m[r0, 6] = -x * u; m[r0, 7] = -y * u; m[r0, 8] = u;

                m[r1, 0] = 0f; m[r1, 1] = 0f; m[r1, 2] = 0f;
                m[r1, 3] = x; m[r1, 4] = y; m[r1, 5] = 1f;
                m[r1, 6] = -x * v; m[r1, 7] = -y * v; m[r1, 8] = v;
            }

            if (!GaussJordan(m, 8)) return null;

            var h = new float[8];
            for (int i = 0; i < 8; i++)
                h[i] = m[i, 8];
            return h;
        }

        static bool GaussJordan(float[,] a, int n)
        {
            for (int col = 0; col < n; col++)
            {
                int pivot = col;
                float best = Mathf.Abs(a[col, col]);
                for (int row = col + 1; row < n; row++)
                {
                    float v = Mathf.Abs(a[row, col]);
                    if (v > best) { best = v; pivot = row; }
                }
                if (best < 1e-8f) return false;

                if (pivot != col)
                {
                    for (int j = col; j <= n; j++)
                    {
                        float tmp = a[col, j];
                        a[col, j] = a[pivot, j];
                        a[pivot, j] = tmp;
                    }
                }

                float diag = a[col, col];
                for (int j = col; j <= n; j++)
                    a[col, j] /= diag;

                for (int row = 0; row < n; row++)
                {
                    if (row == col) continue;
                    float factor = a[row, col];
                    if (Mathf.Abs(factor) < 1e-12f) continue;
                    for (int j = col; j <= n; j++)
                        a[row, j] -= factor * a[col, j];
                }
            }
            return true;
        }
    }
}
