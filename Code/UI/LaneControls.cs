using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox;
using Sandbox.UI;

namespace Terryball;

/// <summary>
/// The LANE podium's screen, client-local on <see cref="LocalHud"/>: a centred modal with the lane's
/// scoreboard and its controls — the lane-wide toggles, JOIN/LEAVE, START/STOP/RESET, GET IN LINE and
/// CLOSE. It acts on the lane the local player is at (<see cref="Lane.ForLocalPlayer"/>);
/// <see cref="TerryAvatar"/> runs the engagement and the cursor.
/// </summary>
public sealed class LaneControls : PaintScreen
{
	static readonly Color Identity = Look.Rgba( 120, 160, 220, 0.4f );

	static readonly ScoreCard.Grid Grid = new()
	{
		NameWidth = 150f, NamePadLeft = 10f, NameFont = 17f, NameWeight = 700,
		TotalWidth = 62f, TotalLabelFont = 9f, TotalFont = 18f,
		Cell = 46f, TenthCell = 66f, NumberFont = 10f,
		Mark = 18f, MarkFont = 13f, MarkGap = 1f,
		ScoreHeight = 22f, ScoreFont = 15f,
		RowGap = 6f, RowPad = 3f, RowRadius = 6f,
		ActiveRow = Look.Amber.WithAlpha( 0.12f ), IdleRow = Look.White( 0.03f ),
		ActiveFrame = Look.Amber.WithAlpha( 0.2f ),
		CellLine = Look.White( 0.15f ), MarkLine = Look.White( 0.16f ),
	};

	static readonly ScoreCard.Queue Queue = new()
	{
		NumberWidth = 34f, NumberFont = 15f, NameFont = 17f,
		PadX = 12f, PadY = 6f, Radius = 6f, RowGap = 4f,
		UpFont = 12f, UpSpacing = 2f,
		Current = () => (Look.Amber.WithAlpha( 0.14f ), Look.Amber),
		IdleFill = Look.White( 0.03f ),
	};

	Lane ActiveLane => Lane.ForLocalPlayer( Scene );
	GameDirector Director => ActiveLane?.Director;

	/// <summary>1-based number of the lane the local player is at, in world-Y order, as every "Lane n"
	/// reads. 1 before an avatar or lane resolves.</summary>
	int LaneNumber
	{
		get
		{
			var lane = ActiveLane;
			if ( lane is null ) return 1;
			var lanes = Scene.GetAllComponents<Lane>().Where( l => l.IsValid() ).OrderBy( l => l.WorldPosition.y ).ToList();
			var idx = lanes.FindIndex( l => l == lane );
			return idx < 0 ? 1 : idx + 1;
		}
	}

	/// <summary>Does the LOCAL player run this lane (STOP, RESET, the toggles mid-game)? True once they
	/// have claimed it with START; in the lobby the host is the default director.</summary>
	bool CanDirect => Director?.LocalIsDirector ?? false;

	/// <summary>Players joined to THIS lane, so the lobby tally is per lane.</summary>
	int JoinedCount
	{
		get
		{
			var laneId = ActiveLane?.GameObject.Id ?? Guid.Empty;
			if ( laneId == Guid.Empty ) return 0;
			return Scene?.GetAllComponents<TerryAvatar>().Count( a => a.IsValid() && a.Joined && a.JoinedLaneId == laneId ) ?? 0;
		}
	}

	string UpName
	{
		get
		{
			var d = Director;
			if ( d is null || d.CurrentPlayer < 0 || d.CurrentPlayer >= d.RosterNames.Count ) return "";
			return d.RosterNames[d.CurrentPlayer];
		}
	}

	bool Playing => Director?.Phase == GameDirector.GamePhase.Playing;

	// ── Lobby picks ───────────────────────────────────────────────────────────
	// In the lobby the host owns the director, so a joiner cannot write AimMode/CraneEnabled/Mode/Drill,
	// and only START may take ownership (GameDirector.SetAimMode). A pick is stashed here and handed to
	// StartGame. Null means no local pick: show the lane's own value.

	bool? pendingAim;
	bool? pendingCrane;
	GameDirector.LaneMode? pendingMode;
	GameDirector.PracticeDrill? pendingDrill;

	static readonly GameDirector.LaneMode[] ModeTiers = (GameDirector.LaneMode[])Enum.GetValues( typeof( GameDirector.LaneMode ) );
	static readonly GameDirector.PracticeDrill[] DrillTiers = (GameDirector.PracticeDrill[])Enum.GetValues( typeof( GameDirector.PracticeDrill ) );

