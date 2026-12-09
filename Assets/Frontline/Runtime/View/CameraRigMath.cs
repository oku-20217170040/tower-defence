using UnityEngine;

namespace Frontline.Runtime
{
    /// <summary>
    /// Uc kamera kademesi (11 Aralik 2026, docs/notes/2026-12-10-kamera-ve-ui-
    /// arastirmasi.md bolum 3): Yakin = hassas kurulum, Oyun = ACILIS kademesi,
    /// Taktik = haritanin tam genisligi. Surekli zoom yok; kademe atlanir.
    /// </summary>
    public enum CameraTier { Close = 0, Game = 1, Tactical = 2 }

    /// <summary>
    /// Kademe tablosu ve mesafeye bagli sabitler. Saf: MapCamera bunlari
    /// okur, testler (CameraRigMathTests) kamerasiz sinar.
    /// </summary>
    public static class CameraTiers
    {
        public const int Count = 3;
        public const CameraTier Opening = CameraTier.Game;

        /// <summary>Dikey gorus acisi: dar FOV = az bozulma, diorama hissi.</summary>
        public const float FieldOfView = 30f;

        /// <summary>Yaw siniri (derece): dikey koridor okunur kalsin.</summary>
        public const float MaxYaw = 20f;

        /// <summary>Alt kenarda HUD icin birakilan bosluk (hucre): us alt cubuga yapismasin.</summary>
        public const float HudMarginCells = 1.5f;

        // Odak satirinda gorunen zemin genisligi (hucre) ve zeminden egim (derece).
        private static readonly float[] Widths = { 9.5f, 13f, 20f };
        private static readonly float[] Pitches = { 52f, 58f, 66f };

        public static float WidthCells(CameraTier tier) { return Widths[(int)tier]; }
        public static float Pitch(CameraTier tier) { return Pitches[(int)tier]; }

        /// <summary>
        /// Kademeyi bir adim kaydirir (negatif = yaklas, pozitif = uzaklas);
        /// uclarda kalir. Bir hareket bir adim.
        /// </summary>
        public static CameraTier Step(CameraTier tier, int direction)
        {
            int next = (int)tier + (direction > 0 ? 1 : direction < 0 ? -1 : 0);
            if (next < 0) next = 0;
            if (next > Count - 1) next = Count - 1;
            return (CameraTier)next;
        }

        /// <summary>Yakin kesme duzlemi: mesafenin %10'u, en az 1.</summary>
        public static float Near(float distance) { return Mathf.Max(1f, distance * 0.1f); }

        /// <summary>Uzak kesme duzlemi.</summary>
        public static float Far(float distance) { return distance * 2.6f; }

        public static float FogStart(float distance) { return distance * 1.15f; }
        public static float FogEnd(float distance) { return distance * 2.1f; }

        /// <summary>Golge mesafesi: odagin biraz otesine kadar.</summary>
        public static float ShadowDistance(float distance) { return distance + 25f; }
    }

    /// <summary>
    /// Perspektif harita kamerasinin saf hesabi (3D dunya spec'i, bolum 2).
    ///
    /// Koordinatlar: zemin dunya XY duzlemi, gokyuzu -Z. Kamera zemindeki
    /// odak noktasi F (z = 0) etrafinda kurulur:
    ///   forward  = Rz(yaw) * (0, cos e, sin e)     (e = zeminden egim)
    ///   konum    = F - forward * d
    ///   rotasyon = LookRotation(forward, Vector3.back)   (back = gokyuzu)
    /// Yaw 0'da kamera guneyden kuzeye (+Y) bakar; ekranda x saga, kuzey
    /// yukari gelir - ortografik gorunumle ayni yon.
    ///
    /// MonoBehaviour degil; kamerasiz test edilir (CameraRigMathTests).
    /// </summary>
    public static class CameraRigMath
    {
        /// <summary>LookRotation tekilligine yaklasmamak icin egim tavani.</summary>
        public const float MaxPitch = 75f;

        /// <summary>Egimi [1, MaxPitch] araligina sikistirir.</summary>
        public static float ClampPitch(float pitchDeg)
        {
            return Mathf.Clamp(pitchDeg, 1f, MaxPitch);
        }

