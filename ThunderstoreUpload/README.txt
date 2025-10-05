# What?
This is a library mod that hooks all window messages sent to the game window, allowing reliable input processing independant of framerate or gamestate. It doesn't add any functionality to the game by itself, but rather exposes a single constructor on the class "Keybind" to other modders. The resulting Keybind doesn't need to be held in scope as it can be accessed later at Keybind.allBinds, but can be cached and used to change it's properties at runtime. It allows being toggled on and off as well as changing it's keycode and trigger type with imediate effect.

# Why?
I spent 3 minutes learning it was possible, 30 minutes failing to find a reference to normal input systems in Megabonk, 3 hours researching Rewired and how I might hook it at runtime, and 30 hours writing this alternative, in that order.
On one hand I expect theres an easier way like importing a unity dll or hooking a Rewired method I missed, but on the other this one is flexible and really easy to use.

# How?
The mod boots up, grabs the unity window by the handle, and swaps it's window message handler for a new one. A mod can create a Keybind at any time and when it does entries are automatically created in a harcoded structure of Dictionaries. Each time Windows sends an event to the window it goes directly to this mod. The event data is hashed in the most simplistic way imaginable for speed, taking advantage of the fact that we only care about some of the variables in the message and they contain Microsoft enum values that don't aproach the max value of the type. We use this hash to access the Dictionaries of keybinds with what I think is close to O(1) speeds but is of course something higher than that. The delegates to call are all preloaded into an array for efficient looping so everything is done as quickly as possible in the per-frame updates.

# I don't believe you
As a modder you just need to
1) Include MegabonkInput.dll in your project
2) Integrate the MegabonkInput.Keybind type into your code following the example below
3) Decorate your BasePlugin with [BepInDependency("MegabonkInput")]
4) In your manifest.josn add a dependancy to this mod

Creating a Keybind is as easy as
	[BepInDependency("MegabonkInput")]
	[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
	public class Plugin : BasePlugin
	{
	    internal static new ManualLogSource Log;
		private Keybind myBind;

		public override void Load()
	    {
	        // Plugin startup logic
	        Log = base.Log;
	        Log.LogInfo($"Plugin {MyPluginInfo.PLUGIN_GUID} is loaded!");

			// Just instantiating a Keybind sets it up to be active immediatly, no additional method calls needed
			// There are three layers of input, by passing "InputLayer.Game | InputLayer.GameUI" this binding will activate when the player has control of a character and in in-game menus, but not in external tools like configurators or trainers
			myBind = new Keybind(VirtualKey.VK_DELETE, PressType.WM_KEYDOWN, ExampleAction, InputLayer.Game | InputLayer.GameUI);
	    }

		// This method will be activated each time the Keybinds key is pressed
		private void ExampleAction() {
			Log.LogInfo($"Keybind was pressed -> {myBind.Key}");
			// This keybind is self editing!
			if (myBind.Key == VirtualKey.VK_DELETE) {
				myBind.Key = VirtualKey.VK_END;
			} else {
				myBind.Key = VirtualKey.VK_DELETE;
			}
		}
	}

# That was easy
Not only is it astoundingly easy to use, but it was also really easy to write. Most of the hard bits came from 
	https://github.com/xiaoxiao921/DearImGuiInjection
Shoutouts to all of the modders who have touched that source code.
It should be easy to expand the functionality to support mouse events and window focusing just as examples, they're all just messages already passing through the mod's handler, so if you have a particular need let me know.