using System.Collections.Generic;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace OptimizationTools
{
	// Strips shader variants that are guaranteed unused by ZombieToyURP (Terrain, SpeedTree,
	// XR/Stereo, DOTS, Decals, SSAO, Forward+, Light Layers, Lightmaps, Detail/Parallax maps,
	// LOD CrossFade, unused Fog modes, and Debug Display), dramatically reducing build time,
	// build size (~119 MB -> <10 MB), and runtime Shader RAM (~829 MB -> <100 MB).
	public class ShaderVariantStripper : IPreprocessShaders
	{
		public int callbackOrder => 100;

		static readonly string[] StrippedShaderPrefixes =
		{
			"Universal Render Pipeline/Terrain/",
			"Hidden/TerrainEngine/",
			"Nature/SpeedTree",
			"Universal Render Pipeline/Nature/SpeedTree",
			"Universal Render Pipeline/Complex Lit",
		};

		static readonly ShaderKeyword[] StrippedKeywords =
		{
			new ShaderKeyword("DEBUG_DISPLAY"),
			new ShaderKeyword("LOD_FADE_CROSSFADE"),
			new ShaderKeyword("_SCREEN_SPACE_OCCLUSION"),
			new ShaderKeyword("_DBUFFER_MRT1"),
			new ShaderKeyword("_DBUFFER_MRT2"),
			new ShaderKeyword("_DBUFFER_MRT3"),
			new ShaderKeyword("_DECAL_LAYERS"),
			new ShaderKeyword("_LIGHT_LAYERS"),
			new ShaderKeyword("_CLUSTER_LIGHT_LOOP"),
			new ShaderKeyword("_FORWARD_PLUS"),
			new ShaderKeyword("_WRITE_RENDERING_LAYERS"),
			new ShaderKeyword("DOTS_INSTANCING_ON"),
			new ShaderKeyword("STEREO_INSTANCING_ON"),
			new ShaderKeyword("STEREO_MULTIVIEW_ON"),
			new ShaderKeyword("STEREO_CUBEMAP_RENDER_ON"),
			new ShaderKeyword("UNITY_SINGLE_PASS_STEREO"),
			new ShaderKeyword("_DETAIL_MULX2"),
			new ShaderKeyword("_DETAIL_SCALED"),
			new ShaderKeyword("_PARALLAXMAP"),
			new ShaderKeyword("_ADDITIONAL_LIGHTS_VERTEX"),
			new ShaderKeyword("LIGHTMAP_ON"),
			new ShaderKeyword("DIRLIGHTMAP_COMBINED"),
			new ShaderKeyword("DYNAMICLIGHTMAP_ON"),
			new ShaderKeyword("SHADOWS_SHADOWMASK"),
			new ShaderKeyword("LIGHTMAP_SHADOW_MIXING"),
			new ShaderKeyword("FOG_LINEAR"),
			new ShaderKeyword("FOG_EXP"),
			new ShaderKeyword("_CLEARCOAT"),
			new ShaderKeyword("_CLEARCOATMAP"),
		};

		public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> data)
		{
			if (data == null || data.Count == 0 || shader == null)
				return;

			int initialCount = data.Count;
			string shaderName = shader.name;

			// 1. Strip completely unused shader families (Terrain, SpeedTree, ComplexLit)
			for (int i = 0; i < StrippedShaderPrefixes.Length; i++)
			{
				if (shaderName.StartsWith(StrippedShaderPrefixes[i]))
				{
					data.Clear();
					Debug.Log($"[ShaderVariantStripper] Stripped entire unused shader '{shaderName}' ({initialCount} variants).");
					return;
				}
			}

			// 2. Strip unused keyword combinations from remaining shaders (keeping APV, Fog Exp2, Light Cookies, Main & Additional Lights)
			for (int i = data.Count - 1; i >= 0; i--)
			{
				ShaderKeywordSet kwSet = data[i].shaderKeywordSet;
				for (int k = 0; k < StrippedKeywords.Length; k++)
				{
					if (kwSet.IsEnabled(StrippedKeywords[k]))
					{
						data.RemoveAt(i);
						break;
					}
				}
			}

			int removed = initialCount - data.Count;
			if (removed > 0 && initialCount >= 64)
			{
				Debug.Log($"[ShaderVariantStripper] '{shaderName}' ({snippet.passName} {snippet.shaderType}): kept {data.Count} / {initialCount} (stripped {removed}).");
			}
		}
	}
}
