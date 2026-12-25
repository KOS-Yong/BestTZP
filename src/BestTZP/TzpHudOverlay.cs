using System;
using System.Linq;
using BepInEx.Logging;
using GameNetcodeStuff;
using UnityEngine;

namespace BestTZP;

internal sealed class TzpHudOverlay : MonoBehaviour
{
	private const float MaxEstimateSeconds = 120f;

	private const float SimStep = 0.05f;

	private const float HideDrunkness = 0.03f;

	private const float HideRemainingSeconds = 0.4f;

	private const float ShowDrunkness = 0.02f;

	private static readonly string[] CjkFontCandidates = new string[8] { "Microsoft YaHei UI", "Microsoft YaHei", "微软雅黑", "SimHei", "Noto Sans CJK SC", "Source Han Sans SC", "PingFang SC", "Hiragino Sans GB" };

	private static Texture2D? _white;

	private static Font? _cjkFont;

	private static bool _cjkFontResolved;

	private GUIStyle? _timerStyle;

	private GUIStyle? _tagStyle;

	private float _lastDrunkness;

	private float _remaining;

	private float _bar;

	private bool _inhaling;

	private static Texture2D White
	{
		get
		{
			if (_white == null)
			{
				Texture2D val = new Texture2D(1, 1, (TextureFormat)4, false);
				val.SetPixel(0, 0, Color.white);
				val.Apply();
				(val).hideFlags = (HideFlags)61;
				_white = val;
			}
			return _white;
		}
	}

	private void Update()
	{
		try
		{
			GameNetworkManager instance = GameNetworkManager.Instance;
			PlayerControllerB val = ((instance != null) ? instance.localPlayerController : null);
			if (!(val == null) && !(StartOfRound.Instance == null))
			{
				float drunkness = val.drunkness;
				bool flag = drunkness > _lastDrunkness + 0.0002f;
				_lastDrunkness = drunkness;
				float num = (flag ? 0f : EstimateRemainingSeconds(val));
				bool num2 = !flag && (num <= 0.4f || drunkness <= 0.03f);
				bool flag2 = !val.isPlayerControlled || val.isPlayerDead || Time.timeScale <= 0.01f || Cursor.visible;
				if (num2 || flag2 || (flag && drunkness < 0.02f))
				{
					_bar = 0f;
					_remaining = 0f;
					_inhaling = false;
				}
				else
				{
					_inhaling = flag;
					_bar = Mathf.Clamp01(drunkness);
					_remaining = num;
				}
			}
		}
		catch (Exception arg)
		{
			ManualLogSource? log = Plugin.Log;
			if (log != null)
			{
				log.LogDebug($"TZP HUD update failed: {arg}");
			}
		}
	}

	private void OnGUI()
	{
		try
		{
			Draw();
		}
		catch (Exception arg)
		{
			ManualLogSource? log = Plugin.Log;
			if (log != null)
			{
				log.LogDebug($"TZP HUD draw failed: {arg}");
			}
		}
	}

