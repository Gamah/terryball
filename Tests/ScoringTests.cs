using Xunit;

namespace Terryball.Tests;

public class ScoringTests
{
	/// <summary>Frames from a compact card: "X" a strike, "7/" a spare, "81" an open frame, "-" a miss;
	/// frames separated by spaces.</summary>
	static List<List<int>> Card( string card )
	{
		var frames = new List<List<int>>();
		foreach ( var fr in card.Split( ' ', StringSplitOptions.RemoveEmptyEntries ) )
		{
			var balls = new List<int>();
			foreach ( var c in fr )
			{
				balls.Add( c switch { 'X' => 10, '/' => 10 - balls[^1], '-' => 0, _ => c - '0' } );
			}
			frames.Add( balls );
		}
		while ( frames.Count < 10 ) frames.Add( new List<int>() );
		return frames;
	}

	static int Total( string card )
	{
		var cum = Scoring.ScoreThrough( Card( card ), out var have );
		Assert.True( have[9], "game not complete" );
		return cum[9];
	}

	[Theory]
	[InlineData( "X X X X X X X X X XXX", 300 )]
	[InlineData( "-- -- -- -- -- -- -- -- -- --", 0 )]
	[InlineData( "9- 9- 9- 9- 9- 9- 9- 9- 9- 9-", 90 )]
	[InlineData( "5/ 5/ 5/ 5/ 5/ 5/ 5/ 5/ 5/ 5/5", 150 )]
	[InlineData( "X 7/ 9- X -8 8/ -6 X X X81", 167 )]
	[InlineData( "X X X X X X X X X X9/", 289 )]
	public void CompleteGames( string card, int total ) => Assert.Equal( total, Total( card ) );

	[Fact]
	public void StrikeWaitsForItsTwoBonusBalls()
	{
		Scoring.ScoreThrough( Card( "X 3" ), out var have );
		Assert.False( have[0] );
		var cum = Scoring.ScoreThrough( Card( "X 34" ), out have );
		Assert.True( have[0] );
		Assert.Equal( 17, cum[0] );
		Assert.Equal( 24, cum[1] );
	}

	[Fact]
	public void SpareWaitsForOneBonusBall()
	{
		Scoring.ScoreThrough( Card( "7/" ), out var have );
		Assert.False( have[0] );
		var cum = Scoring.ScoreThrough( Card( "7/ 4" ), out have );
		Assert.Equal( 14, cum[0] );
		Assert.False( have[1] );
	}

	[Fact]
	public void TenthNeedsItsThirdBallOnlyWhenEarned()
	{
		Scoring.ScoreThrough( Card( "-- -- -- -- -- -- -- -- -- 72" ), out var have );
		Assert.True( have[9] );
		Scoring.ScoreThrough( Card( "-- -- -- -- -- -- -- -- -- 7/" ), out have );
		Assert.False( have[9] );
	}

	[Theory]
	[InlineData( new[] { 10 }, false, true, false )]
	[InlineData( new[] { 7 }, false, false, false )]
	[InlineData( new[] { 7, 2 }, false, true, false )]
	[InlineData( new[] { 10 }, true, false, true )]
	[InlineData( new[] { 7 }, true, false, false )]
	[InlineData( new[] { 7, 2 }, true, true, false )]
	[InlineData( new[] { 7, 3 }, true, false, true )]
	[InlineData( new[] { 10, 10 }, true, false, true )]
	[InlineData( new[] { 10, 4 }, true, false, false )]
	[InlineData( new[] { 10, 4, 6 }, true, true, false )]
	public void AfterBall( int[] frame, bool tenth, bool done, bool fresh ) =>
		Assert.Equal( (done, fresh), Scoring.AfterBall( frame, tenth ) );

	[Theory]
	[InlineData( new[] { 10 }, false, "", "X" )]
	[InlineData( new[] { 7, 3 }, false, "7", "/" )]
	[InlineData( new[] { 0, 0 }, false, "-", "-" )]
	public void Marks( int[] frame, bool tenth, string first, string second )
	{
		var marks = Scoring.BallMarks( frame.ToList(), tenth );
		Assert.Equal( first, marks[0] );
		Assert.Equal( second, marks[1] );
	}

	[Theory]
	[InlineData( new[] { 10, 10, 10 }, "X", "X", "X" )]
	[InlineData( new[] { 10, 4, 6 }, "X", "4", "/" )]
	[InlineData( new[] { 7, 3, 10 }, "7", "/", "X" )]
	[InlineData( new[] { 10, 10, 0 }, "X", "X", "-" )]
	public void TenthMarks( int[] frame, string a, string b, string c ) =>
		Assert.Equal( new[] { a, b, c }, Scoring.BallMarks( frame.ToList(), tenth: true ) );

	[Fact]
	public void StreakCountsTenthFrameBonusStrikes() =>
		Assert.Equal( 12, Scoring.StrikeStreak( Card( "X X X X X X X X X XXX" ), 9 ) );

	[Fact]
	public void StreakBreaksOnASpare() =>
		Assert.Equal( 1, Scoring.StrikeStreak( Card( "X 7/ X" ), 2 ) );

	[Fact]
	public void FramesRoundTrip()
	{
		var frames = Card( "X 7/ 9- X -8 8/ -6 X X X81" );
		Assert.Equal( frames, Scoring.DecodeFrames( Scoring.EncodeFrames( frames ) ) );
		Assert.Equal( 10, Scoring.DecodeFrames( "" ).Count );
	}

	[Fact]
	public void SplitsRoundTrip()
	{
		var decoded = Scoring.DecodeSplits( Scoring.EncodeSplits( [(2, 0), (2, 1), (9, 2)] ) );
		Assert.Equal( new HashSet<int> { 0, 1 }, decoded[2] );
		Assert.Equal( new HashSet<int> { 2 }, decoded[9] );
		Assert.Empty( Scoring.DecodeSplits( "" ) );
	}
}
