using System.Collections.Generic;
using NUnit.Framework;
using Frontline.Core;

namespace Frontline.Tests
{
    /// <summary>
    /// Ussun tek kapisi kuralini kilitler (11 Kasim 2026): dusman usse
    /// yalnizca kuzeydeki kapidan girer, baska yonden gelen halka yoldan
    /// dolanir.
    /// </summary>
    public class BaseGateGeometryTests
    {
        private static List<GatePoint> Approach(float dx, float dy)
        {
            var points = new List<GatePoint>();
            BaseGateGeometry.BuildApproach(dx, dy, points);
            return points;
        }

        [Test]
        public void EveryApproach_EndsAtTheDoor_ThenInside()
        {
            float[][] starts =
            {
                new[] { 2f, 0f }, new[] { -2f, 0f }, new[] { 0f, 3.5f },
                new[] { 0f, -0.4f }, new[] { 2.2f, 2.4f }, new[] { -2.3f, 1.2f }
            };

            foreach (float[] s in starts)
            {
                List<GatePoint> p = Approach(s[0], s[1]);

                GatePoint door = p[p.Count - 2];
                GatePoint inside = p[p.Count - 1];

                Assert.AreEqual(BaseGateGeometry.Door.X, door.X, 0.0001f);
                Assert.AreEqual(BaseGateGeometry.Door.Y, door.Y, 0.0001f);
                Assert.AreEqual(BaseGateGeometry.Inside.Y, inside.Y, 0.0001f);
            }
        }

        [Test]
        public void TheDoor_IsOnTheNorthSide_AndTheOnlyWayIn()
        {
            // Kapi yapinin merkezinin kuzeyinde, ic nokta kapinin gerisinde.
            Assert.Greater(BaseGateGeometry.Door.Y, BaseGateGeometry.CenterUp);
            Assert.Less(BaseGateGeometry.Inside.Y, BaseGateGeometry.Door.Y);
            Assert.AreEqual(0f, BaseGateGeometry.Door.X);
        }

        [Test]
        public void ComingFromTheSide_WalksAroundOnTheRoad()
        {
            List<GatePoint> p = Approach(2f, 0f);

            // Dogrudan kapiya gitmez: arada halka uzerinde noktalar var.
            Assert.Greater(p.Count, 4);

            // Kapi ve ic nokta haric hepsi YOLUN ustunde.
            for (int i = 0; i < p.Count - 2; i++)
                Assert.AreEqual(1f, BaseGateGeometry.RoadFactor(p[i].X, p[i].Y), 0.01f,
                    "Nokta " + i + " yolun disinda.");
        }

        [Test]
        public void TheWalk_NeverCutsThroughTheBuilding()
        {
            foreach (float side in new[] { -1f, 1f })
            {
                List<GatePoint> p = Approach(side * 2f, 0f);

                // Kapinin onune kadar olan butun adimlar yolun ustunde kalir;
                // yani hicbiri yapinin (carpan < 0,7) icinden gecmez.
                for (int i = 0; i < p.Count - 2; i++)
                    Assert.Greater(BaseGateGeometry.RoadFactor(p[i].X, p[i].Y), 0.9f);
            }
        }

        [Test]
        public void TheWalk_TakesTheShortSide()
        {
            // Sagdan gelen sagdan, soldan gelen soldan dolanir.
            foreach (GatePoint point in Approach(2f, 0.5f).GetRange(0, 2))
                Assert.Greater(point.X, 0f);

            foreach (GatePoint point in Approach(-2f, 0.5f).GetRange(0, 2))
                Assert.Less(point.X, 0f);
        }

        [Test]
        public void TheWalk_OnlyEverHeadsNorth()
        {
            // Dolanan birlik geri donmez: her adim bir oncekinden kuzeydedir
            // (kapi onune kadar).
            List<GatePoint> p = Approach(2.1f, -0.2f);

            for (int i = 1; i < p.Count - 2; i++)
                Assert.Greater(p[i].Y, p[i - 1].Y);
        }

        [Test]
        public void ComingStraightAtTheGate_DoesNotCircle()
        {
            List<GatePoint> p = Approach(0.1f, 3.6f);

            // Kapi onu, kapi, ic: yalnizca uc nokta.
            Assert.AreEqual(3, p.Count);
        }

        [Test]
        public void ComingFromDueSouth_StillFindsTheGate()
        {
            // Us hucresinin kendisi yapinin guneyinde kalir; oradan gelen de
            // dolanmak zorunda.
            List<GatePoint> p = Approach(0f, 0f);

            Assert.Greater(p.Count, 5);
            Assert.AreEqual(BaseGateGeometry.Door.Y, p[p.Count - 2].Y, 0.0001f);
        }

        [Test]
        public void TheBaseArea_IsReserved_ButTheOpenMapIsNot()
        {
            Assert.IsTrue(BaseGateGeometry.IsReserved(0f, BaseGateGeometry.CenterUp));
            Assert.IsTrue(BaseGateGeometry.IsReserved(0f, 2.5f), "Kapi onu rampasi bos kalmali.");
            Assert.IsFalse(BaseGateGeometry.IsReserved(4f, 1f));
            Assert.IsFalse(BaseGateGeometry.IsReserved(0f, 5f));
        }

        [Test]
        public void TheTrigger_IsWiderThanTheReservedArea()
        {
            // Birlik once yola yonelir, sonra usse ait alana girer.
            Assert.Greater(BaseGateGeometry.TriggerFactor, BaseGateGeometry.ReserveFactor);
            Assert.IsTrue(BaseGateGeometry.InTrigger(2f, 0f));
            Assert.IsFalse(BaseGateGeometry.InTrigger(5f, 6f));
        }
    }
}
