using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using Il2CppInterop.Runtime.Injection;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

namespace MegabonkInput
{
	[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
	public class MegabonkInput : BasePlugin {
		public static Control<bool> inExternalMenu = new(CalculateCurrentLayer);
		public static Control<bool> overlayEnabled = new(CalculateCurrentLayer);

		internal static KeybindCollection inputLayer_ExternalUI = new();
		internal static KeybindCollection inputLayer_Game = new();
		internal static KeybindCollection inputLayer_GameUI = new();
		private static KeybindCollection currentCollection = null;

		internal static new ManualLogSource Log;
		private static MainThreadDispatcher dispatcher;

		private static HWND windowHandle = (HWND)IntPtr.Zero;
		private static WNDPROC inputHandler = new(HandleInput);
		private static WNDPROC originalInputHandler;

		private static bool cursorPassthrough = true;

		internal static Control<bool> inMainMenu = new(CalculateCurrentLayer);
		internal static Control<bool> inPauseMenu = new(CalculateCurrentLayer);
		internal static Control<bool> playerExists = new(CalculateCurrentLayer);
		internal static Control<bool> inRewardMenu = new(CalculateCurrentLayer);
		internal static Control<bool> inTransition = new(CalculateCurrentLayer);

		

		// For next version, dear imgui support
		private static readonly List<WNDPROC> externalInputHandlers = [];

		private static InputLayer currentLayer = InputLayer.Disabled;
		public static InputLayer CurrentLayer {
			get { return currentLayer; }
			set {
				if (!InputLayer.IsDefined(value)) return; // this should guard against combinations of flags, this field reflects a single layer
				if (currentLayer == value) return; // no change
				currentLayer = value;
				Log.LogInfo($"Input Layer -> {currentLayer}");
				switch (currentLayer) {
					case InputLayer.ExternalUI:
						currentCollection = inputLayer_ExternalUI;
						cursorPassthrough = false;
						break;
					case InputLayer.Game:
						currentCollection = inputLayer_Game;
						cursorPassthrough = true;
						break;
					case InputLayer.GameUI:
						currentCollection = inputLayer_GameUI;
						cursorPassthrough = true;
						break;
					default:
						currentCollection = null;
						cursorPassthrough = false;
						break;
				}
			}
		}

		public override void Load() {
			// logging
			Log = base.Log;
			Log.LogInfo($"Loading plugin...");

			// register monobehaviours
			ClassInjector.RegisterTypeInIl2Cpp<MainThreadDispatcher>();

			// create controls and subscribe to event, or set them to false
			playerExists.Value = false;
			inMainMenu.Value = false;
			inPauseMenu.Value = false;
			inRewardMenu.Value = false;
			inTransition.Value = false;
			inExternalMenu.Value = false;

			// create main thread dispatcher
			if (dispatcher is null) {
				// TODO: to cover Reloading should do a search for existing object first
				GameObject dispatcherObject = new("InputDispatcher");
				GameObject.DontDestroyOnLoad(dispatcherObject);
				dispatcher = dispatcherObject.AddComponent<MainThreadDispatcher>();
			}

			// patches
			Patches.InitializeHooks();

			// hook input to the window
			HookInput();

			Log.LogInfo($"Loaded");
		}

		private static void CalculateCurrentLayer(object sender, ValueChangedEventArgs<bool> values) {
			if (inExternalMenu.Value) {
				CurrentLayer = InputLayer.ExternalUI;
			} else if (inMainMenu.Value || inRewardMenu.Value || inTransition.Value || inPauseMenu.Value) {
				CurrentLayer = InputLayer.GameUI;
			} else if (playerExists.Value) {
				CurrentLayer = InputLayer.Game;
			} else {
				CurrentLayer = InputLayer.Disabled;
			}
		}

		private static unsafe void HookInput() {
			HWND foundWindowHandle = HWND.Null;
			uint currentProcessId = PInvoke.GetCurrentProcessId();

			PInvoke.EnumWindows((HWND hWnd, LPARAM lParam) => {
				uint processId;
				unsafe {
					uint* lpdwProcessIdPointer = &processId;
					PInvoke.GetWindowThreadProcessId(hWnd, lpdwProcessIdPointer);
				}
				if (processId == currentProcessId) {
					
					string windowName;
					fixed (char* buffer = new char[32]) {
						if (PInvoke.GetWindowText(hWnd, buffer, 32) == 0) {
							Log.LogError("Couldnt GetWindowText: " + Marshal.GetLastWin32Error());
							return true;
						}

						windowName = new string(buffer);
					}
					if (windowName == "Megabonk") {
						foundWindowHandle = hWnd;
						return false; // Stop enumeration
					}
				}
				return true; // Continue enumeration
			}, IntPtr.Zero);
			if (foundWindowHandle == HWND.Null) {
				Log.LogError("Couldn't find unity window handle for input hooking");
			} else {
				HookWindowInput(foundWindowHandle);
			}
		}

		private static unsafe void HookWindowInput(HWND newHandle) {
			if (newHandle == IntPtr.Zero) {
				return;
			}

			windowHandle = newHandle;
			unsafe {
				nint tempnewHandler = (nint)Marshal.GetFunctionPointerForDelegate(inputHandler);
				if (tempnewHandler == IntPtr.Zero) {
					Log.LogError("Failed to GetFunctionPointerForDelegate");
					Log.LogError(Marshal.GetLastWin32Error());
				}

				nint tempOrigHandler = PInvoke.SetWindowLongPtr(windowHandle, WINDOW_LONG_PTR_INDEX.GWLP_WNDPROC, tempnewHandler);
				if (tempOrigHandler == IntPtr.Zero) {
					Log.LogError("Failed to SetWindowLongPtr");
					Log.LogError(Marshal.GetLastWin32Error());
				}

				originalInputHandler = Marshal.GetDelegateForFunctionPointer<WNDPROC>(tempOrigHandler);
				if (originalInputHandler == null) {
					Log.LogError("Failed to return original wndproc");
					Log.LogError(Marshal.GetLastWin32Error());
				}
			}
		}

		private void Dispose() {
			PInvoke.SetWindowLongPtr(windowHandle, WINDOW_LONG_PTR_INDEX.GWLP_WNDPROC, (nint)Marshal.GetFunctionPointerForDelegate(originalInputHandler));
			windowHandle = HWND.Null;
			inputHandler = null;
			originalInputHandler = null;
		}

		private const uint KeyHeld = 0x40000000;
		private static uint tempMessageID = 0;
		private static Keymapping tempMap;
		private static bool actionHandled;
		internal static LRESULT HandleInput(HWND windowHandle, uint message, WPARAM wParam, LPARAM lParam) {
			actionHandled = false;

			foreach (WNDPROC handler in externalInputHandlers) {
				PInvoke.CallWindowProc(handler, windowHandle, message, wParam, lParam);
			}

			if (currentCollection is null) {
			} else if ((PressType)message == PressType.KEYDOWN) {
				tempMessageID = (uint)wParam;
				if ((lParam & KeyHeld) == KeyHeld) {
					if (currentCollection.TryGetValue(tempMessageID, out tempMap)) {
						actionHandled = true;
						tempMap.ProcessHeld();
					}
				} else {
					//Log.LogInfo($"Key pressed: {(VirtualKey)wParam.Value}");
					if (currentCollection.TryGetValue(tempMessageID, out tempMap)) {
						actionHandled = true;
						tempMap.ProcessDown();
					}
				}
			} else if ((PressType)message == PressType.KEYUP) {
				tempMessageID = (uint)wParam;
				//Log.LogInfo($"Key released: {(VirtualKey)wParam.Value}");
				if (currentCollection.TryGetValue(tempMessageID, out tempMap)) {
					actionHandled = true;
					tempMap.ProcessUp();
				}
			}

			if (cursorPassthrough) {
				return PInvoke.CallWindowProc(originalInputHandler, windowHandle, message, wParam, lParam);
			} else {
				if (actionHandled) {
					return new LRESULT(0); // indicates message handled by our program, may need to still pass some things through to DefWinProc though...
				}
				return PInvoke.DefWindowProc(windowHandle, message, wParam, lParam); // default handler, pretty sure this allows windows to act on global shortcuts and stuff but havent really tested
			}
		}
	}

	internal static class StringExtensions {
		internal static string Sanitize(this string toSanitize, int length, string defaultValue = "Undocumented") {
			if (length < 4) length = 4;
			if (toSanitize is null || toSanitize.Length == 0) return defaultValue;
			toSanitize = toSanitize.Trim();
			if (toSanitize.Length > length) {
				toSanitize = toSanitize.Substring(0, length - 3) + "...";
			}
			return toSanitize;
		}
	}
}
