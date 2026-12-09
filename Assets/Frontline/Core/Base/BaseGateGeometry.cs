using System;
using System.Collections.Generic;

namespace Frontline.Core
{
    /// <summary>Us hucresine gore hucre cinsinden bir nokta.</summary>
    public struct GatePoint
    {
        public float X;
        public float Y;

        public GatePoint(float x, float y)
        {
            X = x;
            Y = y;
        }
    }

    /// <summary>
    /// Ussun TEK KAPISI ve cevresindeki halka yolun geometrisi (11 Kasim 2026,
    /// Serhat): "base'e sadece bir kapidan girilebilsin... dusmanlar dolanip
    /// kapidan girsin, sadece kapidan girildiginde hasar alsin."
    ///
    /// Butun koordinatlar US HUCRESININ MERKEZINE gore, hucre cinsindendir
    /// (+X sag, +Y kuzey / haritanin ustu). Saf matematik - Unity yok, test
    /// edilebilir.
    ///
    /// Sayilar gorselden gelir (tools/blender/library/base.py); gorsel
    /// degisirse buradaki sabitler de degismeli:
    ///   1 model birimi = 2,2 hucre, egim 25 derece (zemin Y'de 0,906 sikisir),
    ///   yol merkezi yaricapi 0,74 model birimi, kapi yapinin kuzey surunda.
    /// </summary>
    public static class BaseGateGeometry
    {
        /// <summary>Yapinin zemin merkezi, us hucresinden ne kadar yukarida.</summary>
        public const float CenterUp = 1.2f;

        /// <summary>Halka yolun MERKEZ cizgisinin yari eksenleri (elips: egik bakis).</summary>
        public const float RoadX = 1.628f;
        public const float RoadY = 1.475f;

        /// <summary>Kapi esigi ve kapinin ici, yapinin merkezine gore yukari.</summary>
        public const float DoorUp = 1.0f;
        public const float InsideUp = 0.62f;

        /// <summary>Bu carpanin icine giren birlik rotasini birakip halka yola yonelir.</summary>
        public const float TriggerFactor = 1.5f;

        /// <summary>Bu carpanin icindeki hucreler usse aittir: kule kurulamaz.</summary>
        public const float ReserveFactor = 1.25f;

        /// <summary>Kapinin tam onu: bu aci araligindan gelen birlik dolanmaz.</summary>
        public const float FrontHalfAngle = 22f;

        /// <summary>Halka uzerindeki adim (derece). Kucuk adim = yuvarlak yuruyus.</summary>
        public const float StepDegrees = 30f;

        /// <summary>
        /// Noktanin halka yola gore "kac kat uzakta" oldugu: 1 = yolun tam
        /// ustu, 0 = yapinin merkezi.
        /// </summary>
        public static float RoadFactor(float dx, float dy)
        {
            float nx = dx / RoadX;
            float ny = (dy - CenterUp) / RoadY;
            return (float)Math.Sqrt(nx * nx + ny * ny);
        }

        public static bool InTrigger(float dx, float dy)
        {
            return RoadFactor(dx, dy) < TriggerFactor;
        }

        public static bool IsReserved(float dx, float dy)
        {
            return RoadFactor(dx, dy) < ReserveFactor;
        }

        /// <summary>Halka yol uzerinde verilen acidaki nokta (90 = kuzey, kapinin onu).</summary>
        public static GatePoint OnRoad(float degrees)
        {
            double r = degrees * Math.PI / 180.0;
            return new GatePoint((float)(Math.Cos(r) * RoadX),
                                 CenterUp + (float)(Math.Sin(r) * RoadY));
        }

        /// <summary>Kapi esigi: hasarin yazildigi an buraya varildigi andir.</summary>
        public static GatePoint Door
        {
            get { return new GatePoint(0f, CenterUp + DoorUp); }
        }

        /// <summary>Kapinin ici: birlik yapinin altinda kaybolur.</summary>
        public static GatePoint Inside
        {
            get { return new GatePoint(0f, CenterUp + InsideUp); }
        }

        /// <summary>
        /// Birligin bulundugu yerden kapiya yuruyusunu kurar: once halka
        /// yola cikar, yol boyunca KISA taraftan kuzeye dolanir, kapinin
        /// onune gelir, esikten girer.
        ///
        /// Son iki nokta her zaman Door ve Inside'dir; Door'a varis hasar
        /// anidir. Tam guneyden gelen birlik (iki taraf esit) BATIDAN dolanir -
        /// kararsiz kalmasin diye sabit secim.
        /// </summary>
        public static void BuildApproach(float dx, float dy, List<GatePoint> into)
        {
            into.Clear();

            float nx = dx / RoadX;
            float ny = (dy - CenterUp) / RoadY;
            double angle = Math.Atan2(ny, nx) * 180.0 / Math.PI;   // (-180, 180]

            // (-90, 270] araligina al: 90 (kuzey) ortada kalir, iki yan simetrik.
            if (angle <= -90.0) angle += 360.0;

            bool inFront = Math.Abs(angle - 90.0) <= FrontHalfAngle;

            if (!inFront)
            {
                // Halkaya en yakin noktadan gir.
                into.Add(OnRoad((float)angle));

                double step = angle < 90.0 ? StepDegrees : -StepDegrees;
                double a = angle + step;

                while (step > 0 ? a < 90.0 - 1.0 : a > 90.0 + 1.0)
                {
                    into.Add(OnRoad((float)a));
                    a += step;
                }
            }

            into.Add(OnRoad(90f));   // kapinin onu
            into.Add(Door);
            into.Add(Inside);
        }
    }
}