        /// <summary>Yaw'i [-maxYaw, +maxYaw] araligina sikistirir.</summary>
        public static float ClampYaw(float yawDeg, float maxYawDeg)
        {
            float m = Mathf.Abs(maxYawDeg);
            return Mathf.Clamp(yawDeg, -m, m);
        }

        /// <summary>Kameranin bakis yonu (birim vektor).</summary>
        public static Vector3 Forward(float pitchDeg, float yawDeg)
        {
            float e = ClampPitch(pitchDeg) * Mathf.Deg2Rad;
            Vector3 f = new Vector3(0f, Mathf.Cos(e), Mathf.Sin(e));
            return Quaternion.Euler(0f, 0f, yawDeg) * f;
        }

        /// <summary>Kameranin rotasyonu: ileri = Forward, yukari = gokyuzu (-Z) tarafi.</summary>
        public static Quaternion Rotation(float pitchDeg, float yawDeg)
        {
            return Quaternion.LookRotation(Forward(pitchDeg, yawDeg), Vector3.back);
        }

        /// <summary>Odak F'ye d mesafeden bakan kameranin konumu.</summary>
        public static Vector3 Position(Vector2 focus, float pitchDeg, float yawDeg, float distance)
        {
            return new Vector3(focus.x, focus.y, 0f) - Forward(pitchDeg, yawDeg) * distance;
        }

        /// <summary>
        /// Odak satirinda <paramref name="width"/> birim zemin genisligi
        /// gostermek icin gereken mesafe:
        ///   h = atan(tan(FOV/2) * aspect),  d = (W/2) / tan(h).
        /// </summary>
        public static float DistanceForWidth(float width, float verticalFovDeg, float aspect)
        {
            if (aspect <= 0f) aspect = 9f / 16f;
            float tanHalfH = Mathf.Tan(verticalFovDeg * 0.5f * Mathf.Deg2Rad) * aspect;
            return width * 0.5f / tanHalfH;
        }

        /// <summary>
        /// Yaw 0'da, duz zeminde gorunen alanin odaga gore yakin (guney) ve
        /// uzak (kuzey) uzantisi. Ust kenar isini ufka bakiyorsa uzak uzanti
        /// sonsuz olur (float.PositiveInfinity).
        /// </summary>
        public static void GroundExtents(float pitchDeg, float verticalFovDeg, float distance,
                                         out float nearExtent, out float farExtent)
        {
            float e = ClampPitch(pitchDeg) * Mathf.Deg2Rad;
            float half = verticalFovDeg * 0.5f * Mathf.Deg2Rad;
            float height = distance * Mathf.Sin(e);
            float back = distance * Mathf.Cos(e);

            nearExtent = back - height / Mathf.Tan(e + half);

            float low = e - half;
            farExtent = low <= 0f ? float.PositiveInfinity : height / Mathf.Tan(low) - back;
        }

        /// <summary>
        /// Ekranin dort kosesinin zemindeki izinin, odaga gore eksen hizali
        /// sinir kutusu (yaw dahil). Ufku goren isinlar maxDistance'ta kesilir.
        /// </summary>
        public static Rect GroundFootprint(float pitchDeg, float yawDeg, float distance,
                                           float verticalFovDeg, float aspect, float maxDistance)
        {
            if (aspect <= 0f) aspect = 9f / 16f;

            Quaternion rot = Rotation(pitchDeg, yawDeg);
            Vector3 forward = rot * Vector3.forward;
            Vector3 right = rot * Vector3.right;
            Vector3 up = rot * Vector3.up;
            Vector3 origin = -forward * distance;   // odak orijinde

            float tanV = Mathf.Tan(verticalFovDeg * 0.5f * Mathf.Deg2Rad);
            float tanH = tanV * aspect;

            float minX = float.MaxValue, minY = float.MaxValue;
            float maxX = float.MinValue, maxY = float.MinValue;

            for (int sx = -1; sx <= 1; sx += 2)
            for (int sy = -1; sy <= 1; sy += 2)
            {
                Vector3 dir = (forward + right * (sx * tanH) + up * (sy * tanV)).normalized;

                float t = dir.z > 1e-4f ? -origin.z / dir.z : maxDistance;
                if (t > maxDistance) t = maxDistance;

                Vector3 hit = origin + dir * t;
                if (hit.x < minX) minX = hit.x;
                if (hit.x > maxX) maxX = hit.x;
                if (hit.y < minY) minY = hit.y;
                if (hit.y > maxY) maxY = hit.y;
            }

            return Rect.MinMaxRect(minX, minY, maxX, maxY);
        }

