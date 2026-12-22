using System.IO;
using System.Xml;
using UnityEditor.Android;
using UnityEngine;

namespace Frontline.Editor
{
    /// <summary>
    /// Oyun cevrimdisi: Unity'nin kendiliginden ekledigi ag izinlerini uretilen
    /// Android bildiriminden cikarir (gizlilik beyani "internet kullanilmaz" der).
    /// tools:node="remove" kutuphanelerin getirdigi izni de dusurur.
    /// Gelistirme derlemesinde dokunmaz: Profiler agi kullanir.
    /// </summary>
    public sealed class FrontlineManifest : IPostGenerateGradleAndroidProject
    {
        private const string Android = "http://schemas.android.com/apk/res/android";
        private const string Tools = "http://schemas.android.com/tools";
        private static readonly string[] Unwanted = { "android.permission.INTERNET", "android.permission.ACCESS_NETWORK_STATE" };

        public int callbackOrder { get { return 100; } }

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            if (UnityEditor.EditorUserBuildSettings.development) return;
            string file = Path.Combine(path, "src/main/AndroidManifest.xml");
            var doc = new XmlDocument();
            doc.Load(file);
            XmlElement root = doc.DocumentElement;
            root.SetAttribute("xmlns:tools", Tools);
            foreach (string name in Unwanted)
            {
                XmlElement found = null;
                foreach (XmlNode n in root.GetElementsByTagName("uses-permission"))
                    if (((XmlElement)n).GetAttribute("name", Android) == name) found = (XmlElement)n;
                if (found == null) { found = doc.CreateElement("uses-permission"); found.SetAttribute("name", Android, name); root.AppendChild(found); }
                found.SetAttribute("node", Tools, "remove");
            }
            doc.Save(file);
            Debug.Log("FRONTLINE_MANIFEST ag izinleri cikarildi: " + file);
        }
    }
}
