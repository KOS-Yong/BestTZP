using System;
using BepInEx.Logging;
using UnityEngine;
using UnityEngine.Audio;

namespace BestTZP;

public static class TzpMoreCompanyPitchPatch
{
	private static bool _loggedOnce;

	public static void Postfix(string name, ref bool __result)
	{
		try
		{
			if (__result || name == null || !name.StartsWith("PlayerPitch", StringComparison.Ordinal) || Plugin.KeepVoicePitch == null || !Plugin.KeepVoicePitch.Value)
			{
				return;
			}
			SoundManager instance = SoundManager.Instance;
			AudioMixer val = ((instance != null) ? instance.diageticMixer : null);
			float num = default(float);
			if (val == null || !val.GetFloat(name, out num))
			{
				return;
			}
			__result = true;
			if (!_loggedOnce)
			{
				_loggedOnce = true;
				ManualLogSource? log = Plugin.Log;
				if (log != null)
				{
					log.LogInfo(("[Voice] MoreCompany muted " + name + " because the lobby allows more than 4 players; unblocked (mixer parameter exists)."));
				}
			}
		}
		catch (Exception ex)
		{
			ManualLogSource? log2 = Plugin.Log;
			if (log2 != null)
			{
				log2.LogDebug(("[Voice] MoreCompany unblock failed: " + ex.Message));
			}
		}
	}
}
