using Sandbox;

namespace Terryball;

/// <summary>
/// Chat is the ENGINE'S overlay: it draws the message feed and provides the typing box, opened with the
/// "Chat" action. The "which key opens chat" hint is in <see cref="HudHints"/>.
/// </summary>
/// <remarks>
/// This draws nothing and exists for <see cref="IsOpen"/>, which the gameplay input gates compile
/// against.
/// </remarks>
public sealed class ChatPanel : Component
{
	/// <summary>Read by the gameplay input gates. The engine's overlay captures input itself while you
	/// type, so there is no game-side box to be open — this stays false.</summary>
	public static bool IsOpen => false;
}
