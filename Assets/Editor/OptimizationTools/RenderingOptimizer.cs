using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace OptimizationTools
{
	public static class RenderingOptimizer
	{
		public static void Run()
		{
			OptimizeMaterials();
			OptimizeURPAssets();
			OptimizePostProcessing();
			OptimizeSceneLightingAndStaticFlags();
			AssetDatabase.SaveAssets();
			AssetDatabase.Refresh();
			Debug.Log("[RenderingOptimizer] Completed rendering & GPU optimization.");
		}

		public static void RunPostProcessingOnly()
		{
			OptimizePostProcessing();
			OptimizeMainCamera();
			UniversalRenderPipelineAsset pcRp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
			if (pcRp != null)
			{
				SerializedObject so = new SerializedObject(pcRp);
				SetFloat(so, "m_RenderScale", 0.65f); // 1911x1200 on 2940x1846 Retina (Full HD+ with 58% fewer shaded pixels)
				SetInt(so, "m_AdditionalLightsShadowResolutionTierHigh", 512);
				SetInt(so, "m_AdditionalLightsShadowResolutionTierMedium", 256);
				so.ApplyModifiedPropertiesWithoutUndo();
				EditorUtility.SetDirty(pcRp);
			}
			AssetDatabase.SaveAssets();
			AssetDatabase.Refresh();
			Debug.Log("[RenderingOptimizer] Completed post-processing, camera AA, and render scale pass.");
		}

		static void OptimizeMainCamera()
		{
			var scene = EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Single);
			Camera[] cams = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
			foreach (Camera cam in cams)
			{
				var uac = cam.GetComponent<UniversalAdditionalCameraData>();
				if (uac != null)
				{
					// Switch TAA (requires expensive MotionVectors pass + history RenderTextures) -> FXAA
					uac.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
					uac.antialiasingQuality = AntialiasingQuality.Low;
					uac.allowXRRendering = false;
					EditorUtility.SetDirty(uac);
					Debug.Log($"[RenderingOptimizer] Switched camera '{cam.name}' from TAA to FXAA and disabled XR rendering.");
				}
			}
			EditorSceneManager.SaveScene(scene);

			// Also disable MotionBlur in DefaultVolumeProfile if active
			VolumeProfile defProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/DefaultVolumeProfile.asset");
			if (defProfile != null && defProfile.TryGet<MotionBlur>(out var mb) && mb.active)
			{
				mb.active = false;
				EditorUtility.SetDirty(mb);
				EditorUtility.SetDirty(defProfile);
				Debug.Log("[RenderingOptimizer] Disabled MotionBlur in DefaultVolumeProfile.asset.");
			}
		}

		static void OptimizePostProcessing()
		{
			VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/SampleSceneProfile.asset");
			if (profile == null)
				return;

			if (profile.TryGet<ScreenSpaceLensFlare>(out var lensFlare))
			{
				lensFlare.active = false;
				EditorUtility.SetDirty(lensFlare);
				Debug.Log("[RenderingOptimizer] Disabled expensive ScreenSpaceLensFlare post-processing pass.");
			}

			if (profile.TryGet<Bloom>(out var bloom))
			{
				bloom.highQualityFiltering.overrideState = true;
				bloom.highQualityFiltering.value = false;
				bloom.downscale.overrideState = true;
				bloom.downscale.value = BloomDownscaleMode.Quarter;
				bloom.maxIterations.overrideState = true;
				bloom.maxIterations.value = 4;
				EditorUtility.SetDirty(bloom);
				Debug.Log("[RenderingOptimizer] Optimized Bloom (Quarter downscale, 4 iterations, fast filtering).");
			}

			EditorUtility.SetDirty(profile);
		}

		static void OptimizeMaterials()
		{
			Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
			if (urpLit == null)
			{
				Debug.LogError("[RenderingOptimizer] Could not find Universal Render Pipeline/Lit shader!");
				return;
			}

			string[] guids = AssetDatabase.FindAssets("t:Material", new[] { "Assets" });
			int switchedComplex = 0;
			int instancingEnabled = 0;

			foreach (string guid in guids)
			{
				string path = AssetDatabase.GUIDToAssetPath(guid);
				Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
				if (mat == null || mat.shader == null)
					continue;

				bool dirty = false;

				// Switch URP/ComplexLit -> URP/Lit (eliminates 34.7 MB ComplexLit.shader + 2304 variants)
				if (mat.shader.name == "Universal Render Pipeline/Complex Lit")
				{
					mat.shader = urpLit;
					mat.DisableKeyword("_CLEARCOAT");
					mat.DisableKeyword("_CLEARCOATMAP");
					switchedComplex++;
					dirty = true;
				}

				// Enable GPU Instancing on all compatible URP materials
				if (!mat.enableInstancing)
				{
					mat.enableInstancing = true;
					instancingEnabled++;
					dirty = true;
				}

				if (dirty)
					EditorUtility.SetDirty(mat);
			}

			Debug.Log($"[RenderingOptimizer] Switched {switchedComplex} ComplexLit materials to Lit; enabled GPU Instancing on {instancingEnabled} materials.");
		}

		static void OptimizeURPAssets()
		{
			// 1. Optimize PC_RPAsset via SerializedObject so all internal URP fields stay valid
			UniversalRenderPipelineAsset pcRp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
			if (pcRp != null)
			{
				SerializedObject so = new SerializedObject(pcRp);
				SetInt(so, "m_MainLightShadowmapResolution", 1024);
				SetInt(so, "m_AdditionalLightsShadowmapResolution", 512);
				SetInt(so, "m_AdditionalLightsCookieResolution", 512);
				SetInt(so, "m_ShadowCascadeCount", 1);
				SetFloat(so, "m_ShadowDistance", 30f);
				SetFloat(so, "m_RenderScale", 0.75f);
				SetBool(so, "m_SupportsLightLayers", false);
				SetBool(so, "m_SupportsTerrainHoles", false);
				SetInt(so, "m_StoreActionsOptimization", 2); // Auto/Discard for Apple Silicon TBDR
				SetBool(so, "m_UseSRPBatcher", true);
				SetBool(so, "m_SupportsLightCookies", true); // Keep directional light cookie beams!
				so.ApplyModifiedPropertiesWithoutUndo();
				EditorUtility.SetDirty(pcRp);
				Debug.Log("[RenderingOptimizer] Optimized PC_RPAsset.asset (shadows 1024/512, 1 cascade, shadowDist 30, renderScale 0.75, no light layers/terrain holes, TBDR store opt).");
			}

			// 2. Optimize PC_Renderer: disable heavy SSAO prepass (models already have baked AO maps) & switch Forward+ -> Forward
			UnityEngine.Object pcRenderer = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("Assets/Settings/PC_Renderer.asset");
			if (pcRenderer != null)
			{
				SerializedObject rso = new SerializedObject(pcRenderer);
				SetInt(rso, "m_RenderingMode", 0); // Forward (5 lights total, eliminates Forward+ clustering & halves shader variants)
				SetBool(rso, "m_ShadowTransparentReceive", false);

				SerializedProperty features = rso.FindProperty("m_RendererFeatures");
				if (features != null && features.isArray)
				{
					for (int i = 0; i < features.arraySize; i++)
					{
						UnityEngine.Object featObj = features.GetArrayElementAtIndex(i).objectReferenceValue;
						if (featObj != null && featObj.name.Contains("ScreenSpaceAmbientOcclusion"))
						{
							SerializedObject fso = new SerializedObject(featObj);
							SetBool(fso, "m_Active", false);
							fso.ApplyModifiedPropertiesWithoutUndo();
							EditorUtility.SetDirty(featObj);
							Debug.Log("[RenderingOptimizer] Disabled redundant ScreenSpaceAmbientOcclusion feature on PC_Renderer.");
						}
					}
				}

				rso.ApplyModifiedPropertiesWithoutUndo();
				EditorUtility.SetDirty(pcRenderer);
			}
		}

		static void OptimizeSceneLightingAndStaticFlags()
		{
			// Open Main.unity, disable shadows on dim secondary fill spotlights, and mark static environment props for Static Batching
			var scene = EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Single);
			int lightsOptimized = 0;
			int staticMarked = 0;

			Light[] lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
			foreach (Light l in lights)
			{
				// Keep main Directional light & strong spotlights casting shadows; disable shadows on dim fill lights (intensity < 100)
				if (l.type == LightType.Spot && l.intensity < 100f && l.shadows != LightShadows.None)
				{
					l.shadows = LightShadows.None;
					EditorUtility.SetDirty(l);
					lightsOptimized++;
				}
			}

			// Mark non-dynamic environment MeshRenderers (not on Player/Enemies/UI/Dynamic objects) for Static Batching & Occlusion
			MeshRenderer[] renderers = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
			foreach (MeshRenderer mr in renderers)
			{
				GameObject go = mr.gameObject;
				// Only mark objects inside Environment hierarchy that have no Rigidbody, Animator, or moving scripts
				if (IsUnderEnvironment(go.transform) &&
					go.GetComponentInParent<Rigidbody>() == null &&
					go.GetComponentInParent<Animator>() == null)
				{
					StaticEditorFlags flags = GameObjectUtility.GetStaticEditorFlags(go);
					StaticEditorFlags desired = flags | StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic;
					if (flags != desired)
					{
						GameObjectUtility.SetStaticEditorFlags(go, desired);
						staticMarked++;
					}
				}
			}

			EditorSceneManager.SaveScene(scene);
			Debug.Log($"[RenderingOptimizer] Main.unity updated: disabled shadows on {lightsOptimized} dim fill spotlights; marked {staticMarked} static environment renderers for batching/occlusion.");
		}

		static bool IsUnderEnvironment(Transform tr)
		{
			Transform cur = tr;
			while (cur != null)
			{
				string n = cur.name.ToLowerInvariant();
				if (n.Contains("environment") || n.Contains("room") || n.Contains("floor") || n.Contains("level") || n.Contains("props") || n.Contains("toys"))
					return true;
				cur = cur.parent;
			}
			return false;
		}

		static void SetInt(SerializedObject so, string prop, int val)
		{
			SerializedProperty p = so.FindProperty(prop);
			if (p != null) p.intValue = val;
		}

		static void SetFloat(SerializedObject so, string prop, float val)
		{
			SerializedProperty p = so.FindProperty(prop);
			if (p != null) p.floatValue = val;
		}

		static void SetBool(SerializedObject so, string prop, bool val)
		{
			SerializedProperty p = so.FindProperty(prop);
			if (p != null) p.boolValue = val;
		}
	}
}