	GameDirector.LaneMode ModeOn => pendingMode ?? (Director?.Mode ?? GameDirector.LaneMode.Play);
	GameDirector.PracticeDrill DrillOn => pendingDrill ?? (Director?.Drill ?? GameDirector.PracticeDrill.Regular);
	bool AimOn => pendingAim ?? (Director?.AimMode ?? false);
	bool CraneOn => pendingCrane ?? (Director?.CraneEnabled ?? true);

	void PickMode( GameDirector.LaneMode m )
	{
		var d = Director;
		if ( d is null ) return;
		if ( d.IsDirector ) { d.SetMode( m ); pendingMode = null; }
		else pendingMode = m;
	}

	void PickDrill( GameDirector.PracticeDrill dr )
	{
		var d = Director;
		if ( d is null ) return;
		if ( d.IsDirector ) { d.SetDrill( dr ); pendingDrill = null; }
		else pendingDrill = dr;
	}

	void ToggleAim()
	{
		var d = Director;
		if ( d is null ) return;
		if ( d.IsDirector ) { d.SetAimMode( !d.AimMode ); pendingAim = null; }
		else pendingAim = !AimOn;
	}

	void ToggleCrane()
	{
		var d = Director;
		if ( d is null ) return;
		if ( d.IsDirector ) { d.SetCraneEnabled( !d.CraneEnabled ); pendingCrane = null; }
		else pendingCrane = !CraneOn;
	}

	/// <summary>START claims the lane and begins the game with the lobby picks, which StartGame applies
	/// before the tip-off (it branches on Mode and racks for Drill).</summary>
	void StartAndApply()
	{
		var d = Director;
		if ( d is null ) return;
		d.StartGame( pendingMode, pendingDrill, pendingAim, pendingCrane );
		pendingAim = null;
		pendingCrane = null;
		pendingMode = null;
		pendingDrill = null;
	}

	void ToggleJoin()
	{
		var me = TerryAvatar.Local( Scene );
		if ( me is null ) return;
		if ( me.Joined )
		{
			me.Joined = false;
			me.JoinedLaneId = Guid.Empty;
		}
		else
		{
			// Join the lane walked up to; no station, nothing to join.
			var lane = me.ActiveLane;
			if ( lane is null ) return;
			me.JoinedLaneId = lane.GameObject.Id;
			me.Joined = true;
		}
	}

	/// <summary>GET IN LINE: one drill round in the practice queue. Getting in line means being here, so
	/// it joins this lane first if need be, in the same press. Joined is our own avatar's to set; the
	/// director's JoinQueueRpc tolerates the sync not having landed yet.</summary>
	void GetInLine()
	{
		var d = Director;
		var av = TerryAvatar.Local( Scene );
		var lane = ActiveLane;
		if ( d is null || av is null || lane is null ) return;
		if ( !av.Joined || av.JoinedLaneId != lane.GameObject.Id )
		{
			av.JoinedLaneId = lane.GameObject.Id;
			av.Joined = true;
		}
		d.JoinQueueRpc();
	}

	// ── Drawing and building ─────────────────────────────────────────────────

	protected override void Paint( PaintPanel panel, Painter painter, Rect bounds )
	{
		var me = TerryAvatar.Local( Scene );
		if ( Director is not null && me is not null && me.NearStation && !me.ControlsOpen )
			Look.Prompt( panel, painter, bounds, "Lane Controls", Look.Amber, Look.Ink( 0.54f ), Identity, Color.White );
	}

	protected override string StateKey()
	{
		var d = Director;
		var me = TerryAvatar.Local( Scene );
		if ( d is null || me is null || !me.ControlsOpen )
			return "";

		var canGetInLine = ModeOn == GameDirector.LaneMode.Practice && Playing && !d.LocalQueued;
		return $"{d.Id}:{LaneNumber}:{Playing}:{CanDirect}:{AimOn}:{CraneOn}:{ModeOn}:{DrillOn}:{canGetInLine}:{me.Joined}";
	}

