using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Frontline.Core;

namespace Frontline.Tests
{
    /// <summary>
    /// Us GORSELI ile us GEOMETRISI (Core/BaseGateGeometry) ayni yerde mi?
    /// Birlik hasari kapi esigine (BaseGateGeometry.Door) vardiginda yazar;
    /// modeldeki kapi baska yerdeyse oyuncu birligin duvardan girdigini gorur.
    /// Blender'dan yeni FBX gelince bu test kayma olursa kirmizi yanar.
    ///
    /// Model koordinati: kale prefab'i us hucresinin CenterUp (1,2) hucre
    /// ustunde durur (HomeBaseView.Place), 1 model birimi = 1 hucre (olcek
    /// hucre boyutuyla carpilir, birim hucrede 1).
    /// </summary>
    public sealed class BaseGateAlignmentTests
    {
        private const string Root = "Assets/Frontline/Prefabs3D/base/";

        private static GameObject Load(string name)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + name + ".prefab");
            if (prefab == null) Assert.Ignore("Prefab yok: " + name + " (3D Prefablarini Uret).");
            return prefab;
        }

        private static Transform Find(GameObject root, string prefix)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t != root.transform && t.name.StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase))
                    return t;
            return null;
        }

        private static Bounds BoundsOf(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            Assert.Greater(renderers.Length, 0, "Modelde cizilecek yuzey yok.");
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            return b;
        }

        [Test]
        public void ModeldekiKapi_GeometridekiKapiyla_AyniNokta()
        {
            GameObject castle = Load("home_castle");
            Transform door = Find(castle, "Door");
            Assert.IsNotNull(door, "Kalede 'Door' noktasi yok.");

            // Model merkezi (0,0) us hucresine gore (0, CenterUp); kapi
            // geometride (0, CenterUp + DoorUp). Yani yerel kapi = (0, DoorUp).
            Assert.AreEqual(BaseGateGeometry.Door.X, door.localPosition.x, 0.05f);
            Assert.AreEqual(BaseGateGeometry.Door.Y - BaseGateGeometry.CenterUp,
                            door.localPosition.y, 0.05f);
        }

        [Test]
        public void Parmaklik_KapiNoktasinda_Duruyor()
        {
            GameObject castle = Load("home_castle");
            Transform door = Find(castle, "Door");
            Transform portcullis = Find(castle, "Portcullis");
            Assert.IsNotNull(portcullis, "Kalede 'Portcullis' noktasi yok.");

            Assert.AreEqual(door.localPosition.x, portcullis.localPosition.x, 0.05f);
            Assert.AreEqual(door.localPosition.y, portcullis.localPosition.y, 0.1f);
        }

        [Test]
        public void IcNokta_KaleninIcinde()
        {
            GameObject castle = Load("home_castle");
            Bounds b = BoundsOf(castle);

            // Birlik kapidan girip Inside'da kaybolur: o nokta kale gövdesinin altinda olmali.
            float localY = BaseGateGeometry.Inside.Y - BaseGateGeometry.CenterUp;
            Assert.GreaterOrEqual(localY, b.min.y);
            Assert.LessOrEqual(localY, b.max.y);
            Assert.GreaterOrEqual(BaseGateGeometry.Inside.X, b.min.x);
            Assert.LessOrEqual(BaseGateGeometry.Inside.X, b.max.x);
        }

        [Test]
        public void Kale_HalkaYolunMerkezinde()
        {
            GameObject castle = Load("home_castle");
            Bounds b = BoundsOf(castle);

            // Kale merkezi halka yolun merkezine yakin (yol elipsin icinde).
            float factor = BaseGateGeometry.RoadFactor(b.center.x,
                                                       BaseGateGeometry.CenterUp + b.center.y);
            Assert.Less(factor, 0.15f, "Kale halka yolun merkezinden kaymis.");
        }

        [Test]
        public void KaleGovdesi_KuleKurulamayanBolgenin_Icinde()
        {
            GameObject castle = Load("home_castle");
            Bounds b = BoundsOf(castle);

            // Yapinin dort kosesi 'us cevresi' (ReserveFactor) icinde: kule
            // kurulabilen bir hucre kalenin altinda kalmasin.
            float[] xs = { b.min.x, b.max.x };
            float[] ys = { b.min.y, b.max.y };
            foreach (float x in xs)
                foreach (float y in ys)
                    Assert.IsTrue(BaseGateGeometry.IsReserved(x, BaseGateGeometry.CenterUp + y),
                                  "Kale kosesi (" + x + "," + y + ") ayrilmis bolgenin disinda.");
        }

        [Test]
        public void Zemin_HalkaYolu_Kapsiyor()
        {
            GameObject ground = Load("home_ground");
            Bounds b = BoundsOf(ground);

            // Zemin katmani (halka yol + kapi rampasi) yolun elipsini tasimali.
            Assert.GreaterOrEqual(b.max.x, BaseGateGeometry.RoadX);
            Assert.LessOrEqual(b.min.x, -BaseGateGeometry.RoadX);
            Assert.GreaterOrEqual(b.max.y, BaseGateGeometry.RoadY * 0.9f);
            Assert.LessOrEqual(b.min.y, -BaseGateGeometry.RoadY * 0.9f);
        }
    }
}
