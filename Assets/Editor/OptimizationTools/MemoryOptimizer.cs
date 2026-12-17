using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace OptimizationTools
{
	public static class MemoryOptimizer
	{
		public static void Run()
		{
			OptimizeAudio();
			OptimizeTextures();
			AssetDatabase.SaveAssets();
			AssetDatabase.Refresh();
			Debug.Log("[MemoryOptimizer] Completed audio and texture memory optimization.");
		}

		static void OptimizeAudio()
		{
			string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets" });
			int modified = 0;

			foreach (string guid in guids)
			{
				string path = AssetDatabase.GUIDToAssetPath(guid);
				AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
				if (importer == null)
					continue;

				string lower = Path.GetFileName(path).ToLowerInvariant();
				long fileSize = new FileInfo(path).Length;
				bool isMusic = lower.Contains("music");
				bool isLoop = lower.Contains("loop");

				AudioImporterSampleSettings settings = importer.defaultSampleSettings;
				settings.compressionFormat = AudioCompressionFormat.Vorbis;
				settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;

				if (isMusic)
				{
					// Stream long music directly from disk instead of decompressing ~18 MB PCM into RAM
					settings.loadType = AudioClipLoadType.Streaming;
					settings.quality = 0.7f;
					importer.forceToMono = false;
					importer.loadInBackground = false;
				}
				else if (isLoop || fileSize > 250_000)
				{
					// Keep medium/long SFX & weapon loops compressed in memory and mono for 3D spatial playback
					settings.loadType = AudioClipLoadType.CompressedInMemory;
					settings.quality = 0.65f;
					importer.forceToMono = true;
					importer.loadInBackground = true;
				}
				else
				{
					// Short frequent SFX: low-overhead ADPCM in mono
					settings.loadType = AudioClipLoadType.DecompressOnLoad;
					settings.compressionFormat = AudioCompressionFormat.ADPCM;
					settings.quality = 0.65f;
					importer.forceToMono = true;
					importer.loadInBackground = false;
				}

				importer.defaultSampleSettings = settings;
				importer.ClearSampleSettingOverride("Standalone");
				importer.SaveAndReimport();
				modified++;
			}

			Debug.Log($"[MemoryOptimizer] Optimized {modified} AudioClip assets.");
		}

		static void OptimizeTextures()
		{
			string[] guids = AssetDatabase.FindAssets("t:Texture", new[] { "Assets" });
			int modified = 0;

			foreach (string guid in guids)
			{
				string path = AssetDatabase.GUIDToAssetPath(guid);
				TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
				if (importer == null)
					continue;

				// Skip baked lightmaps / probe data inside Scenes
				if (path.StartsWith("Assets/Scenes/", StringComparison.OrdinalIgnoreCase))
					continue;

				string lower = Path.GetFileName(path).ToLowerInvariant();
				bool isNormal = importer.textureType == TextureImporterType.NormalMap ||
								lower.Contains("normal") || lower.Contains("_norm");
				bool isSecondaryMap = isNormal || lower.Contains("occlusion") || lower.Contains("specular") ||
									  lower.Contains("emissive") || lower.Contains("emission") ||
									  lower.Contains("roughness") || lower.Contains("metallic");
				bool isHeroOrLarge = lower.Contains("floor") || lower.Contains("wall") ||
									 lower.Contains("player1") || lower.Contains("player2") ||
									 lower.Contains("dollhouse") || lower.Contains("drawers");
				bool isHdr = path.EndsWith(".hdr", StringComparison.OrdinalIgnoreCase) ||
							 path.EndsWith(".exr", StringComparison.OrdinalIgnoreCase);

				int targetMaxSize;
				if (isHdr)
				{
					targetMaxSize = 512;
				}
				else if (importer.textureType == TextureImporterType.Sprite ||
						 importer.textureType == TextureImporterType.GUI)
				{
					targetMaxSize = Math.Min(importer.maxTextureSize, 512);
					importer.mipmapEnabled = false;
				}
				else if (isSecondaryMap)
				{
					// Normal / Occlusion / Specular / Emissive maps at 512px look crisp in top-down view (16x less RAM than 2048)
					targetMaxSize = isHeroOrLarge && !lower.Contains("occlusion") ? 1024 : 512;
				}
				else if (isHeroOrLarge)
				{
					targetMaxSize = 1024;
				}
				else
				{
					targetMaxSize = 512;
				}

				importer.isReadable = false;
				importer.maxTextureSize = Math.Min(importer.maxTextureSize, targetMaxSize);
				importer.textureCompression = TextureImporterCompression.Compressed;

				// Crunch dramatically shrinks build size on color/albedo/mask textures; keep normal/HDR standard compressed for clean shading
				if (!isNormal && !isHdr && importer.textureShape == TextureImporterShape.Texture2D)
				{
					importer.crunchedCompression = true;
					importer.compressionQuality = 75;
				}
				else
				{
					importer.crunchedCompression = false;
				}

				importer.ClearPlatformTextureSettings("Standalone");
				importer.SaveAndReimport();
				modified++;
			}

			Debug.Log($"[MemoryOptimizer] Optimized {modified} Texture assets.");
		}
	}
}
