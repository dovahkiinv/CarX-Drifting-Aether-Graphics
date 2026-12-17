using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;

namespace AetherGraphics {
	/// <summary>
	/// CarX's LiveryDilate.compute ships without Direct3D 12 kernels, so VinylWorker's ClearTarget, DilateDiffuse and
	/// DilateMaterial fail with "Kernel index out of range" and leave every custom livery texture empty (0,0,0,0).
	/// On DX12 we replace those three compute dispatches with equivalent CommandBuffer render-target clear / blit calls.
	/// </summary>
	internal static class LiveryDx12Fix {
		private static readonly int kVinylTmpAlbedo = Shader.PropertyToID("VinylTmpAlbedo");
		private static readonly int kVinylTmpMaterial1 = Shader.PropertyToID("VinylTmpMaterial1");
		private static bool applied_;

		public static void Apply() {
			if (applied_ || SystemInfo.graphicsDeviceType != GraphicsDeviceType.Direct3D12) {
				return;
			}
			applied_ = true;
			try {
				Type workerType = null;
				foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies()) {
					workerType = asm.GetType("VinylSystem.VinylWorker", false);
					if (workerType != null) {
						break;
					}
				}
				if (workerType == null) {
					workerType = Type.GetType("VinylSystem.VinylWorker, CarSystems.Runtime", false);
				}
				if (workerType == null) {
					Debug.LogWarning("[Aether] LiveryDx12Fix: VinylSystem.VinylWorker not found");
					return;
				}
				const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
				var harmony = new Harmony("nec093.aether.graphics.liverydx12");
				Patch(harmony, workerType, "ClearTarget", flags, nameof(ClearTargetPrefix));
				Patch(harmony, workerType, "DilateDiffuse", flags, nameof(DilateDiffusePrefix));
				Patch(harmony, workerType, "DilateMaterial", flags, nameof(DilateMaterialPrefix));
				Debug.Log("[Aether] LiveryDx12Fix applied to VinylSystem.VinylWorker");
			} catch (Exception ex) {
				Debug.LogWarning("[Aether] LiveryDx12Fix failed: " + ex);
			}
		}

		private static void Patch(Harmony harmony, Type targetType, string methodName, BindingFlags flags, string prefixName) {
			MethodInfo target = targetType.GetMethod(methodName, flags);
			MethodInfo prefix = typeof(LiveryDx12Fix).GetMethod(prefixName, BindingFlags.Static | BindingFlags.NonPublic);
			if (target != null && prefix != null) {
				harmony.Patch(target, prefix: new HarmonyMethod(prefix));
			}
		}

		private static bool ClearTargetPrefix(CommandBuffer buffer, int target) {
			buffer.SetRenderTarget(new RenderTargetIdentifier(target));
			buffer.ClearRenderTarget(false, true, Color.clear);
			return false;
		}

		private static bool DilateDiffusePrefix(CommandBuffer buffer, int result) {
			buffer.Blit(new RenderTargetIdentifier(kVinylTmpAlbedo), new RenderTargetIdentifier(result));
			return false;
		}

		private static bool DilateMaterialPrefix(CommandBuffer buffer, int result) {
			buffer.SetRenderTarget(new RenderTargetIdentifier(result));
			buffer.ClearRenderTarget(false, true, Color.clear);
			return false;
		}
	}
}
