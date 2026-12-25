using GameNetcodeStuff;
using UnityEngine;
using UnityEngine.Rendering;

namespace BestTZP;

public static class TzpFilterPatch
{
	private static float _vanillaWeight;

	private const float ForeignThreshold = 0.08f;

	public static void Postfix(HUDManager __instance)
	{
		if (__instance == null)
		{
			return;
		}
		Volume drunknessFilter = __instance.drunknessFilter;
		CanvasGroup gasImageAlpha = __instance.gasImageAlpha;
		float num = Mathf.Clamp01(Plugin.BlurScale?.Value ?? 1f);
		float num2 = Mathf.Clamp01(Plugin.GasOpacity?.Value ?? 1f);
		PlayerControllerB val = ((GameNetworkManager.Instance != null) ? GameNetworkManager.Instance.localPlayerController : null);
		StartOfRound instance = StartOfRound.Instance;
		if (drunknessFilter == null || val == null || instance == null || instance.drunknessSideEffect == null)
		{
			if (gasImageAlpha != null && drunknessFilter != null)
			{
				gasImageAlpha.alpha = drunknessFilter.weight * 1.5f * num2;
			}
			return;
		}
		float num3 = Mathf.Clamp01(instance.drunknessSideEffect.Evaluate(val.drunkness));
		_vanillaWeight = Mathf.Clamp01(Mathf.Lerp(_vanillaWeight, num3, 5f * Time.deltaTime));
		float num4 = _vanillaWeight * num;
		float num5 = drunknessFilter.weight - _vanillaWeight;
		if (num5 > 0.08f)
		{
			drunknessFilter.weight = Mathf.Clamp01(num4 + num5);
		}
		else if (drunknessFilter.weight > num4)
		{
			drunknessFilter.weight = num4;
		}
		if (gasImageAlpha != null)
		{
			gasImageAlpha.alpha = num4 * 1.5f * num2;
		}
		if (Plugin.ClearOtherFilters != null && Plugin.ClearOtherFilters.Value && _vanillaWeight > 0.01f)
		{
			ClearOtherScreenFilters(__instance);
		}
	}

	private static void ClearOtherScreenFilters(HUDManager hud)
	{
		ZeroWeight(hud.poisonFilter);
		ZeroWeight(hud.insanityScreenFilter);
		ZeroWeight(hud.flashbangScreenFilter);
		ZeroWeight(hud.CadaverBloomFilter);
		ZeroWeight(hud.underwaterScreenFilter);
		hud.flashFilter = 0f;
		hud.cadaverFilter = 0f;
	}

	private static void ZeroWeight(Volume? volume)
	{
		if (volume != null)
		{
			volume.weight = 0f;
		}
	}
}