	protected override void Build( Panel root )
	{
		var d = Director;
		var me = TerryAvatar.Local( Scene );
		if ( d is null || me is null || !me.ControlsOpen )
			return;

		var playing = Playing;

		var centre = Widgets.Centred();
		root.AddChild( centre );

		var card = Widgets.Card( 0f, () => Look.Ink( 0.8f ), () => Look.Rgba( 120, 160, 220, 0.5f ), 18f, 34f, 28f );
		card.Style.Width = Length.Percent( 70 );
		card.Style.Height = Length.Percent( 95 );
		centre.AddChild( card );

		// Header: the title and the game state, then the lane-wide toggles on a wrapping row.
		var header = Widgets.Column( 14f );
		var top = Widgets.Row( 12f );
		top.Style.Width = Length.Percent( 100 );
		top.AddChild( Widgets.Label( "LANE", 32f, Color.White, 800, 6f ) );
		top.AddChild( Widgets.Label( LaneNumber.ToString(), 32f, Look.LaneBlue, 800, 6f ) );
		top.AddChild( Widgets.Label( "CONTROLS", 32f, Color.White, 800, 6f ) );
		top.AddChild( Widgets.Spring() );
		var state = Widgets.Label( StateLine(), 20f, Look.White( 0.6f ), 700 );
		state.Live = StateLine;
		top.AddChild( state );
		header.AddChild( top );

		// The toggles show in the lobby as local picks applied on START (see above), and mid-game only to
		// whoever runs the lane. A bare toggle never claims the director (GameDirector.SetAimMode).
		if ( CanDirect || !playing )
		{
			var toggles = Widgets.Row( 14f, wrap: true );
			toggles.AddChild( Toggle( "Throw: ", AimOn ? "AIM" : "FREE", AimOn ? Look.PracticePurple : Look.LaneBlue,
				AimOn ? Look.Rgba( 155, 89, 182, 0.2f ) : Look.White( 0.06f ), ToggleAim ) );
			toggles.AddChild( Toggle( "Ball Crane: ", CraneOn ? "ON" : "OFF", CraneOn ? Look.Green : Look.White( 0.55f ),
				CraneOn ? Look.Green.WithAlpha( 0.18f ) : Look.White( 0.06f ), ToggleCrane ) );

			toggles.AddChild( Segments( Identity, ModeTiers.Select( m => (m.ToString().ToUpper(), ModeOn == m, (Action)(() => PickMode( m ))) ),
				16f, 14f, Look.Rgba( 52, 152, 219, 0.28f ), Look.LaneBlue ) );

			if ( ModeOn == GameDirector.LaneMode.Practice )
				toggles.AddChild( Segments( Look.Rgba( 155, 89, 182, 0.4f ), DrillTiers.Select( dr => (dr.ToString(), DrillOn == dr, (Action)(() => PickDrill( dr ))) ),
					15f, 12f, Look.Rgba( 155, 89, 182, 0.24f ), Look.PracticePurple ) );

			header.AddChild( toggles );
		}
		card.AddChild( header );

		// The scoreboard fills the card down to the buttons, which sit pinned at its bottom.
		var board = Widgets.Drawn( PaintBoard );
		board.Style.Height = Length.Auto;
		board.Style.FlexGrow = 1;
		board.Style.MinHeight = 16f;
		card.AddChild( board );

		// Game actions on the left; JOIN/LEAVE on the right beside CLOSE.
		var buttons = Widgets.Row( 12f );
		if ( !playing )
		{
			// Anyone at the lobby can START: it claims the lane's director so they run it.
			buttons.AddChild( Widgets.Button( "START", StartAndApply, Look.Rgba( 52, 152, 219, 0.9f ) ) );
		}
		else if ( CanDirect )
		{
			buttons.AddChild( Widgets.Button( "STOP", () => Director?.StopGame(), Look.Rgba( 155, 89, 182, 0.9f ) ) );
			// RESET: wipe this game's scores and start over from frame 1 with the same roster.
			buttons.AddChild( Widgets.Button( "RESET", () => Director?.ResetGame(), Look.Rgba( 230, 126, 34, 0.9f ) ) );
		}

		buttons.AddChild( Widgets.Spring() );

		// GET IN LINE: in a running practice lane, whenever you are not already queued or up.
		if ( ModeOn == GameDirector.LaneMode.Practice && playing && !d.LocalQueued )
			buttons.AddChild( Widgets.Button( "GET IN LINE", GetInLine, Look.Green.WithAlpha( 0.9f ) ) );

		if ( !playing )
			buttons.AddChild( Widgets.Button( me.Joined ? "LEAVE" : "JOIN", ToggleJoin,
				me.Joined ? Look.Red.WithAlpha( 0.9f ) : Look.Green.WithAlpha( 0.9f ) ) );

		buttons.AddChild( Widgets.Button( "CLOSE (E)", () => TerryAvatar.Local( Scene )?.RequestCloseControls(), Look.White( 0.12f ) ) );
		card.AddChild( buttons );
	}

	string StateLine()
	{
		var d = Director;
		if ( d?.GameOver ?? false ) return "GAME OVER";
		if ( !Playing ) return $"LOBBY — {JoinedCount} joined";
		return d.PracticeIdle ? "PRACTICE — get in line to bowl" : $"{UpName} is up";
	}

