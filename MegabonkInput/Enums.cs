using System;

namespace MegabonkInput {
	[Flags]
	public enum InputLayer {
		// Actions will be triggered selectivly based on their activeLayers field when:
		Disabled = 1,   //
		ExternalUI = 2, //  input would be allowed in the base game but is being blocked in favor of another plugin
		Game = 4,       //  the user has control of the player character
		GameUI = 8,     //  the mouse is expected to be active in the base game
	}

	// The below are somewhat limited compared to the full Microsoft list in order to discourage edge cases that would be hard to cover and increase readability by other modders
	// Can easily be expanded to include mouse inputs, touch screens, on-screen keyboards, menu bar events, etc.
	public enum PressType : ulong {
		WM_KEYDOWN = 0x0100,
		WM_KEYUP = 0x0101
	}

	public enum VirtualKey : ulong {
		VK_LBUTTON = 0x01, //	Left mouse button
		VK_RBUTTON = 0x02, //	Right mouse button
		VK_MBUTTON = 0x04, //	Middle mouse button
		VK_XBUTTON1 = 0x05, //	X1 mouse button
		VK_XBUTTON2 = 0x06, //	X2 mouse button
		VK_BACK = 0x08, //	Backspace key
		VK_TAB = 0x09, //	Tab key
		VK_CLEAR = 0x0C, //	Clear key
		VK_RETURN = 0x0D, //	Enter key
		VK_SHIFT = 0x10, //	Shift key
		VK_CONTROL = 0x11, //	Ctrl key
		VK_MENU = 0x12, //	Alt key
		VK_PAUSE = 0x13, //	Pause key

		VK_SPACE = 0x20, //	Spacebar key
		VK_PRIOR = 0x21, //	Page up key
		VK_NEXT = 0x22, //	Page down key
		VK_END = 0x23, //	End key
		VK_HOME = 0x24, //	Home key
		VK_LEFT = 0x25, //	Left arrow key
		VK_UP = 0x26, //	Up arrow key
		VK_RIGHT = 0x27, //	Right arrow key
		VK_DOWN = 0x28, //	Down arrow key
		VK_SELECT = 0x29, //	Select key
		VK_PRINT = 0x2A, //	Print key
		VK_EXECUTE = 0x2B, //	Execute key
		VK_SNAPSHOT = 0x2C, //	Print screen key
		VK_INSERT = 0x2D, //	Insert key
		VK_DELETE = 0x2E, //	Delete key
		VK_HELP = 0x2F, //	Help key

		_0 = 0x30, //	0 key
		_1 = 0x31, //	1 key
		_2 = 0x32, //	2 key
		_3 = 0x33, //	3 key
		_4 = 0x34, //	4 key
		_5 = 0x35, //	5 key
		_6 = 0x36, //	6 key
		_7 = 0x37, //	7 key
		_8 = 0x38, //	8 key
		_9 = 0x39, //	9 key

		A = 0x41, //	A key
		B = 0x42, //	B key
		C = 0x43, //	C key
		D = 0x44, //	D key
		E = 0x45, //	E key
		F = 0x46, //	F key
		G = 0x47, //	G key
		H = 0x48, //	H key
		I = 0x49, //	I key
		J = 0x4A, //	J key
		K = 0x4B, //	K key
		L = 0x4C, //	L key
		M = 0x4D, //	M key
		N = 0x4E, //	N key
		O = 0x4F, //	O key
		P = 0x50, //	P key
		Q = 0x51, //	Q key
		R = 0x52, //	R key
		S = 0x53, //	S key
		T = 0x54, //	T key
		U = 0x55, //	U key
		V = 0x56, //	V key
		W = 0x57, //	W key
		X = 0x58, //	X key
		Y = 0x59, //	Y key
		Z = 0x5A, //	Z key

		VK_NUMPAD0 = 0x60, //	Numeric keypad 0 key
		VK_NUMPAD1 = 0x61, //	Numeric keypad 1 key
		VK_NUMPAD2 = 0x62, //	Numeric keypad 2 key
		VK_NUMPAD3 = 0x63, //	Numeric keypad 3 key
		VK_NUMPAD4 = 0x64, //	Numeric keypad 4 key
		VK_NUMPAD5 = 0x65, //	Numeric keypad 5 key
		VK_NUMPAD6 = 0x66, //	Numeric keypad 6 key
		VK_NUMPAD7 = 0x67, //	Numeric keypad 7 key
		VK_NUMPAD8 = 0x68, //	Numeric keypad 8 key
		VK_NUMPAD9 = 0x69, //	Numeric keypad 9 key
		VK_MULTIPLY = 0x6A, //	Multiply key
		VK_ADD = 0x6B, //	Add key
		VK_SEPARATOR = 0x6C, //	Separator key
		VK_SUBTRACT = 0x6D, //	Subtract key
		VK_DECIMAL = 0x6E, //	Decimal key
		VK_DIVIDE = 0x6F, //	Divide key
		VK_F1 = 0x70, //	F1 key
		VK_F2 = 0x71, //	F2 key
		VK_F3 = 0x72, //	F3 key
		VK_F4 = 0x73, //	F4 key
		VK_F5 = 0x74, //	F5 key
		VK_F6 = 0x75, //	F6 key
		VK_F7 = 0x76, //	F7 key
		VK_F8 = 0x77, //	F8 key
		VK_F9 = 0x78, //	F9 key
		VK_F10 = 0x79, //	F10 key
		VK_F11 = 0x7A, //	F11 key
		VK_F12 = 0x7B, //	F12 key

