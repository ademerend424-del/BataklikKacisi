using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

/// <summary>
/// Telefonda denemek için Android ayarlarını tek tıkla yapar:
/// oyun adı, paket adı, dikey ekran, 64-bit (ARM64 + IL2CPP) ve platformu Android'e geçirme.
/// </summary>
public static class AndroidAyarlari
{
    [MenuItem("Bataklık Kaçışı/Android Ayarlarını Yap")]
    public static void Yap()
    {
        PlayerSettings.productName = "Bataklık Kaçışı";
        PlayerSettings.companyName = "BataklikStudyo";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.bataklikstudyo.bataklikkacisi");
        PlayerSettings.bundleVersion = "0.1";

        // Sadece dikey ekran
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.allowedAutorotateToLandscapeLeft = false;
        PlayerSettings.allowedAutorotateToLandscapeRight = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

        // Günümüz telefonları için 64-bit
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;

        // Tam ekran başlasın
        PlayerSettings.Android.startInFullscreen = true;

        AssetDatabase.SaveAssets();

        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            bool ok = EditorUtility.DisplayDialog("Bataklık Kaçışı",
                "Ayarlar yapıldı.\n\nŞimdi proje Android'e geçirilecek. Bu birkaç dakika sürebilir, Unity bu sırada meşgul görünür.",
                "Tamam, geçir", "Sonra");
            if (ok) EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        }
        else
        {
            EditorUtility.DisplayDialog("Bataklık Kaçışı",
                "Android ayarları hazır.\n\nTelefonu USB ile bağla, sonra File → Build And Run.", "Tamam");
        }
    }
}
