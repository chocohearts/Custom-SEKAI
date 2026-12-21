using System;
using UnityEngine;

namespace CP
{
	public static class FramerateUtility
	{
		public const int DefaultFrameRate = 60;

		public static void SetFrameRate(int targetFrameRate = -1)
		{
			// OpenSekai: disable VSync so targetFrameRate controls the render loop.
			// Windowed VSync follows the compositor and can stay at 60 fps while
			// a screen recorder captures the window on some devices.
			QualitySettings.vSyncCount = 0;

			int resolvedFrameRate = targetFrameRate > 0 ? targetFrameRate : GetFeasibleFramerate();
			Application.targetFrameRate = Mathf.Max(1, resolvedFrameRate);
		}

		private static int GetFeasibleFramerate()
		{
#if UNITY_ANDROID && !UNITY_EDITOR
			// OpenSekai: Android keeps the panel in its default mode (usually 60 Hz)
			// unless the app requests a high refresh rate mode.
			float requestedRefreshRate = RequestAndroidDisplayMode();
			if (requestedRefreshRate > 0f)
			{
				return Mathf.Max(1, Mathf.RoundToInt(requestedRefreshRate));
			}
#endif

			float refreshRate = GetHighestSupportedRefreshRate();
			return refreshRate > 0f ? Mathf.Max(1, Mathf.RoundToInt(refreshRate)) : DefaultFrameRate;
		}

		private static float GetHighestSupportedRefreshRate()
		{
			float highestRefreshRate = 0f;
			int displayWidth = 0;
			int displayHeight = 0;

#if UNITY_STANDALONE || UNITY_EDITOR
			DisplayInfo displayInfo = Screen.mainWindowDisplayInfo;
			displayWidth = displayInfo.width;
			displayHeight = displayInfo.height;
#if UNITY_2022_2_OR_NEWER
			highestRefreshRate = GetRefreshRate(displayInfo.refreshRate);
#endif
#endif

			Resolution currentResolution = Screen.currentResolution;
			highestRefreshRate = Mathf.Max(highestRefreshRate, GetRefreshRate(currentResolution));

			if (displayWidth <= 0 || displayHeight <= 0)
			{
				displayWidth = currentResolution.width;
				displayHeight = currentResolution.height;
			}

			// A dynamic refresh rate panel can stay at 60 Hz in its current mode even
			// though the display supports 120 Hz or more. Check the supported modes.
			Resolution[] resolutions = Screen.resolutions;
			if (resolutions != null)
			{
				float highestMatchingRefreshRate = 0f;
				foreach (Resolution resolution in resolutions)
				{
					if (resolution.width != displayWidth || resolution.height != displayHeight)
					{
						continue;
					}

					highestMatchingRefreshRate = Mathf.Max(highestMatchingRefreshRate, GetRefreshRate(resolution));
				}

				highestRefreshRate = Mathf.Max(highestRefreshRate, highestMatchingRefreshRate);
			}

			return highestRefreshRate;
		}

		private static float GetRefreshRate(Resolution resolution)
		{
#if UNITY_2022_2_OR_NEWER
			RefreshRate refreshRateRatio = resolution.refreshRateRatio;
			if (refreshRateRatio.numerator > 0 && refreshRateRatio.denominator > 0)
			{
				return (float)((double)refreshRateRatio.numerator / refreshRateRatio.denominator);
			}
#endif

#pragma warning disable CS0618
			int legacyRefreshRate = resolution.refreshRate;
#pragma warning restore CS0618
			return legacyRefreshRate > 0 ? legacyRefreshRate : 0f;
		}

#if UNITY_2022_2_OR_NEWER
		private static float GetRefreshRate(RefreshRate refreshRate)
		{
			if (refreshRate.numerator > 0 && refreshRate.denominator > 0)
			{
				return (float)((double)refreshRate.numerator / refreshRate.denominator);
			}

			return 0f;
		}
#endif

#if UNITY_ANDROID && !UNITY_EDITOR
		private static float RequestAndroidDisplayMode()
		{
			try
			{
				using (AndroidJavaClass playerClass = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
				using (AndroidJavaObject activity = playerClass.GetStatic<AndroidJavaObject>("currentActivity"))
				{
					int sdkInt = GetAndroidSdkInt();
					if (activity == null || sdkInt < 23)
					{
						return 0f;
					}

					AndroidJavaObject display = GetAndroidDisplay(activity, sdkInt);
					if (display == null)
					{
						return 0f;
					}

					int targetModeId;
					float targetRefreshRate;
					try
					{
						targetModeId = FindHighestRefreshRateDisplayModeId(display, out targetRefreshRate);
					}
					finally
					{
						display.Dispose();
					}

					if (targetModeId < 0)
					{
						return 0f;
					}

					int modeId = targetModeId;
					activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
					{
						try
						{
							using (AndroidJavaClass uiPlayerClass = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
							using (AndroidJavaObject uiActivity = uiPlayerClass.GetStatic<AndroidJavaObject>("currentActivity"))
							using (AndroidJavaObject uiWindow = uiActivity != null ? uiActivity.Call<AndroidJavaObject>("getWindow") : null)
							using (AndroidJavaObject uiAttributes = uiWindow != null ? uiWindow.Call<AndroidJavaObject>("getAttributes") : null)
							{
								if (uiAttributes == null)
								{
									return;
								}

								// Window attributes must change on the Android UI thread.
								// Android 15+ caps games to 60 Hz unless the app requests a higher rate
								// through the Frame Rate API. preferredRefreshRate is that request, and
								// it is ignored while preferredDisplayModeId is set.
								uiAttributes.Set("preferredDisplayModeId", sdkInt >= 30 ? 0 : modeId);
								uiAttributes.Set("preferredRefreshRate", targetRefreshRate);
								uiWindow.Call("setAttributes", uiAttributes);

								if (sdkInt >= 35)
								{
									try
									{
										// Keep the requested refresh rate during touchless auto play.
										uiWindow.Call("setFrameRatePowerSavingsBalanced", false);
									}
									catch (Exception)
									{
									}
								}

								Debug.Log("[FramerateUtility] Android refresh rate requested: " + targetRefreshRate + " Hz (mode " + modeId + ")");
							}
						}
						catch (Exception exception)
						{
							Debug.LogWarning("[FramerateUtility] failed to apply Android display mode: " + exception.Message);
						}
					}));

					return targetRefreshRate;
				}
			}
			catch (Exception exception)
			{
				Debug.LogWarning("[FramerateUtility] failed to request Android display mode: " + exception.Message);
				return 0f;
			}
		}