	private void Draw()
	{
		if (Plugin.ShowTimer != null && Plugin.ShowTimer.Value && !(_bar <= 0f))
		{
			bool flag = Plugin.ShowBar?.Value ?? true;
			bool flag2 = Plugin.ShowLevelTag?.Value ?? true;
			float num = Mathf.Max(1f, (float)Screen.height / 1080f);
			float num2 = Mathf.Clamp(Plugin.UiScale?.Value ?? 1f, 0.4f, 2.5f);
			float num3 = num * num2;
			int num4 = Mathf.Clamp(Mathf.RoundToInt(18f * num3), 8, 160);
			GetTag(out string en, out string zh, out Color color);
			Font font = ResolveFont();
			bool flag3 = Plugin.ChineseText && _cjkFont != null;
			string text = $"{en}  {Mathf.RoundToInt(_bar * 100f)}%";
			if (flag3)
			{
				text = $"{zh}  {Mathf.RoundToInt(_bar * 100f)}%";
			}
			string text2 = ((!_inhaling) ? $"TZP  {_remaining:0.0}s" : (flag3 ? "TZP  吸入中" : "TZP  INHALING"));
			if (_timerStyle == null)
			{
				_timerStyle = new GUIStyle(GUI.skin.label)
				{
					alignment = (TextAnchor)4,
					fontStyle = (FontStyle)1,
					richText = false,
					clipping = (TextClipping)0
				};
			}
			if (_tagStyle == null)
			{
				_tagStyle = new GUIStyle(GUI.skin.label)
				{
					alignment = (TextAnchor)4,
					fontStyle = (FontStyle)0,
					richText = false,
					clipping = (TextClipping)0
				};
			}
			_timerStyle.font = font;
			_tagStyle.font = font;
			_timerStyle.fontSize = num4;
			_timerStyle.normal.textColor = new Color(0.88f, 0.96f, 0.88f, 0.96f);
			_tagStyle.fontSize = Mathf.Max(8, Mathf.RoundToInt((float)num4 * 0.78f));
			_tagStyle.normal.textColor = color;
			Vector2 val = _timerStyle.CalcSize(new GUIContent(text2));
			Vector2 val2 = (flag2 ? _tagStyle.CalcSize(new GUIContent(text)) : Vector2.zero);
			float num5 = 12f * num3;
			float num6 = 5f * num3;
			float num7 = 9f * num3;
			float num8 = 8f * num3;
			float num9 = 3f * num3;
			float num10 = (flag ? (3f * num3) : 0f);
			float num11 = (flag ? (5f * num3) : 0f);
			float num12 = val2.x + num8 * 2f;
			float num13 = val2.y + num9 * 2f;
			float num14 = (flag2 ? (num12 + num7) : 0f) + val.x;
			float num15 = Mathf.Max(val.y, flag2 ? num13 : 0f);
			float num16 = num14 + num5 * 2f;
			float num17 = num15 + num6 * 2f + (flag ? (num11 + num10) : 0f);
			float num18 = Mathf.Clamp(Plugin.PositionXPercent?.Value ?? 50f, 0f, 100f);
			float num19 = Mathf.Clamp(Plugin.PositionYPercent?.Value ?? 2.5f, 0f, 50f);
			float num20 = Mathf.Clamp((float)Screen.width * num18 / 100f - num16 * 0.5f, 0f, Mathf.Max(0f, (float)Screen.width - num16));
			float num21 = Mathf.Clamp((float)Screen.height * num19 / 100f, 0f, Mathf.Max(0f, (float)Screen.height - num17));
			Rect val3 = new Rect();
			val3 = new Rect(num20, num21, num16, num17);
			float num22 = val3.y + num6;
			GUI.color = new Color(0.04f, 0.07f, 0.05f, 0.62f);
			GUI.DrawTexture(val3, (Texture)White);
			float num23 = Mathf.Max(1f, num3);
			GUI.color = new Color(0.5f, 0.82f, 0.5f, 0.3f);
			GUI.DrawTexture(new Rect(val3.x, val3.y, val3.width, num23), (Texture)White);
			GUI.DrawTexture(new Rect(val3.x, val3.yMax - num23, val3.width, num23), (Texture)White);
			GUI.DrawTexture(new Rect(val3.x, val3.y, num23, val3.height), (Texture)White);
			GUI.DrawTexture(new Rect(val3.xMax - num23, val3.y, num23, val3.height), (Texture)White);
			float num24 = val3.x + num5;
			if (flag2)
			{
				Rect val4 = new Rect();
				val4 = new Rect(num24, num22 + (num15 - num13) * 0.5f, num12, num13);
				GUI.color = new Color(color.r, color.g, color.b, 0.2f);
				GUI.DrawTexture(val4, (Texture)White);
				GUI.color = new Color(color.r, color.g, color.b, 0.55f);
				GUI.DrawTexture(new Rect(val4.x, val4.y, val4.width, num23), (Texture)White);
				GUI.DrawTexture(new Rect(val4.x, val4.yMax - num23, val4.width, num23), (Texture)White);
				GUI.DrawTexture(new Rect(val4.x, val4.y, num23, val4.height), (Texture)White);
				GUI.DrawTexture(new Rect(val4.xMax - num23, val4.y, num23, val4.height), (Texture)White);
				GUI.color = Color.white;
				GUI.Label(val4, text, _tagStyle);
				num24 = val4.xMax + num7;
			}
			GUI.color = Color.white;
			GUI.Label(new Rect(num24, num22, val.x + 1f, num15), text2, _timerStyle);
			if (flag)
			{
				Rect val5 = new Rect();
				val5 = new Rect(val3.x + num5, val3.yMax - num6 - num10, val3.width - num5 * 2f, num10);
				GUI.color = new Color(1f, 1f, 1f, 0.14f);
				GUI.DrawTexture(val5, (Texture)White);
				GUI.color = ((_bar < 0.25f) ? new Color(0.95f, 0.72f, 0.32f, 0.95f) : new Color(0.55f, 0.9f, 0.5f, 0.95f));
				GUI.DrawTexture(new Rect(val5.x, val5.y, val5.width * _bar, val5.height), (Texture)White);
			}
			GUI.color = Color.white;
		}
	}

