using System.Text.Json;

static partial class Program
{
 static void SourceGeometryTransportPrefix()
 {
  // Actual client and admitted writer, constructor-free zero geometry, and
  // an explicitly MANUFACTURED JavaScript acknowledgement peer. Not a
  // completed traversal, independent source acceptance or scientific grant.
  Need(OperatingSystem.IsLinux(),"dedicated pipe fixture requires Linux");
  using var requests=new FileStream(new Microsoft.Win32.SafeHandles.SafeFileHandle((IntPtr)3,true),FileAccess.Write);
  using var replies=new FileStream(new Microsoft.Win32.SafeHandles.SafeFileHandle((IntPtr)4,true),FileAccess.Read);
  using var profile=JsonDocument.Parse(JsonSerializer.Serialize(new{capture=CaptureDeclaration()},Json));
  using var client=(IDisposable)New("MixedSourcePreparationClient",requests,replies,profile.RootElement,CaptureDeclaration(),
   New("MixedTemplateTransportLimits",2000000,536870912L,100000,8388608L,15000));
  Await(client,"BeginAsync");Call(client,"RequireCaptureDeclaration",CaptureDeclaration());
  foreach(string id in SourceIds())Await(client,"ValidateAsync",Template(id));
  Await(client,"CompleteTemplateValidationAsync");Await(client,"PrepareAsync",Template("point0"));
  var geometry=new GeometryWireFixture(Source);
  using var scope=geometry.Scope();using var value=(IDisposable)Call(geometry.Writer(),"Background",geometry.Background())!;
  Await(client,"ValidateGeometryAsync","point0","background/geometry",value);
  Need(!(bool)Get(client,"Completed")&&!(bool)Get(client,"Failed"),"geometry ACK does not complete traversal");
  Console.WriteLine("manufactured-geometry-prefix-ok");
 }
}