        /// <summary>
        /// Odak F'yi harita dikdortgeni icinde tutar (spec imzasi, yaw 0):
        /// gorunum odaktan asagi nearExtent, yukari farExtent, yanlara
        /// halfWidth uzanir. Harita kenarindan en fazla overshoot kadar
        /// otesi gorunebilir. Bir eksende gorunum haritadan buyukse o eksende
        /// ortalanir (MapCamera.ClampCenter ile ayni kural).
        /// </summary>
        public static Vector2 ClampFocus(Vector2 focus, Rect rect, float nearExtent, float farExtent,
                                         float halfWidth, float overshoot)
        {
            Rect footprint = Rect.MinMaxRect(-halfWidth, -nearExtent, halfWidth, farExtent);
            return ClampFocus(focus, rect, footprint, overshoot);
        }

        /// <summary>
        /// Genel bicim: footprint = gorunen alanin odaga gore sinir kutusu
        /// (GroundFootprint). Yaw'li gorunumde de dogru calisir.
        /// </summary>
        public static Vector2 ClampFocus(Vector2 focus, Rect rect, Rect footprint, float overshoot)
        {
            float x = ClampAxis(focus.x, rect.xMin - overshoot, rect.xMax + overshoot,
                                footprint.xMin, footprint.xMax);
            float y = ClampAxis(focus.y, rect.yMin - overshoot, rect.yMax + overshoot,
                                footprint.yMin, footprint.yMax);
            return new Vector2(x, y);
        }

        /// <summary>
        /// Yaw'li sikistirma: hesap KAMERA eksenlerinde yapilir. Harita
        /// dikdortgeni -yaw kadar dondurulur, eksen hizali sinir kutusu
        /// alinir ve odak o kutuda spec imzasiyla (yakin/uzak/yari genislik)
        /// sikistirilir, sonra geri dondurulur. Dunya eksenlerinde sikistirmak
        /// (gorunum izinin sinir kutusuyla) yaw +-30'da kose hucreleri ekrana
        /// getirilemez yapiyordu; bu bicimde her hucreye ulasilir. Yaw 0'da
        /// spec imzasiyla birebir aynidir.
        /// </summary>
        public static Vector2 ClampFocusRotated(Vector2 focus, Rect rect, float yawDeg,
                                                float nearExtent, float farExtent,
                                                float halfWidth, float overshoot)
        {
            if (Mathf.Abs(yawDeg) < 1e-4f)
                return ClampFocus(focus, rect, nearExtent, farExtent, halfWidth, overshoot);

            Quaternion toCamera = Quaternion.Euler(0f, 0f, -yawDeg);
            Quaternion toWorld = Quaternion.Euler(0f, 0f, yawDeg);

            float minX = float.MaxValue, minY = float.MaxValue;
            float maxX = float.MinValue, maxY = float.MinValue;
            Vector2[] corners =
            {
                new Vector2(rect.xMin, rect.yMin), new Vector2(rect.xMax, rect.yMin),
                new Vector2(rect.xMin, rect.yMax), new Vector2(rect.xMax, rect.yMax),
            };
            foreach (Vector2 c in corners)
            {
                Vector3 r = toCamera * (Vector3)c;
                if (r.x < minX) minX = r.x;
                if (r.x > maxX) maxX = r.x;
                if (r.y < minY) minY = r.y;
                if (r.y > maxY) maxY = r.y;
            }

            Rect rotated = Rect.MinMaxRect(minX, minY, maxX, maxY);
            Vector2 local = toCamera * (Vector3)focus;
            Vector2 clamped = ClampFocus(local, rotated, nearExtent, farExtent, halfWidth, overshoot);
            return toWorld * (Vector3)clamped;
        }

        private static float ClampAxis(float value, float lo, float hi, float offMin, float offMax)
        {
            float min = lo - offMin;    // gorunumun alt kenari lo'nun altina inmesin
            float max = hi - offMax;    // ust kenari hi'yi asmasin

            if (min > max)
            {
                // Gorunum bu eksende sinirdan buyuk: gorunum merkezini
                // sinir merkezine oturt.
                return (lo + hi) * 0.5f - (offMin + offMax) * 0.5f;
            }

            return Mathf.Clamp(value, min, max);
        }
    }
}