	private void GetTag(out string en, out string zh, out Color color)
	{
		if (_bar < 0.15f)
		{
			en = "FAINT";
			zh = "微醺";
			color = new Color(0.62f, 0.86f, 0.62f, 0.95f);
		}
		else if (_bar < 0.4f)
		{
			en = "BUZZED";
			zh = "上头";
			color = new Color(0.8f, 0.9f, 0.45f, 0.95f);
		}
		else if (_bar < 0.7f)
		{
			en = "DRUNK";
			zh = "眩晕";
			color = new Color(0.96f, 0.8f, 0.38f, 0.95f);
		}
		else if (_bar < 0.9f)
		{
			en = "WASTED";
			zh = "烂醉";
			color = new Color(0.96f, 0.62f, 0.32f, 0.95f);
		}
		else
		{
			en = "MAXED";
			zh = "极限";
			color = new Color(0.92f, 0.4f, 0.34f, 0.95f);
		}
	}

	internal static void InvalidateFontCache()
	{
		_cjkFont = null;
		_cjkFontResolved = false;
	}

	private static Font ResolveFont()
	{
		if (!Plugin.ChineseText)
		{
			return GUI.skin.font;
		}
		if (_cjkFontResolved)
		{
			return _cjkFont ?? GUI.skin.font;
		}
		_cjkFontResolved = true;
		try
		{
			string[] source = Font.GetOSInstalledFontNames() ?? Array.Empty<string>();
			string[] cjkFontCandidates = CjkFontCandidates;
			foreach (string candidate in cjkFontCandidates)
			{
				if (!source.Any((string n) => string.Equals(n, candidate, StringComparison.OrdinalIgnoreCase)))
				{
					continue;
				}
				_cjkFont = Font.CreateDynamicFontFromOSFont(candidate, 20);
				if (_cjkFont != null)
				{
					ManualLogSource? log = Plugin.Log;
					if (log != null)
					{
						log.LogInfo(("TZP HUD using OS font: " + candidate));
					}
					break;
				}
			}
			if (_cjkFont == null)
			{
				ManualLogSource? log2 = Plugin.Log;
				if (log2 != null)
				{
					log2.LogWarning("No CJK OS font found; TZP HUD level tag falls back to English.");
				}
			}
		}
		catch (Exception ex)
		{
			ManualLogSource? log3 = Plugin.Log;
			if (log3 != null)
			{
				log3.LogWarning(("Failed to load CJK OS font, falling back to English tag: " + ex.Message));
			}
		}
		return _cjkFont ?? GUI.skin.font;
	}

	private static float EstimateRemainingSeconds(PlayerControllerB player)
	{
		float num = player.drunkness;
		float num2 = player.drunknessInertia;
		float num3 = player.drunknessSpeed;
		if (num3 <= 0.0001f)
		{
			num3 = 1f;
		}
		float num4 = 0f;
		while (num > 0.03f && num4 < 120f)
		{
			num2 = Mathf.Clamp(num2 - 1f / 60f * num3 / Mathf.Clamp(Mathf.Abs(num2), 0.2f, 1f), -2.5f, 2.5f);
			num = Mathf.Clamp(num + 0.004166667f * num3 * num2, 0f, 1f);
			num4 += 0.05f;
		}
		return num4;
	}
}