	/// <summary>"Throw: AIM" — a label and its value in the value's colour, on a bordered pill.</summary>
	static UiButton Toggle( string label, string value, Color valueColour, Color fill, Action pressed )
	{
		var button = new UiButton
		{
			Label = label, Value = value, ValueColor = valueColour, Pressed = pressed,
			Fill = fill, Border = Identity, BorderWidth = 1f,
			FontSize = 16f, PadX = 16f, PadY = 8f, Radius = 8f,
		};
		return button.Sized();
	}

	/// <summary>A segmented selector: one bordered strip with a segment per option, the one in force
	/// filled.</summary>
	static Panel Segments( Color border, IEnumerable<(string Label, bool On, Action Pressed)> options, float size, float padX, Color onFill, Color onText )
	{
		var strip = Widgets.Drawn( ( _, painter, bounds ) => Look.Box( painter, bounds, Look.White( 0.06f ), 8f, border, 1f ) );
		strip.Style.Width = Length.Auto;
		strip.Style.Height = Length.Auto;
		strip.Style.FlexDirection = FlexDirection.Row;
		strip.Style.AlignItems = Align.Center;
		strip.Style.FlexShrink = 0;
		strip.Style.PaddingLeft = 3f;
		strip.Style.PaddingRight = 3f;
		strip.Style.PaddingTop = 3f;
		strip.Style.PaddingBottom = 3f;

		foreach ( var (label, on, pressed) in options )
		{
			var segment = new UiButton
			{
				Label = label, Pressed = pressed,
				Fill = on ? onFill : Color.Transparent,
				TextColor = on ? onText : Look.White( 0.55f ),
				FontSize = size, PadX = padX, PadY = 6f, Radius = 6f,
			};
			strip.AddChild( segment.Sized() );
		}

		return strip;
	}

	/// <summary>The scoreboard area, drawn live. In Practice the card is moot: a PRACTICE MODE banner
	/// and the throw queue (front = the bowler up) replace the frame grid.</summary>
	void PaintBoard( PaintPanel panel, Painter painter, Rect bounds )
	{
		var d = Director;
		if ( d is null )
			return;

		if ( ModeOn == GameDirector.LaneMode.Practice )
		{
			var top = bounds.Top;
			var banner = ScoreCard.PracticeBanner( panel, painter, bounds.Left, top, 22f, 4f, 16f, 8f, 8f, 1f );
			ScoreCard.RightPair( panel, painter, bounds.Right, top + banner.y * 0.5f, "Drill:", DrillOn.ToString().ToUpper(), 15f,
				Look.White( 0.55f ), Look.PracticePurple );
			top += banner.y + 10f;
			top += panel.Line( painter, bounds.Left, top, "THROW QUEUE", Look.Style( 13f, Look.White( 0.4f ), letterSpacing: 2f ) ) + 8f;

			var queue = d.RosterNames?.ToList() ?? new();
			if ( queue.Count == 0 )
				EmptyQueue( panel, painter, bounds.Left + 4f, top + 8f );
			else
				ScoreCard.DrawQueue( panel, painter, bounds.Left, top, bounds.Width, queue, d.CurrentPlayer, Queue );
			return;
		}

		var players = d.BuildScoreView();
		if ( players.Count == 0 )
		{
			panel.Line( painter, bounds.Left + 4f, bounds.Top + 10f, "No bowlers yet — JOIN, then press START to run this lane.",
				Look.Style( 16f, Look.White( 0.5f ) ) );
			return;
		}

		ScoreCard.DrawGrid( panel, painter, bounds.Left, bounds.Top, players, Grid );
	}

	/// <summary>"No one in line. Press GET IN LINE to take a drill turn.", the button's name in its
	/// green: three runs, as a panel has no inline text flow.</summary>
	static void EmptyQueue( PaintPanel panel, Painter painter, float x, float y )
	{
		var body = Look.Style( 16f, Look.White( 0.5f ) );
		var key = Look.Style( 16f, Look.Green, weight: 800 );
		var space = panel.Measure( painter, "a a", body ).x - panel.Measure( painter, "aa", body ).x;
		const string lead = "No one in line. Press";
		panel.Line( painter, x, y, lead, body );
		x += panel.Measure( painter, lead, body ).x + space;
		panel.Line( painter, x, y, "GET IN LINE", key );
		x += panel.Measure( painter, "GET IN LINE", key ).x + space;
		panel.Line( painter, x, y, "to take a drill turn.", body );
	}
}
