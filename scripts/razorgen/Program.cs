// razorgen <code-root> <out-dir>: every .razor under code-root becomes one .cs under out-dir,
// named after its path so two components of the same name in different folders do not collide.
var root = Path.GetFullPath( args[0] );
var outDir = Path.GetFullPath( args[1] );
Directory.CreateDirectory( outDir );
foreach ( var stale in Directory.GetFiles( outDir, "*.cs" ) ) File.Delete( stale );

int n = 0;
foreach ( var path in Directory.GetFiles( root, "*.razor", SearchOption.AllDirectories ).OrderBy( x => x ) )
{
	var local = Path.GetRelativePath( root, path ).Replace( '\\', '/' );
	var text = File.ReadAllText( path );
	// Folder namespacing is computed from the path, so the full path below would produce a namespace
	// from the whole directory tree. Every component here declares its own, which makes that a
	// non-question; one that does not is refused rather than quietly misplaced.
	if ( !text.Contains( "@namespace" ) )
	{
		Console.Error.WriteLine( $"razorgen: {local} declares no @namespace" );
		return 1;
	}
	// The engine passes the project-relative path, which it resolves itself. The generated #line
	// directives are the only reader here, and the compiler resolves them against its own working
	// directory, so they carry the full path.
	var code = Sandbox.Razor.RazorProcessor.GenerateFromSource( text, path );
	File.WriteAllText( Path.Combine( outDir, local.Replace( '/', '.' ) + ".cs" ), code );
	n++;
}
Console.WriteLine( $"razorgen: {n} components -> {outDir}" );
return 0;
