using System.Diagnostics;
using System.Text.Json;
using FT=System.Collections.Generic.Dictionary<(int Form,int Blade,int K0,int K1),Scalar>;

// OUTCOME-BLIND resource measurement. Runs the guarded kernel constructors on
// the retained phase626 X tensor and prints only admission counters, elapsed
// time and managed-heap observations. It never prints or stores a coefficient,
// or a check outcome, and it writes no file. Tensor SIZES (record counts and
// integer bit lengths, aggregated per object, never per coordinate or value)
// are printed because the trace ceilings need them. This is a budget
// measurement for the resource pack, NOT a scientific execution.
// Usage: <repoRoot> <point> [metric,jet ...] | <repoRoot> --selftest |
//        <repoRoot> --diagnostic gradeTen|acceleration|secondJets | <repoRoot> --ward <point> metric,jet ...
// Discards every callback argument. Check outcomes, results and tensors are
// never inspected, stored or printed; only the admission counters around the
// call are reported. A thrown structural refusal would still be visible as a
// crash and must then be reported as such, not hidden.
sealed class Discard:IMixedDiagnosticEvidence
{
 public long Calls;
 public void Check(string name,bool passed)=>Calls++;
 public void Ward(string name,WardActionResult result)=>Calls++;
 public void Acceleration(string name,WardAccelerationResult result)=>Calls++;
 public void Original(string name,OriginalMixedResult result)=>Calls++;
 public void SecondJet(string name,FT value)=>Calls++;
 public void Begin(string diagnostic,DiagnosticMenu menu)=>Calls++;
 public void Background(string name,MixedBackground background)=>Calls++;
 public void GeometryLeaf(string name,int degree,FT value)=>Calls++;
 public void Geometry(string name,MixedBackground background,MixedMetricGerm germ)=>Calls++;
 public void Tensor(string name,int degree,FT value,bool expanded)=>Calls++;
 public void Scalars(string name,Rational[] values)=>Calls++;
 public void End(string diagnostic)=>Calls++;
}
static class KernelBudget
{
 const long Max=9007199254740991;
 static readonly MixedProducerAdmission.Limits Open=new(Max,Max,Max,Max,Max,Max,Max,Max,Max,Max,Max,
  new(Max,Max,Max,Max,Max,Max,Max,Max,Max,Max),new(Max,Max,Max,Max,Max,Max));
 static FT LoadX(string root,int point)=>MixedCertifiedInputLoader.Load(root,point).X;
 // Loader refusals on a manufactured copy: one flipped byte in each pinned file.
 static int SelfTest(string root)
 {
  const string o="studies/phase626_fixed_cubic_full_stationary_residual_certificate_001/output/";
  string[] files=[o+"fixed_cubic_full_stationary_residual_certificate_summary.json",o+"point0_context.json",o+"chunks/p0_kinetic_X_inputs_g000.json"];
  int passed=0;
  for(int bad=-1;bad<files.Length+1;bad++)
  {
   string temp=Directory.CreateTempSubdirectory("a68-certified-input-").FullName;
   try
   {
    for(int i=0;i<files.Length;i++)
    {
     string target=Path.Combine(temp,files[i]);Directory.CreateDirectory(Path.GetDirectoryName(target)!);
     var bytes=File.ReadAllBytes(Path.Combine(root,files[i]));
     if(i==bad)bytes[bytes.Length/2]^=1;
     if(bad==files.Length&&i==2)bytes=[..bytes,(byte)' '];
     File.WriteAllBytes(target,bytes);
    }
    using var scope=MixedProducerAdmission.Enter(Open);bool refused=false,ok=false;
    try{var input=MixedCertifiedInputLoader.Load(temp,0);ok=input.Point==0&&input.X.Count>0&&input.Epsilon.Numerator.Sign>0;}
    catch(MixedProducerAdmission.Refused){refused=true;}
    bool expected=bad<0?ok&&!scope.Snapshot().Poisoned:refused&&scope.Snapshot().Poisoned;
    Console.WriteLine((expected?"PASS ":"FAIL ")+(bad<0?"authentic copy loads":bad<files.Length?"flipped byte refused: "+Path.GetFileName(files[bad]):"appended byte refused"));
    if(expected)passed++;
   }
   finally{Directory.Delete(temp,true);}
  }
  using(var scope=MixedProducerAdmission.Enter(Open))
  {
   bool refused=false;try{MixedCertifiedInputLoader.Load(root,2);}catch(MixedProducerAdmission.Refused){refused=true;}
   Console.WriteLine((refused?"PASS ":"FAIL ")+"unknown point refused");if(refused)passed++;
  }
  Console.WriteLine($"{passed}/6 certified-input loader checks");return passed==6?0:1;
 }
 // Sizes only: tensors, largest record count, total records, largest and total
 // numerator+denominator bit length. No key, sign or value leaves this method.
 static object Sizes(params object[] owners)
 {
  long tensors=0,records=0,maxRecords=0,bits=0,maxBits=0;
  void One(FT t)
  {
   tensors++;records+=t.Count;maxRecords=Math.Max(maxRecords,t.Count);
   foreach(var v in t.Values)foreach(var q in new[]{v.Real,v.Imaginary})
   {long n=MixedProducerAdmission.Bits(q.Numerator)+MixedProducerAdmission.Bits(q.Denominator);bits+=n;maxBits=Math.Max(maxBits,n);}
  }
  foreach(var owner in owners)foreach(var p in owner.GetType().GetProperties())
  {
   object? value=p.GetValue(owner);
   if(value is FT one)One(one);
   else if(value is System.Collections.IEnumerable many&&value is not string)foreach(var item in many)if(item is FT each)One(each);
  }
  return new{tensors,records,maxRecords,bits,maxBits};
 }
 static void Report(string label,Stopwatch clock,MixedProducerAdmission.Scope scope,ref MixedProducerAdmission.Report last,object? sizes=null)
 {
  var now=scope.Snapshot();
  Console.WriteLine(JsonSerializer.Serialize(new{label,seconds=Math.Round(clock.Elapsed.TotalSeconds,2),
   managedBytes=GC.GetTotalMemory(false),allocatedBytes=GC.GetTotalAllocatedBytes(false),workingSet=Process.GetCurrentProcess().PeakWorkingSet64,
   integerOperations=now.IntegerOperations-last.IntegerOperations,integerWorkBits=now.IntegerWorkBits-last.IntegerWorkBits,
   rationalConstructions=now.RationalConstructions-last.RationalConstructions,gcdCalls=now.GcdCalls-last.GcdCalls,
   tensorInsertions=now.Tensors.Insertions-last.Tensors.Insertions,tensorPairVisits=now.Tensors.PairVisits-last.Tensors.PairVisits,
   tensorDictionaries=now.Tensors.Dictionaries-last.Tensors.Dictionaries,matrixObjects=now.Matrices.Objects-last.Matrices.Objects,
   matrixCells=now.Matrices.Cells-last.Matrices.Cells,poisoned=now.Poisoned,sizes}));
  last=now;clock.Restart();
 }
 static int Main(string[] args)
 {
  if(args.Length<2){Console.Error.WriteLine("usage: <repoRoot> <point> [metric,jet ...]");return 2;}
  if(args[1]=="--selftest")return SelfTest(args[0]);
  if(args[1]=="--diagnostic")
  {
   using var d=MixedProducerAdmission.Enter(Open);var l=d.Snapshot();var c=Stopwatch.StartNew();var sink=new Discard();
   switch(args[2])
   {
    case "gradeTen":MixedDiagnostics.GradeTen(sink);break;
    case "acceleration":MixedDiagnostics.Acceleration(sink);break;
    case "secondJets":MixedDiagnostics.SecondJets(sink);break;
    default:return 2;
   }
   Report("diagnostic "+args[2],c,d,ref l,new{callbacks=sink.Calls});return 0;
  }
  if(args[1]=="--ward")
  {
   int wp=int.Parse(args[2]);using var w=MixedProducerAdmission.Enter(Open);var l=w.Snapshot();var c=Stopwatch.StartNew();
   var wb=new MixedBackground(wp,LoadX(args[0],wp));Report("background point"+wp,c,w,ref l);
   foreach(string pair in args.Skip(3))
   {
    var parts=pair.Split(',');var wg=new MixedMetricGerm(wb,int.Parse(parts[0]),int.Parse(parts[1]));
    if(!MixedWardControls.InMenu(wg)){Console.Error.WriteLine("not a Ward menu germ: "+pair);return 2;}
    Report("germ "+pair,c,w,ref l);var sink=new Discard();MixedWardControls.Evaluate(wb,wg,sink);
    Report("ward "+pair,c,w,ref l,new{callbacks=sink.Calls});
   }
   return 0;
  }
  int point=int.Parse(args[1]);using var scope=MixedProducerAdmission.Enter(Open);var last=scope.Snapshot();var clock=Stopwatch.StartNew();
  var x=LoadX(args[0],point);Report("loadX",clock,scope,ref last);
  var b=new MixedBackground(point,x);clock.Stop();var bs=Sizes(b);Report("background point"+point,clock,scope,ref last,bs);
  foreach(string pair in args.Skip(2))
  {
   var parts=pair.Split(',');int m=int.Parse(parts[0]),j=int.Parse(parts[1]);
   var g=new MixedMetricGerm(b,m,j);clock.Stop();var gs=Sizes(g);Report($"germ m{m}_j{j}",clock,scope,ref last,gs);
   var row=new MixedVariation(b,g);clock.Stop();var rs=Sizes(row);Report($"variation m{m}_j{j}",clock,scope,ref last,rs);
  }
  return 0;
 }
}
