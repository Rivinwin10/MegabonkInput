using BepInEx.Configuration;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace MegabonkInput {
    public class Keybind {
		private static readonly ConfigFile config = new("BepInEx\\config\\" + MyPluginInfo.PLUGIN_GUID + "_Keybinds.cfg", true);
		private readonly ConfigEntry<VirtualKey> savedBind;

		public static readonly List<Keybind> allBinds = []; // do not directly manipulate contents using add or remove! Use the methods exposed on each element to enable, disable, and release them and they'll remove themselves from this list as necessary
        private static int maxDescriptionLength = 32; // an arbitrary number so that when UIs display the description they dont have to sanitize as much, your description and category will be truncated after 32 characters

        private bool released = false;

        private InputLayer activeLayers;
		/// <summary>
		/// Gets or sets the active input layers for this keybind.
		/// </summary>
		public InputLayer ActiveLayers {
            get { return activeLayers; }
            set {
                if (activeLayers == value) return; // no change
                activeLayers = value;
                Reload();
            }
        }

		private VirtualKey keyBeforeRebind;
		private VirtualKey key;
		/// <summary>
		/// Gets or sets key for this keybind.
		/// </summary>
		public VirtualKey Key {
            get { return key; }
            set {
                if (key == value) return; // no change
				savedBind.Value = key = value;
				Reload();
            }
        }

		// allows editing from bepinex configurator
		private void OnConfigChanged(object sender, EventArgs args) {
			Key = savedBind.Value;
		}

        private float holdDelay;
		/// <summary>
		/// Gets or sets the number of seconds required to hold the key for the keybind to activate.
		/// </summary>
		public float HoldDelay {
            get { return holdDelay; }
            set {
                if (holdDelay == value) return; // no change
                holdDelay = value;
                onPress.delay = (int)Math.Round(holdDelay * 1000);
            }
        }

        private string description;
		/// <summary>
		/// Gets a description of this keybind's purpose, ie "Crouch".
		/// </summary>
		public string Description {
            get { return description; }
        }

        private string category;
		/// <summary>
		/// Gets a category name for this keybind, default is "General".
		/// </summary>
		public string Category {
            get { return category; }
        }

        internal DelayedAction onPress;

        // its important that this field only be updated right before loading the bind, even if it's just the key
        private InputLayer loadedLayers;
        private uint loadedKey;

        private bool enabled = false;
		/// <summary>
		/// Gets or sets whether this keybind can be activated.
		/// </summary>
		public bool Enabled {
            get { return enabled; }
            set {
                if (enabled == value) return; // no change
                if (released && value) return; // cant enable a released bind
                if (onPress is null) return; // waste to enable a non-functional bind
                enabled = value;
                if (enabled) {
                    Load();
                } else {
                    Unload();
                }
            }
        }

        private void Load() {
            loadedLayers = activeLayers;
            loadedKey = (uint)key;
            bool createdMap = false;
            foreach (InputLayer layer in KeybindCollection.managedLayers) {
                if (activeLayers.HasFlag(layer)) {
                    createdMap = true;
                    Keymapping tempMap;
                    switch (layer) {
                        case InputLayer.ExternalUI:
                            tempMap = MegabonkInput.inputLayer_ExternalUI.Get(loadedKey);
                            tempMap.AddBoundAction(this);
                            break;
                        case InputLayer.Game:
                            tempMap = MegabonkInput.inputLayer_Game.Get(loadedKey);
                            tempMap.AddBoundAction(this);
                            break;
                        case InputLayer.GameUI:
                            tempMap = MegabonkInput.inputLayer_GameUI.Get(loadedKey);
                            tempMap.AddBoundAction(this);
                            break;
                    }
                }
            }
            if (!createdMap) {
                MegabonkInput.Log.LogInfo($"Did not enable Keybind: {Key} - {Description}, set valid InputLayer ActiveLayers");
                enabled = false;
            }
        }

        private void Unload () {
            foreach (InputLayer layer in KeybindCollection.managedLayers) {
                if (activeLayers.HasFlag(layer)) {
                    Keymapping tempMap;
                    switch (layer) {
                        case InputLayer.ExternalUI:
                            if(MegabonkInput.inputLayer_ExternalUI.TryGetValue(loadedKey, out tempMap)) {
                                tempMap.RemoveBoundAction(this);
                                if (tempMap.actions.Count == 0) {
                                    MegabonkInput.inputLayer_ExternalUI.Remove(loadedKey);
                                }
                            }
                            break;
                        case InputLayer.Game:
                            if (MegabonkInput.inputLayer_Game.TryGetValue(loadedKey, out tempMap)) {
                                tempMap.RemoveBoundAction(this);
                                if (tempMap.actions.Count == 0) {
                                    MegabonkInput.inputLayer_Game.Remove(loadedKey);
                                }
                            }
                            break;
                        case InputLayer.GameUI:
                            if (MegabonkInput.inputLayer_GameUI.TryGetValue(loadedKey, out tempMap)) {
                                tempMap.RemoveBoundAction(this);
                                if (tempMap.actions.Count == 0) {
                                    MegabonkInput.inputLayer_GameUI.Remove(loadedKey);
                                }
                            }
                            break;
                    }
                }
            }
        }

        private void Reload() {
            if (enabled) {
                Unload();
                Load();
            }
        }

		/// <summary>
		/// Disables this keybind permenantly and removes it from the global cache so that it will not show in input remapping menus.
		/// </summary>
		public void Release() {
			released = true;
            Enabled = false;
            allBinds.Remove(this);
        }

		/// <summary>
		/// Initializes a new instance of the Keybind class.
		/// </summary>
		/// <param name="Keycode">The virtual key code for the keybind.</param>
		/// <param name="OnPress">The action to execute when the key is pressed.</param>
		/// <param name="ActiveLayers">The input layers that this keybind is active in.</param>
		/// <param name="Description">A description of the keybind.</param>
		/// <param name="Category">An optional category for the keybind.</param>
		/// <param name="SecondsToHold">The duration to hold the key before triggering the action.</param>
		/// <param name="EnableOnCreation">Indicates whether the keybind should be enabled upon creation.</param>
		public Keybind(VirtualKey Keycode, Action<bool> OnPress, InputLayer ActiveLayers, string Description, string Category = null, float SecondsToHold = 0, bool EnableOnCreation = true) {
			keyBeforeRebind = Keycode;
			onPress = new(OnPress);
            HoldDelay = SecondsToHold;
            activeLayers = ActiveLayers;
            description = Description.Sanitize(maxDescriptionLength);
            category = Category.Sanitize(maxDescriptionLength, "General");
            allBinds.Add(this);
			try {
				savedBind = config.Bind(Category, Description, keyBeforeRebind, Description);
				savedBind.SettingChanged += OnConfigChanged;
				Key = savedBind.Value;
			} catch {
				released = true; // disables the bind due to duplicate desciption
			}
			Enabled = EnableOnCreation;
        }
    }

    internal class DelayedAction {
        internal Action<bool> action;
        internal int delay; // in ms
        internal bool triggered;

        internal DelayedAction(Action<bool> newAction) {
            action = newAction;
        }
    }

    internal class Keymapping {
        internal List<DelayedAction> actions = [];
        internal DelayedAction[] actionsArray;
        internal int lastFreshPress; // in ms

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void ProcessDown() { // Call when a key is first pressed down
            lastFreshPress = Environment.TickCount;
            foreach (DelayedAction dAction in actionsArray) {
                if (dAction.delay == 0) {
                    MainThreadDispatcher.Enqueue(dAction.action, true); // actions are executed in FIFO order during the next Update event, this allows interacting with unity systems and monobehaviours inside the delegates
                    dAction.triggered = true;
                } else {
                    dAction.triggered = false; // techinically extranious, but for safety in case window loses focus while key pressed for instance.
                }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void ProcessHeld() { // Call when a keydown event is generated while the key is being held down
            foreach (DelayedAction dAction in actionsArray) {
                if (!dAction.triggered && Environment.TickCount >= lastFreshPress + dAction.delay) {
                    MainThreadDispatcher.Enqueue(dAction.action, true); // actions are executed in FIFO order during the next Update event, this allows interacting with unity systems and monobehaviours inside the delegates
                    dAction.triggered = true;
                }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void ProcessUp() { // Call when a key is first pressed down
            lastFreshPress = Environment.TickCount;
            foreach (DelayedAction dAction in actionsArray) {
                MainThreadDispatcher.Enqueue(dAction.action, false); // actions are executed in FIFO order during the next Update event, this allows interacting with unity systems and monobehaviours inside the delegates
                dAction.triggered = false;
            }
        }

        internal void AddBoundAction(Keybind toAdd) {
            actions.Add(toAdd.onPress);
            GenerateActionArray();
        }

        internal void RemoveBoundAction(Keybind toRemove) {
            actions.Remove(toRemove.onPress);
            GenerateActionArray();
        }

        // This method "wastes" performance using a HashSet and then converting to an array but the result is higher performance frame to frame when only the array is iterated repeatedly
        private void GenerateActionArray() {
            HashSet<DelayedAction> uniqueActions = new(actions);
            actionsArray = new DelayedAction[uniqueActions.Count];
            uniqueActions.CopyTo(actionsArray);
        }
    }

    internal class KeybindCollection : Dictionary<ulong, Keymapping> {
        internal static readonly InputLayer[] managedLayers = [InputLayer.ExternalUI, InputLayer.Game, InputLayer.GameUI];

        public Keymapping Get(ulong testID) {
            if (TryGetValue(testID, out Keymapping toReturn)) {
                return toReturn;
            }
            toReturn = new();
            Add(testID, toReturn);
            return toReturn;
        }
    }
}
