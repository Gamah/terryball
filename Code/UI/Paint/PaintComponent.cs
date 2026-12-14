using Sandbox;
using Sandbox.UI;

namespace Terryball;

/// <summary>
/// A <see cref="PanelComponent"/> with no Razor file and no stylesheet: it builds one painted panel as
/// its content and lets that panel draw. Parenting to the <c>ScreenPanel</c> or <c>WorldPanel</c> on
/// the same GameObject is the base class's job.
/// </summary>
/// <remarks>
/// <see cref="PanelComponent"/>'s own root panel is built by the engine and cannot be subclassed
/// [SOURCE], so the content is its single child, stretched to fill it.
/// </remarks>
public abstract class PaintComponent : PanelComponent
{
	Panel content;

	/// <summary>The panel this component shows, once it exists.</summary>
	public Panel Content => content;

	/// <summary>Build the content. Called whenever the component's root panel is (re)created.</summary>
	protected abstract Panel BuildContent();

	protected override void OnStart()
	{
		base.OnStart();
		EnsureContent();
	}

	protected override void OnUpdate()
	{
		EnsureContent();
	}

	/// <summary>The root panel goes when the component is disabled and takes the content with it, so
	/// it is rebuilt on the next frame that has one.</summary>
	void EnsureContent()
	{
		if ( content.IsValid() && content.Parent.IsValid() )
			return;

		if ( !Panel.IsValid() )
			return;

		// Absolute, not a flex item. Every HUD surface is a PanelComponent on LocalHud's one
		// ScreenPanel, so they are siblings under one root; in the flow they would lay out as a row,
		// each squeezed to a fraction of the screen. Out of it they are full-screen layers.
		Panel.Style.Position = PositionMode.Absolute;
		Panel.Style.Left = 0f;
		Panel.Style.Top = 0f;
		Panel.Style.Width = Length.Percent( 100 );
		Panel.Style.Height = Length.Percent( 100 );

		// Never All: a visible All panel anywhere in the tree shows the cursor and takes mouselook
		// away. An interactive child opts itself in, and exists only while its screen is open.
		Panel.Style.PointerEvents = PointerEvents.None;

		content = BuildContent();
		if ( content is not null )
			Panel.AddChild( content );
	}
}

/// <summary>
/// A painted component that only draws: one full-screen panel whose <see cref="Paint"/> reads live
/// state every frame, so there is no render tree to keep in step with that state.
/// </summary>
public abstract class PaintOverlay : PaintComponent
{
	/// <summary>The panel drawn into.</summary>
	protected PaintPanel Surface { get; private set; }

	protected override Panel BuildContent()
	{
		Surface = new Drawn { Owner = this };
		Surface.Style.PointerEvents = PointerEvents.None;
		return Surface;
	}

	/// <summary>Draw this frame. <paramref name="panel"/> is the surface, for its text helpers.</summary>
	protected abstract void Paint( PaintPanel panel, Painter painter, Rect bounds );

	sealed class Drawn : PaintPanel
	{
		public PaintOverlay Owner { get; init; }

		protected override void Paint( Painter painter, Rect bounds ) => Owner?.Paint( this, painter, bounds );
	}
}

/// <summary>
/// A painted screen with controls. The controls are real panels, so they are rebuilt whenever
/// <see cref="StateKey"/> changes; everything else is drawn from live state each frame, on the
/// surface under the controls and by painted panels among them.
/// </summary>
public abstract class PaintScreen : PaintOverlay
{
	string builtKey;
	Panel builtOn;

	/// <summary>Exactly the state the controls are built from. What is drawn live stays out of it, so
	/// it changes only when a control appears, goes, or changes its label.</summary>
	protected abstract string StateKey();

	/// <summary>Add the controls to <paramref name="root"/>, a full-screen positioned panel.</summary>
	protected abstract void Build( Panel root );

	/// <summary>Draw what sits under the controls. Most screens draw their walk-up prompt here.</summary>
	protected override void Paint( PaintPanel panel, Painter painter, Rect bounds ) { }

	protected override void OnUpdate()
	{
		base.OnUpdate();
		var root = Surface;
		if ( !root.IsValid() )
			return;

		var key = StateKey() ?? "";
		var fresh = builtOn != root;
		if ( !fresh && key == builtKey )
			return;

		// A click is a press and a release on the same panel, and a rebuild replaces every panel, so a
		// rebuild mid-press would swallow the click. It waits until nothing is held.
		if ( !fresh && Held( root ) )
			return;

		root.DeleteChildren( true );
		Build( root );
		builtKey = key;
		builtOn = root;
	}

	static bool Held( Panel panel )
	{
		if ( panel.HasActive )
			return true;

		foreach ( var child in panel.Children )
			if ( Held( child ) )
				return true;

		return false;
	}
}
