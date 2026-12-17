using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace OptimizationTools
{
	public static class BuildOptimizer
	{
		static readonly string[] Scenes = { "Assets/Scenes/Main.unity" };

		static readonly string[] UnusedAssetsToDelete =
		{
			"Assets/TutorialInfo",
			"Assets/Scenes/SampleScene.unity",
			"Assets/UnityTechnologies/Audio/Background Music.mp3",
			"Assets/Animations/ZombieDuckAnimatorController.overrideController(1)",
			"Assets/Animations/EnemyAnimatorController.controller(1)",
			"Assets/Animations/ClownAnimatorController.overrideController(1)",
		};

		public static void BuildAfterRelease()
		{
			BuildMacOS("/Users/grigorij/Documents/Kyrsovaya_4kyrs/Builds/after/ZombieToy_After_Release.app", false);
		}

		public static void BuildAfterDev()
		{
			BuildMacOS("/Users/grigorij/Documents/Kyrsovaya_4kyrs/Builds/after/ZombieToy_After_Dev.app", true);
		}

		static void BuildMacOS(string locationPath, bool development)
		{
			// Ensure Apple Silicon architecture (same as baseline build)
			EditorUserBuildSettings.SetPlatformSettings("OSXUniversal", "Architecture", "arm64");

			BuildOptions options = BuildOptions.CompressWithLz4HC | BuildOptions.CleanBuildCache;
			if (development)
				options = BuildOptions.Development | BuildOptions.ConnectWithProfiler | BuildOptions.CompressWithLz4HC;

			BuildPlayerOptions bpo = new BuildPlayerOptions
			{
				scenes = Scenes,
				locationPathName = locationPath,
				target = BuildTarget.StandaloneOSX,
				options = options
			};

			BuildReport report = BuildPipeline.BuildPlayer(bpo);
			Debug.Log($"[BuildOptimizer] Build '{locationPath}' finished: {report.summary.result}, totalTime={report.summary.totalTime.TotalSeconds:F1}s, totalSize={report.summary.totalSize / (1024f * 1024f):F1} MB, errors={report.summary.totalErrors}");
			if (report.summary.result != BuildResult.Succeeded)
				EditorApplication.Exit(1);
		}

		public static void Run()
		{
			ConfigurePlayerSettings();
			ConfigureQualitySettings();
			DeleteUnusedAssets();
			AssetDatabase.SaveAssets();
			AssetDatabase.Refresh();
			Debug.Log("[BuildOptimizer] Completed build & stripping configuration.");
		}

		static void ConfigurePlayerSettings()
		{
			PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone, ManagedStrippingLevel.Medium);
			PlayerSettings.stripEngineCode = true;
			Debug.Log("[BuildOptimizer] Set Standalone ManagedStrippingLevel=Medium and stripEngineCode=true.");
		}

		static void ConfigureQualitySettings()
		{
			UnityEngine.Object[] qualityAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset");
			if (qualityAssets == null || qualityAssets.Length == 0)
				return;

			SerializedObject so = new SerializedObject(qualityAssets[0]);
			SerializedProperty levels = so.FindProperty("m_QualitySettings");
			if (levels != null && levels.isArray)
			{
				for (int i = 0; i < levels.arraySize; i++)
				{
					SerializedProperty lvl = levels.GetArrayElementAtIndex(i);
					SerializedProperty nameProp = lvl.FindPropertyRelative("name");
					if (nameProp != null && nameProp.stringValue == "PC")
					{
						SetBool(lvl, "enableLODCrossFade", false);
						SetBool(lvl, "realtimeReflectionProbes", false);
						SetInt(lvl, "anisotropicTextures", 1); // PerTexture instead of ForcedOn
						Debug.Log("[BuildOptimizer] Optimized PC QualitySettings (enableLODCrossFade=false, realtimeReflectionProbes=false, anisotropicTextures=PerTexture).");
					}
				}
			}
			so.ApplyModifiedPropertiesWithoutUndo();
		}

		static void DeleteUnusedAssets()
		{
			int deleted = 0;
			foreach (string path in UnusedAssetsToDelete)
			{
				if (AssetDatabase.AssetPathExists(path))
				{
					if (AssetDatabase.DeleteAsset(path))
					{
						Debug.Log($"[BuildOptimizer] Deleted unused asset: {path}");
						deleted++;
					}
				}
			}
			Debug.Log($"[BuildOptimizer] Removed {deleted} unused assets.");
		}

		static void SetBool(SerializedProperty parent, string name, bool val)
		{
			SerializedProperty p = parent.FindPropertyRelative(name);
			if (p != null) p.boolValue = val;
		}

		static void SetInt(SerializedProperty parent, string name, int val)
		{
			SerializedProperty p = parent.FindPropertyRelative(name);
			if (p != null) p.intValue = val;
		}
	}
}
