using System;
using System.Collections.Generic;

namespace MegabonkInput {
	public class Keybind {
		public static readonly List<Keybind> allBinds = []; // do not directly manipulate from within another plugin, use the methods exposed on each element to enable, disable, and release them and they'll remove themselves from this list as necessary
		private static int maxDescriptionLength = 32; // an arbitrary number so that when UIs display the description they dont have to sanitize as much, your description will be truncated after 32 characters

		private bool released = false;

		private InputLayer activeLayers;
		public InputLayer ActiveLayers {
			get { return activeLayers; }
			set {
				if (activeLayers == value) return; // no change
				activeLayers = value;
				Reload();
			}
		}

		private VirtualKey key;
		public VirtualKey Key {
			get { return key; }
			set {
				if (key == value) return; // no change
				key = value;
				Reload();
			}
		}

		private PressType press;
		public PressType Press {
			get { return press; }
			set {
				if (press == value) return; // no change
				press = value;
				Reload();
			}
		}

		private string description;
		public string Description {
			get { return description; }
		}

		internal Action onPress; // Keybinds are kind of defined by their action and description, if you messed up the instantiation or want to change one of these values just Release the keybind and create a new one with the correct values 
		private uint id;

		private bool enabled = false;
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
			id = ((uint)press << 16) | (uint)key; // simplified hash algorithm
			foreach (InputLayer layer in KeybindCollection.managedLayers) {
				if (activeLayers.HasFlag(layer)) {
					Keymapping tempMap;
					switch (layer) {
						case InputLayer.ExternalUI:
							tempMap = MegabonkInput.inputLayer_ExternalUI.Get(id);
							tempMap.AddBoundAction(this);
							break;
						case InputLayer.Game:
							tempMap = MegabonkInput.inputLayer_Game.Get(id);
							tempMap.AddBoundAction(this);
							break;
						case InputLayer.GameUI:
							tempMap = MegabonkInput.inputLayer_GameUI.Get(id);
							tempMap.AddBoundAction(this);
							break;
					}
				}
			}
			MegabonkInput.Log.LogInfo($"Bound {press} {key}, id: {id}");
		}

		private void Unload () {
			foreach (InputLayer layer in KeybindCollection.managedLayers) {
				if (activeLayers.HasFlag(layer)) {
					Keymapping tempMap;
					switch (layer) {
						case InputLayer.ExternalUI:
							tempMap = MegabonkInput.inputLayer_ExternalUI.Get(id);
							tempMap.RemoveBoundAction(this);
							break;
						case InputLayer.Game:
							tempMap = MegabonkInput.inputLayer_Game.Get(id);
							tempMap.RemoveBoundAction(this);
							break;
						case InputLayer.GameUI:
							tempMap = MegabonkInput.inputLayer_GameUI.Get(id);
							tempMap.RemoveBoundAction(this);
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

		// When you want to completely delete a keybind youve created you can call this and let the object go out of scope, it wont be able to be renabled; this allows configurators to drop it from their ui
		public void Release() {
			released = true;
			Enabled = false;
			allBinds.Remove(this);
		}

		public Keybind(VirtualKey newKey, PressType newPressType, Action newOnPress, InputLayer newActiveLayers, string newDescription = null, bool enableOnCreation = true) {
			key = newKey;
			press = newPressType;
			onPress = newOnPress;
			activeLayers = newActiveLayers;
			if (newDescription is not null) {
				if (newDescription.Length > 0) {
					newDescription = newDescription.Trim();
					if (newDescription.Length > maxDescriptionLength) {
						newDescription = newDescription.Substring(0, maxDescriptionLength - 3) + "...";
					}
				}
				description = newDescription;
			} else {
				description = "";
			}
			allBinds.Add(this);
			Enabled = enableOnCreation;
		}
	}

	internal class Keymapping {
		private List<Action> actions = [];
		internal Action[] actionsArray;

		internal void AddBoundAction(Keybind toAdd) {
			actions.Add(toAdd.onPress);
			GenerateActionArray();
		}

		internal void RemoveBoundAction(Keybind toRemove) {
			actions.Remove(toRemove.onPress);
			GenerateActionArray();
		}

		// This method wastes performance using a HashSet and converting to an array but the result is high performance frame to frame when only the array is iterated
		private void GenerateActionArray() {
			HashSet<Action> uniqueActions = new(actions);
			actionsArray = new Action[uniqueActions.Count];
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
