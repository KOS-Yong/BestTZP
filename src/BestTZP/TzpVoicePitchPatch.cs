using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using GameNetcodeStuff;
using UnityEngine;
using UnityEngine.Audio;

namespace BestTZP;

public static class TzpVoicePitchPatch
{
	private static readonly Dictionary<int, float> LastLoggedPitch = new Dictionary<int, float>();

	private static bool _lpResolved;

	private static MethodInfo? _lpBypassMethod;

	private static object? _lpPitchShifterValue;

	public static void Postfix(SoundManager __instance)
	{
		try
		{
			if (Plugin.KeepVoicePitch == null || !Plugin.KeepVoicePitch.Value || __instance == null || __instance.diageticMixer == null)
			{
				return;
			}
			float[] playerVoicePitchTargets = __instance.playerVoicePitchTargets;
			float[] playerVoicePitches = __instance.playerVoicePitches;
			StartOfRound instance = StartOfRound.Instance;
			if (playerVoicePitchTargets == null || playerVoicePitches == null || instance == null || instance.drunknessSideEffect == null)
			{
				return;
			}
			PlayerControllerB[] allPlayerScripts = instance.allPlayerScripts;
			if (allPlayerScripts == null)
			{
				return;
			}
			ResolveLethalPerformance();
			float num = Mathf.Clamp(Plugin.VoicePitchStrength?.Value ?? 1f, 0f, 2.5f);
			AudioMixerGroup[] playerVoiceMixers = __instance.playerVoiceMixers;
			for (int i = 0; i < allPlayerScripts.Length && i < playerVoicePitchTargets.Length && i < playerVoicePitches.Length; i++)
			{
				PlayerControllerB val = allPlayerScripts[i];
				if (!(val == null) && val.isPlayerControlled && !val.isPlayerDead)
				{
					float num2 = instance.drunknessSideEffect.Evaluate(val.drunkness);
					float num3 = instance.drunknessSideEffect.Evaluate(val.poison);
					float num4 = Mathf.Max(num2, num3);
					string source = ((num2 >= num3) ? "drunkness" : "poison");
					float targetPitch = (playerVoicePitchTargets[i] = 1f + num4 * num);
					float num5 = playerVoicePitches[i];
					if (Mathf.Abs(num5 - 1f) > 0.02f)
					{
						ForcePitchShifterOn(playerVoiceMixers, i);
					}
					LogPitch(__instance, i, source, num4, targetPitch, num5);
				}
			}
		}
		catch (Exception arg)
		{
			ManualLogSource? log = Plugin.Log;
			if (log != null)
			{
				log.LogDebug($"[Voice] pitch enforcement failed: {arg}");
			}
		}
	}

	private static void LogPitch(SoundManager sound, int id, string source, float curve, float targetPitch, float currentPitch)
	{
		if (!(curve <= 0.2f) && (!LastLoggedPitch.TryGetValue(id, out var value) || !(Mathf.Abs(value - targetPitch) <= 0.05f)))
		{
			LastLoggedPitch[id] = targetPitch;
			float num = default(float);
			bool @float = sound.diageticMixer.GetFloat($"PlayerPitch{id}", out num);
			ManualLogSource? log = Plugin.Log;
			if (log != null)
			{
				log.LogInfo(($"[Voice] player {id} {source} curve {curve:0.00} -> pitch target {targetPitch:0.00} current {currentPitch:0.00}; " + $"mixer PlayerPitch{id} readable={@float} value={num:0.00}"));
			}
		}
	}

	private static void ForcePitchShifterOn(AudioMixerGroup[]? groups, int index)
	{
		if (_lpBypassMethod == null || _lpPitchShifterValue == null || groups == null || index >= groups.Length)
		{
			return;
		}
		AudioMixerGroup val = groups[index];
		if (val == null)
		{
			return;
		}
		try
		{
			_lpBypassMethod.Invoke(null, new object[3] { val, _lpPitchShifterValue, false });
		}
		catch (Exception ex)
		{
			ManualLogSource? log = Plugin.Log;
			if (log != null)
			{
				log.LogDebug(("[Voice] un-bypass failed: " + ex.Message));
			}
		}
	}

	private static void ResolveLethalPerformance()
	{
		if (_lpResolved)
		{
			return;
		}
		_lpResolved = true;
		try
		{
			Type type = Type.GetType("LethalPerformance.Audio.UnityAudioMixerNative, LethalPerformance");
			if (type == null)
			{
				ManualLogSource? log = Plugin.Log;
				if (log != null)
				{
					log.LogInfo("[Voice] LethalPerformance not loaded; using the vanilla mixer path.");
				}
				return;
			}
			MethodInfo method = type.GetMethod("TrySetEffectBypass", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (method == null || method.GetParameters().Length != 3)
			{
				ManualLogSource? log2 = Plugin.Log;
				if (log2 != null)
				{
					log2.LogWarning("[Voice] LethalPerformance found but TrySetEffectBypass signature changed; bypass left alone.");
				}
				return;
			}
			_lpPitchShifterValue = Enum.Parse(method.GetParameters()[1].ParameterType, "PitchShifter");
			_lpBypassMethod = method;
			ManualLogSource? log3 = Plugin.Log;
			if (log3 != null)
			{
				log3.LogInfo("[Voice] LethalPerformance mixer detected; PitchShifter bypass will be forced off while drunk.");
			}
		}
		catch (Exception ex)
		{
			ManualLogSource? log4 = Plugin.Log;
			if (log4 != null)
			{
				log4.LogWarning(("[Voice] LethalPerformance probe failed: " + ex.Message));
			}
		}
	}
}