		private static AndroidJavaObject GetAndroidDisplay(AndroidJavaObject activity, int sdkInt)
		{
			if (sdkInt >= 30)
			{
				AndroidJavaObject activityDisplay = activity.Call<AndroidJavaObject>("getDisplay");
				if (activityDisplay != null)
				{
					return activityDisplay;
				}
			}

			using (AndroidJavaObject windowManager = activity.Call<AndroidJavaObject>("getSystemService", "window"))
			{
				return windowManager != null ? windowManager.Call<AndroidJavaObject>("getDefaultDisplay") : null;
			}
		}

		private static int FindHighestRefreshRateDisplayModeId(AndroidJavaObject display, out float targetRefreshRate)
		{
			targetRefreshRate = 0f;
			int targetModeId = -1;
			int targetWidth = 0;
			int targetHeight = 0;
			bool targetMatchesCurrent = false;

			int currentWidth = 0;
			int currentHeight = 0;
			using (AndroidJavaObject currentMode = display.Call<AndroidJavaObject>("getMode"))
			{
				if (currentMode != null)
				{
					currentWidth = currentMode.Call<int>("getPhysicalWidth");
					currentHeight = currentMode.Call<int>("getPhysicalHeight");
				}
			}

			AndroidJavaObject[] modes = display.Call<AndroidJavaObject[]>("getSupportedModes");
			if (modes == null)
			{
				return -1;
			}

			foreach (AndroidJavaObject mode in modes)
			{
				if (mode == null)
				{
					continue;
				}

				try
				{
					int width = mode.Call<int>("getPhysicalWidth");
					int height = mode.Call<int>("getPhysicalHeight");
					float refreshRate = mode.Call<float>("getRefreshRate");
					if (refreshRate <= 0f)
					{
						continue;
					}

					bool matchesCurrent = currentWidth > 0 && width == currentWidth && height == currentHeight;

					// Take the highest refresh rate. Keep the current resolution when that rate
					// exists at the current resolution. Some devices offer 120 Hz only at a
					// lower resolution, so do not drop the rate in that case. When the rate is
					// equal, prefer the current resolution, then the largest resolution.
					bool isBetter;
					if (refreshRate > targetRefreshRate + 0.01f)
					{
						isBetter = true;
					}
					else if (Mathf.Abs(refreshRate - targetRefreshRate) <= 0.01f)
					{
						if (matchesCurrent != targetMatchesCurrent)
						{
							isBetter = matchesCurrent;
						}
						else
						{
							isBetter = (long)width * height > (long)targetWidth * targetHeight;
						}
					}
					else
					{
						isBetter = false;
					}

					if (isBetter)
					{
						targetRefreshRate = refreshRate;
						targetModeId = mode.Call<int>("getModeId");
						targetWidth = width;
						targetHeight = height;
						targetMatchesCurrent = matchesCurrent;
					}
				}
				finally
				{
					mode.Dispose();
				}
			}

			return targetModeId;
		}

		private static int GetAndroidSdkInt()
		{
			using (AndroidJavaClass versionClass = new AndroidJavaClass("android.os.Build$VERSION"))
			{
				return versionClass.GetStatic<int>("SDK_INT");
			}
		}
#endif
	}
}
