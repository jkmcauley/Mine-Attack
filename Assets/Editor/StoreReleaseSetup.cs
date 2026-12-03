using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Project.EditorTools
{
    [InitializeOnLoad]
    public static class StoreReleaseSetup
    {
        static StoreReleaseSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (SessionState.GetBool("MineAttackStoreApplied", false))
                    return;

                SessionState.SetBool("MineAttackStoreApplied", true);
                try
                {
                    Apply();
                }
                catch (Exception error)
                {
                    Debug.LogException(error);
                }
            };
        }

        const string IconPath = "Assets/Store/AppIcon.png";
        const string SplashPath = "Assets/MainMenuIMG.PNG";
        const string KeystorePath = "Keystore/mineattack-upload.keystore";
        const string PasswordPath = "Keystore/pass.txt";
        const string BundleId = "com.jkmc1964.mineattack";

        public static void Apply()
        {
            PlayerSettings.companyName = "JKMC";
            PlayerSettings.productName = "Mine Attack";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, BundleId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, BundleId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, BundleId);
            PlayerSettings.bundleVersion = "1.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.iOS.buildNumber = "1";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel36;
            PlayerSettings.Android.forceInternetPermission = true;

            Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            Texture2D splash = AssetDatabase.LoadAssetAtPath<Texture2D>(SplashPath);
            if (icon != null)
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Application);

            PlayerSettings.SplashScreen.show = true;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SplashScreen.backgroundColor = new Color(18f / 255f, 14f / 255f, 32f / 255f, 1f);
            Sprite logo = AssetDatabase.LoadAssetAtPath<Sprite>(IconPath);
            if (logo != null)
            {
                PlayerSettings.SplashScreenLogo splashLogo = PlayerSettings.SplashScreenLogo.Create(2f, logo);
                PlayerSettings.SplashScreen.logos = new[] { splashLogo };
            }

            if (splash != null)
            {
                PlayerSettings.iOS.SetiPhoneLaunchScreenType(iOSLaunchScreenType.ImageAndBackgroundRelative);
                PlayerSettings.iOS.SetiPadLaunchScreenType(iOSLaunchScreenType.ImageAndBackgroundRelative);
                PlayerSettings.iOS.SetLaunchScreenImage(splash, iOSLaunchScreenImageType.iPhoneLandscapeImage);
                PlayerSettings.iOS.SetLaunchScreenImage(splash, iOSLaunchScreenImageType.iPhonePortraitImage);
            }

            ApplyKeystore();
            AssetDatabase.SaveAssets();
            Debug.Log("Mine Attack store settings applied.");
        }

        static void ApplyKeystore()
        {
            string keystore = Path.GetFullPath(KeystorePath);
            if (!File.Exists(keystore) || !File.Exists(PasswordPath))
                return;

            string pass = File.ReadAllText(PasswordPath).Trim();
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = keystore;
            PlayerSettings.Android.keystorePass = pass;
            PlayerSettings.Android.keyaliasName = "mineattack";
            PlayerSettings.Android.keyaliasPass = pass;
        }
    }
}