		VK_LSHIFT = 0xA0, //	Left Shift key
		VK_RSHIFT = 0xA1, //	Right Shift key
		VK_LCONTROL = 0xA2, //	Left Ctrl key
		VK_RCONTROL = 0xA3, //	Right Ctrl key
		VK_LMENU = 0xA4, //	Left Alt key
		VK_RMENU = 0xA5, //	Right Alt key

		VK_OEM_1 = 0xBA, //	It can vary by keyboard. For the US ANSI keyboard, the Semiсolon and Colon key
		VK_OEM_PLUS = 0xBB, //	For any country/region, the Equals and Plus key
		VK_OEM_COMMA = 0xBC, //	For any country/region, the Comma and Less Than key
		VK_OEM_MINUS = 0xBD, //	For any country/region, the Dash and Underscore key
		VK_OEM_PERIOD = 0xBE, //	For any country/region, the Period and Greater Than key
		VK_OEM_2 = 0xBF, //	It can vary by keyboard. For the US ANSI keyboard, the Forward Slash and Question Mark key
		VK_OEM_3 = 0xC0, //	It can vary by keyboard. For the US ANSI keyboard, the Grave Accent and Tilde key

		VK_GAMEPAD_A = 0xC3, // Gamepad A button
		VK_GAMEPAD_B = 0xC4, // Gamepad B button
		VK_GAMEPAD_X = 0xC5, // Gamepad X button
		VK_GAMEPAD_Y = 0xC6, // Gamepad Y button
		VK_GAMEPAD_RIGHT_SHOULDER = 0xC7, // Gamepad Right Shoulder button
		VK_GAMEPAD_LEFT_SHOULDER = 0xC8, // Gamepad Left Shoulder button
		VK_GAMEPAD_LEFT_TRIGGER = 0xC9, // Gamepad Left Trigger button
		VK_GAMEPAD_RIGHT_TRIGGER = 0xCA, // Gamepad Right Trigger button
		VK_GAMEPAD_DPAD_UP = 0xCB, // Gamepad D-pad Up button
		VK_GAMEPAD_DPAD_DOWN = 0xCC, // Gamepad D-pad Down button
		VK_GAMEPAD_DPAD_LEFT = 0xCD, // Gamepad D-pad Left button
		VK_GAMEPAD_DPAD_RIGHT = 0xCE, // Gamepad D-pad Right button
		VK_GAMEPAD_MENU = 0xCF, // Gamepad Menu/Start button
		VK_GAMEPAD_VIEW = 0xD0, // Gamepad View/Back button
		VK_GAMEPAD_LEFT_THUMBSTICK_BUTTON = 0xD1, // Gamepad Left Thumbstick button
		VK_GAMEPAD_RIGHT_THUMBSTICK_BUTTON = 0xD2, // Gamepad Right Thumbstick button
		VK_GAMEPAD_LEFT_THUMBSTICK_UP = 0xD3, // Gamepad Left Thumbstick up
		VK_GAMEPAD_LEFT_THUMBSTICK_DOWN = 0xD4, // Gamepad Left Thumbstick down
		VK_GAMEPAD_LEFT_THUMBSTICK_RIGHT = 0xD5, // Gamepad Left Thumbstick right
		VK_GAMEPAD_LEFT_THUMBSTICK_LEFT = 0xD6, // Gamepad Left Thumbstick left
		VK_GAMEPAD_RIGHT_THUMBSTICK_UP = 0xD7, // Gamepad Right Thumbstick up
		VK_GAMEPAD_RIGHT_THUMBSTICK_DOWN = 0xD8, // Gamepad Right Thumbstick down
		VK_GAMEPAD_RIGHT_THUMBSTICK_RIGHT = 0xD9, // Gamepad Right Thumbstick right
		VK_GAMEPAD_RIGHT_THUMBSTICK_LEFT = 0xDA, // Gamepad Right Thumbstick left
	}
}
