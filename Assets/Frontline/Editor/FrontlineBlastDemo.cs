using UnityEngine;
using Frontline.Core;
using Frontline.Runtime;

namespace Frontline.EditorTools
{
    /// <summary>Play'de butun efektleri yan yana patlatir (gozle ayar icin).</summary>
    public static class FrontlineBlastDemo
    {
        public static void Fire(Vector2 c)
        {
            Blast.Fireball(new Vector3(c.x - 3f, c.y + 3f, -0.3f), 1f, true);
            Blast.Boulder(new Vector2(c.x + 2.5f, c.y + 3f), 1.4f, false);
            Blast.Boulder(new Vector2(c.x - 3f, c.y - 1f), 1.4f, true);
            Blast.Sun(new Vector3(c.x, c.y - 1f, -0.3f), 0.8f);
            Blast.Splat(new Vector3(c.x + 3f, c.y - 1f, 0f), UnitType.Scout, 1f);
            Blast.Collapse(new Vector3(c.x - 3f, c.y - 4f, 0f), SceneryKind.House);
            Blast.Collapse(new Vector3(c.x, c.y - 4f, 0f), SceneryKind.Tree);
            Blast.Thunder(new Vector3(c.x + 3f, c.y - 4f, 0f));
        }
    }
}
