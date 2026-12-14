using Sandbox;
using System.Threading;
using System.Threading.Tasks;

namespace Terryball;

/// <summary>
/// Terry's body, shared by the walking avatar and the Terry inside the ball: the engine's Human model on
/// its AnimGraph2 graph, dressed through the engine's <see cref="Dresser"/>.
/// </summary>
public static class TerryBody
{
	public const string ModelPath = "models/citizen_human/human.vmdl";

	/// <summary>`human.vmdl` names the legacy `human.vanmgrph` as its graph, so this one is set explicitly, as
	/// the engine's own tests do.</summary>
	public const string GraphPath = "models/citizen_human/animgraphs/human.ag";

	/// <summary>Puts the Human model on <paramref name="renderer"/> and runs it on <see cref="GraphPath"/>.</summary>
	public static void Build( SkinnedModelRenderer renderer )
	{
		renderer.Model = Model.Load( ModelPath );
		UseGraph( renderer );
	}

	/// <summary>Runs <paramref name="renderer"/> on <see cref="GraphPath"/> unless it already does. Every client
	/// calls it on a networked body, rather than trusting the graph to arrive with the spawn.</summary>
	public static void UseGraph( SkinnedModelRenderer renderer )
	{
		var graph = Sandbox.Animation.Graph.Load( GraphPath );
		if ( graph is not null && renderer.Animation.Graph != graph )
			renderer.Animation.Graph = graph;
	}

	/// <summary>Dresses <paramref name="renderer"/> in <paramref name="clothing"/>: the Dresser fits the Human's
	/// skin, eyes and underwear from it and downloads Workshop and inventory items not yet on disk.</summary>
	public static Task DressAsync( SkinnedModelRenderer renderer, ClothingContainer clothing, CancellationToken token )
	{
		var dresser = Dresser.GetOrCreate( renderer );
		dresser.UpdateAppearance( clothing );
		return dresser.ApplyAsync( clothing, token );
	}
}
