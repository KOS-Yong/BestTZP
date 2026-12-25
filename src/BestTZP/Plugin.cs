using System;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace BestTZP;

[BepInPlugin("best.tzp", "Best TZP", "1.0.1")]
public sealed class Plugin : BaseUnityPlugin
{
	public const string PluginGuid = "best.tzp";

	public const string PluginName = "Best TZP";

	public const string PluginVersion = "1.0.1";

	internal static ManualLogSource? Log;

	internal static ConfigEntry<string>? Language;

	internal static ConfigEntry<float>? BlurScale;

	internal static ConfigEntry<float>? GasOpacity;

	internal static ConfigEntry<bool>? ClearOtherFilters;

	internal static ConfigEntry<bool>? ShowTimer;

	internal static ConfigEntry<float>? UiScale;

	internal static ConfigEntry<float>? PositionXPercent;

	internal static ConfigEntry<float>? PositionYPercent;

	internal static ConfigEntry<bool>? ShowBar;

	internal static ConfigEntry<bool>? ShowLevelTag;

	internal static ConfigEntry<bool>? KeepVoicePitch;

	internal static ConfigEntry<float>? VoicePitchStrength;

	internal static bool ChineseText;

	private float _nextConfigCheck;

	private DateTime _configWriteTimeUtc;

	private void Awake()
	{
		Log = Logger;
		Language = Bind("General", "Language", "en", "Text language of the on-screen HUD only: en = English labels, ch = Chinese labels. Config text stays English; a full Chinese localisation is meant to ship as a separate plugin.", new AcceptableValueList<string>(new string[2] { "en", "ch" }));
		ChineseText = IsChinese(Language.Value);
		Log.LogInfo(("HUD language: " + (ChineseText ? "ch" : "en")));
		BlurScale = Bind("Visual", "Blur Strength", 0.2f, "How much of the vanilla TZP drunk post-processing (blur / depth of field / chromatic aberration) to keep. 0 = fully clear, 1 = vanilla. Speed buff, voice pitch and movement feel are untouched.", new AcceptableValueRange<float>(0f, 1f));
		GasOpacity = Bind("Visual", "Gas Overlay", 0.4f, "Multiplier for the green gas overlay drawn on screen while inhaling TZP. 0 = overlay off, 1 = vanilla.", new AcceptableValueRange<float>(0f, 1f));
		ClearOtherFilters = Bind("Visual", "Clear Other Filters", defaultValue: false, "Off (default): only the TZP drunk filter is reduced; every other screen effect (damage feedback, fear, flashbang, poison, cadaver bloom, underwater) stays exactly as vanilla. On: while a drunk effect is on you, those other post-processing filters are wiped to zero as well. Damage feedback itself (HUD hit animation, visor cracks, camera shake) is not a post-processing filter and is never touched.");
		ShowTimer = Bind("HUD", "Show Effect Timer", defaultValue: true, "Show the remaining TZP effect time at the top of the screen while the effect is active.");
		UiScale = Bind("HUD", "UI Scale", 1f, "Overall size of the effect panel: 1 = default, 0.6 = small, 2 = large. Also scales with screen height.", new AcceptableValueRange<float>(0.4f, 2.5f));
		PositionXPercent = Bind("HUD", "Position X Percent", 50f, "Horizontal centre of the panel in percent of screen width: 50 = centred, 0 = left edge, 100 = right edge.", new AcceptableValueRange<float>(0f, 100f));
		PositionYPercent = Bind("HUD", "Position Y Percent", 2.5f, "Distance of the panel from the top of the screen, in percent of screen height.", new AcceptableValueRange<float>(0f, 50f));
		ShowBar = Bind("HUD", "Show Progress Bar", defaultValue: true, "Draw a TZP intensity bar under the timer text.");
		ShowLevelTag = Bind("HUD", "Show Level Tag", defaultValue: true, "Show a tag left of the timer describing the current drunkness level (FAINT / BUZZED / DRUNK / WASTED / MAXED) with a percentage.");
		KeepVoicePitch = Bind("Other", "Enable Voice Pitch", defaultValue: true, "Drunk voice pitch: checked = voices rise gradually as drunkness builds and ease back as it fades, unchecked = no voice pitch at all. Voice pitch is mixed per client, so this only changes what YOU hear.");
		VoicePitchStrength = Bind("Other", "Voice Pitch Strength", 1f, "Multiplier on the drunk voice pitch: 1 = vanilla, 2 = twice as high, 0 = off.", new AcceptableValueRange<float>(0f, 2.5f));
		Language.SettingChanged += delegate
		{
			ApplyLanguage(IsChinese(Language.Value));
		};
		TrackConfigFileStamp();
		try
		{
			GameObject val = new GameObject("Best TZP HUD")
			{
				hideFlags = (HideFlags)61
			};
			UnityEngine.Object.DontDestroyOnLoad(val);
			val.AddComponent<TzpHudOverlay>();
			Log.LogInfo("TZP effect timer HUD created.");
		}
		catch (Exception arg)
		{
			Log.LogError($"Failed to create TZP effect timer HUD: {arg}");
		}
		try
		{
			MethodInfo methodInfo = AccessTools.Method(typeof(HUDManager), "SetScreenFilters");
			if (methodInfo == null)
			{
				Log.LogWarning("HUDManager.SetScreenFilters was not found; TZP blur tweak skipped.");
				return;
			}
			MethodInfo methodInfo2 = AccessTools.Method(typeof(TzpFilterPatch), "Postfix");
			if (methodInfo2 == null)
			{
				Log.LogWarning("TzpFilterPatch.Postfix was not found; TZP blur tweak skipped.");
				return;
			}
			new Harmony("best.tzp").Patch(methodInfo, (HarmonyMethod)null, new HarmonyMethod(methodInfo2), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
			Log.LogInfo("Installed TZP blur tweak (drunknessFilter weight cap + gas overlay opacity).");
			MethodInfo methodInfo3 = AccessTools.Method(typeof(SoundManager), "SetPlayerVoiceFilters");
			MethodInfo methodInfo4 = AccessTools.Method(typeof(TzpVoicePitchPatch), "Postfix");
			if (methodInfo3 != null && methodInfo4 != null)
			{
				new Harmony("best.tzp").Patch(methodInfo3, (HarmonyMethod)null, new HarmonyMethod(methodInfo4)
				{
					priority = 0
				}, (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
				Log.LogInfo("Installed drunk voice pitch enforcement (SoundManager.SetPlayerVoiceFilters).");
			}
			else
			{
				Log.LogWarning("SoundManager.SetPlayerVoiceFilters was not found; drunk voice pitch enforcement skipped.");
			}
			InstallMoreCompanyPitchBypass();
		}
		catch (Exception arg2)
		{
			Log.LogError($"Failed to install TZP blur tweak: {arg2}");
		}
	}

	private void InstallMoreCompanyPitchBypass()
	{
		Type type = Type.GetType("MoreCompany.AudioMixerSetFloatPatch, MoreCompany");
		if (type == null)
		{
			Logger.LogInfo("[Voice] MoreCompany not loaded; nothing blocks the pitch parameters.");
			return;
		}
		MethodInfo methodInfo = AccessTools.Method(type, "Prefix");
		MethodInfo methodInfo2 = AccessTools.Method(typeof(TzpMoreCompanyPitchPatch), "Postfix");
		if (methodInfo == null || methodInfo2 == null)
		{
			Logger.LogWarning("[Voice] MoreCompany pitch blocker not found (its Prefix changed); voice pitch may stay muted.");
			return;
		}
		new Harmony("best.tzp").Patch(methodInfo, (HarmonyMethod)null, new HarmonyMethod(methodInfo2)
		{
			priority = 0
		}, (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
		Logger.LogInfo("[Voice] Installed MoreCompany PlayerPitch unblock (lobby slots > 4).");
	}

	private ConfigEntry<T> Bind<T>(string section, string key, T defaultValue, string description, AcceptableValueBase? acceptable = null)
	{
		return Config.Bind<T>(section, key, defaultValue, new ConfigDescription(description, acceptable, Array.Empty<object>()));
	}

	private void ApplyLanguage(bool chinese)
	{
		if (chinese != ChineseText)
		{
			ChineseText = chinese;
			TzpHudOverlay.InvalidateFontCache();
			ManualLogSource? log = Log;
			if (log != null)
			{
				log.LogInfo(("HUD language switched to " + (chinese ? "ch" : "en") + " (applied live)."));
			}
		}
	}

	private void Update()
	{
		if (Time.unscaledTime < _nextConfigCheck)
		{
			return;
		}
		_nextConfigCheck = Time.unscaledTime + 0.75f;
		try
		{
			string configFilePath = Config.ConfigFilePath;
			if (string.IsNullOrEmpty(configFilePath) || !File.Exists(configFilePath))
			{
				return;
			}
			DateTime lastWriteTimeUtc = File.GetLastWriteTimeUtc(configFilePath);
			if (!(lastWriteTimeUtc == _configWriteTimeUtc))
			{
				_configWriteTimeUtc = lastWriteTimeUtc;
				Config.Reload();
				ManualLogSource? log = Log;
				if (log != null)
				{
					log.LogInfo("Config file changed on disk; reloaded.");
				}
				ApplyLanguage(IsChinese(Language?.Value));
			}
		}
		catch (Exception ex)
		{
			ManualLogSource? log2 = Log;
			if (log2 != null)
			{
				log2.LogWarning(("Config reload failed: " + ex.Message));
			}
		}
	}

	private void TrackConfigFileStamp()
	{
		try
		{
			string configFilePath = Config.ConfigFilePath;
			if (!string.IsNullOrEmpty(configFilePath) && File.Exists(configFilePath))
			{
				_configWriteTimeUtc = File.GetLastWriteTimeUtc(configFilePath);
			}
		}
		catch
		{
		}
	}

	private static bool IsChinese(string? value)
	{
		string text = (value ?? "en").Trim().ToLowerInvariant();
		if (text.Length == 0 || text == "en" || text == "english")
		{
			return false;
		}
		if (!text.StartsWith("ch") && !text.StartsWith("zh") && !text.StartsWith("cn"))
		{
			return text.Contains("中");
		}
		return true;
	}
}
