using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

static partial class Program
{
 // MANUFACTURED schedules assembled independently of the coordinator's code
 // path: explicit record bytes "op LF json LF" and cumulative prefix digests.
 // Operation names/parameters here are arbitrary test text. They are NOT a
 // source-derived recipe and no recorder, kernel or scientific sink executes.
 static object ParameterSchedule(IReadOnlyList<(string Op,string Json)> operations,int zeros,int block=256)
 {
  using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);var checkpoints=new List<string>();long bytes=0;int count=0;
  foreach(var (op,json) in operations)
  {
   var record=Encoding.ASCII.GetBytes(op+"\n"+json+"\n");hash.AppendData(record);bytes+=record.Length;count++;
   if(count%block==0)checkpoints.Add(Convert.ToHexString(hash.GetCurrentHash()).ToLowerInvariant());
  }
  return new{count,zeros,bytes,blockNodes=block,checkpoints=checkpoints.ToArray(),sha256=Convert.ToHexString(hash.GetCurrentHash()).ToLowerInvariant()};
 }
 static List<(string Op,string Json)> ManufacturedOperations(int count)
 {
  var list=new List<(string,string)>();
  for(int i=0;i<count;i++)list.Add(i%3==0?("scale","{\"real\":\"-"+(i+1)+"/2\",\"imaginary\":\"0\"}"):i%3==1?("sum","{}"):("component","{\"form\":"+i+"}"));
  return list;
 }
 // Binds point0 with a manufactured peer schedule and positions the geometry
 // and leaf prerequisites that these parameter tests do not examine.
 static SourceCoordinatorFixture ParameterFixture(IReadOnlyList<(string Op,string Json)> operations,int zeros,Func<SourceCoordinatorFixture>? create=null,bool bind=true)
 {
  var f=create?.Invoke()??new SourceCoordinatorFixture();f.Transport.Requests.Schedule=id=>id=="point0"?ParameterSchedule(operations,zeros):ParameterSchedule([],0);
  f.Freeze();if(bind)f.Bind("point0");return f;
 }
 static void Feed(SourceCoordinatorFixture f,IEnumerable<(string Op,string Json)> operations,string id="point0")
 {foreach(var (op,json) in operations)f.Parameter(id,op,json);}
 static void SourceCoordinatorParameterTests()
 {
  TemplateNodes=1000;try{ParameterTests();}finally{TemplateNodes=100;}
 }
 static void ParameterTests()
 {
  Test("coordinator parameter schedule accepts exact ordered operations across blocks and a trailing partial block",()=>
  {
   var operations=ManufacturedOperations(600);using var f=ParameterFixture(operations,2);
   Need(f.ParameterStages.SequenceEqual(new[]{("point0",600)}),"one prospective schedule admission with the independent count");
   using(var scope=f.Geometry.Scope())
   {
    f.Parameter("point0","zero","{}");Feed(f,operations.Take(300));f.Parameter("point0","zero","{}");Feed(f,operations.Skip(300));
   }
   Need((int)SourceCoordinatorField(f.Coordinator,"parameterAt")! ==600&&(int)SourceCoordinatorField(f.Coordinator,"parameterZeros")! ==2,"complete schedule consumed");
   int frames=f.Transport.Requests.Frames;f.Background("point0");
   Need(f.Transport.Requests.Frames==frames+1&&(int)SourceCoordinatorField(f.Coordinator,"parameterContexts")! ==1,"checkpoint accepted only after the complete schedule");
   Need(SourceCoordinatorField(f.Coordinator,"parameters") is null&&SourceCoordinatorField(f.Coordinator,"parameterHash") is null,"schedule retired with its context");
  });
  Test("coordinator rejects a wrong parameter or operation at its block boundary, never later than the block",()=>
  {
   foreach(string mode in new[]{"parameter","operation","order"})
   {
    var operations=ManufacturedOperations(600);using var f=ParameterFixture(operations,0);var actual=operations.ToList();
    if(mode=="parameter")actual[9]=("scale","{\"real\":\"-11/3\",\"imaginary\":\"0\"}");
    else if(mode=="operation")actual[9]=("sum","{}");
    else(actual[10],actual[11])=(actual[11],actual[10]);
    using var scope=f.Geometry.Scope();Feed(f,actual.Take(255));
    Need(!(bool)Get(f.Coordinator,"Failed"),"block-granular: the mismatch is not yet observable before the boundary (documented limit)");
    f.Reject(()=>f.Parameter("point0",actual[255].Op,actual[255].Json));
    Need(SourceCoordinatorField(f.Coordinator,"parameters") is null,"failed schedule state cleared");
   }
  });
  Test("coordinator checkpoint refuses a wrong trailing block and missing operations; extra operations fail at once",()=>
  {
   foreach(string mode in new[]{"trailing","short","extra","none"})
   {
    var operations=ManufacturedOperations(300);using var f=ParameterFixture(operations,0);var actual=operations.ToList();int frames;
    if(mode=="trailing")actual[290]=("component","{\"form\":0}");
    using(var scope=f.Geometry.Scope())
    {
     if(mode!="none")Feed(f,mode=="short"?actual.Take(299):actual);
     if(mode=="extra"){f.Reject(()=>f.Parameter("point0","sum","{}"));continue;}
    }
    frames=f.Transport.Requests.Frames;f.Reject(()=>f.Background("point0"));
    Need(f.Transport.Requests.Frames==frames,"no checkpoint request without the complete matching schedule");
   }
  });
  Test("coordinator zero operations are parameterless and bounded by the independent ceiling",()=>
  {
   foreach(string mode in new[]{"ceiling","content"})
   {
    using var f=ParameterFixture(ManufacturedOperations(3),1);using var scope=f.Geometry.Scope();
    if(mode=="ceiling"){f.Parameter("point0","zero","{}");f.Reject(()=>f.Parameter("point0","zero","{}"));}
    else f.Reject(()=>f.Parameter("point0","zero","{\"real\":\"1\"}"));
   }
  });
  Test("coordinator parameter callback requires scope active plan exact context closed names and ASCII object text",()=>
  {
   foreach(string mode in new[]{"scope","plan","context","null-context","leaf","name","empty-name","null-name","array","non-ascii","stale"})
   {
    var operations=ManufacturedOperations(3);using var f=ParameterFixture(operations,0,bind:mode!="plan");
    if(mode=="plan")f.Bind("point0",validatePlan:false);
    void Try()=>f.Reject(()=>
    {
     if(mode=="array"){using var d=JsonDocument.Parse("[]");Call(f.Coordinator,"ValidateParameter","point0","sum",d.RootElement.Clone());}
     else f.Parameter(mode=="context"?"point1":mode=="null-context"?null:"point0",
      mode=="leaf"?"leaf":mode=="name"?"scale2":mode=="empty-name"?"":mode=="null-name"?null:operations[0].Op,
      mode=="non-ascii"?"{\"real\":\"é\",\"imaginary\":\"0\"}":operations[0].Json);
    });
    if(mode=="scope")Try();
    else if(mode=="stale")
    {using(var scope=f.Geometry.Scope())Feed(f,operations);f.Background("point0");using var later=f.Geometry.Scope();Try();}
    else{using var scope=f.Geometry.Scope();Try();}
   }
  });
  Test("coordinator parameter quotas are prospective cumulative and bounded by declared trace nodes",()=>
  {
   foreach(string mode in new[]{"operations","zeros","bytes","trace","operation-bytes","admission"})
   {
    var operations=ManufacturedOperations(mode=="trace"?1001:8);long total=operations.Sum(o=>(long)o.Op.Length+o.Json.Length+2);
    using var f=ParameterFixture(operations,mode=="zeros"?2:1,()=>new SourceCoordinatorFixture(
     parameterOperations:mode=="operations"?7:100000000,parameterZeros:mode=="zeros"?1:100000000,
     parameterBytes:mode=="bytes"?total-1:1000000000,parameterOperationBytes:mode=="operation-bytes"?8:65536),bind:false);
    if(mode=="admission")f.OnParameterAdmission=(_,_)=>throw new InvalidOperationException("manufactured parameter schedule refusal");
    if(mode=="operation-bytes"){f.Bind("point0");using var scope=f.Geometry.Scope();f.Reject(()=>f.Parameter("point0",operations[0].Op,operations[0].Json));}
    else f.Reject(()=>f.Bind("point0"));
   }
  });
  Test("client rejects malformed parameter schedules in the prepare acknowledgement",()=>
  {
   foreach(string mode in new[]{"block","checkpoint-count","hex","negative","inconsistent","missing","extra"})
   {
    using var f=new SourceCoordinatorFixture();var operations=ManufacturedOperations(300);
    f.Transport.Requests.Schedule=_=>mode switch
    {
     "block"=>ParameterSchedule(operations,0,255),
     "negative"=>new{count=0,zeros=-1,bytes=0L,blockNodes=256,checkpoints=Array.Empty<string>(),sha256=EmptyParameterHash},
     "inconsistent"=>new{count=0,zeros=0,bytes=5L,blockNodes=256,checkpoints=Array.Empty<string>(),sha256=EmptyParameterHash},
     _=>ParameterSchedule(operations,0)
    };
    f.Transport.Requests.Change=(operation,wire)=>operation!="prepare"?wire:mode switch
    {
     "checkpoint-count"=>wire.Replace("\"checkpoints\":[\"","\"checkpoints\":[\""+new string('0',64)+"\",\"",StringComparison.Ordinal),
     "hex"=>wire.Replace("\"sha256\":\""+ParameterFinal(operations),"\"sha256\":\""+ParameterFinal(operations).ToUpperInvariant(),StringComparison.Ordinal),
     "missing"=>wire.Replace("\"parameters\":{","\"renamed\":{",StringComparison.Ordinal),
     "extra"=>wire.Replace("\"parameters\":{","\"parameters\":{\"unknown\":null,",StringComparison.Ordinal),
     _=>wire
    };
    f.Freeze();f.Reject(()=>f.Bind("point0"));Need(f.ParameterStages.Count==0,"no schedule admission after rejected acknowledgement");
   }
  });
 }
 // Cross-language text fixture. Parameters go through the PRODUCTION
 // MixedTrace.MatrixArg, Rational.ToString and MixedTrace.JsonOptions, then
 // SerializeToElement/GetRawText exactly as the recorder hands them to its
 // validator. The anonymous shapes below restate the MixedAlgebra call sites;
 // they are not those call sites, and no kernel, tensor or recorder executes.
 static void ParameterRecords()
 {
  var g=new GeometryWireFixture(Source);var options=(JsonSerializerOptions)T("MixedTrace").GetField("JsonOptions")!.GetValue(null)!;
  using var scope=g.Scope(); // the guarded build serializes rationals only inside an admission scope
  object matrix=g.Matrix();var data=(Array)Get(matrix,"Data");
  for(int i=0;i<14;i++)for(int j=0;j<14;j++)data.SetValue(g.Rational(0,1),i,j);
  data.SetValue(g.Rational(1,2),0,0);data.SetValue(g.Rational(2,1),0,7);data.SetValue(g.Rational(-3,1),7,0);
  object arg=g.Static("MixedTrace","MatrixArg",matrix);string R(System.Numerics.BigInteger n,System.Numerics.BigInteger d)=>g.Rational(n,d).ToString()!;
  var rows=new (string Op,object? Parameters)[]
  {
   ("unit",new{form=3,blade=16,real=R(-1,2),imaginary=R(0,1)}),("scale",new{real=R(907712,1),imaginary="0"}),("scale",new{real=R(1,3),imaginary="0"}),
   ("product",new{kind='W'.ToString()}),("product",new{kind='A'.ToString()}),("transpose",new{kind='C'.ToString()}),("star",null),
   ("spin",arg),("starAdjoint",new{degree=14}),("motion",arg),("pullback",arg),("raise",null),("contract",new{axis=13}),("component",new{form=16383}),("sum",null)
  };
  var records=new List<(string Op,string Json)>();
  foreach(var (op,parameters) in rows)records.Add((op,JsonSerializer.SerializeToElement(parameters??new{},options).GetRawText()));
  Console.WriteLine(JsonSerializer.Serialize(new{records=records.Select(r=>new[]{r.Op,r.Json}).ToArray(),schedule=ParameterSchedule(records,0)},Json));
 }
 // Typed Action<string,MixedProducerAdmission.Report> over an untyped test body.
 static Delegate ResourceCallback(Action<string,object> body)
 {
  var id=System.Linq.Expressions.Expression.Parameter(typeof(string));var report=System.Linq.Expressions.Expression.Parameter(T("MixedProducerAdmission+Report"));
  return System.Linq.Expressions.Expression.Lambda(typeof(Action<,>).MakeGenericType(typeof(string),report.Type),
   System.Linq.Expressions.Expression.Invoke(System.Linq.Expressions.Expression.Constant(body),id,System.Linq.Expressions.Expression.Convert(report,typeof(object))),id,report).Compile();
 }
 // Structural wiring ONLY. The callback here is a test recorder, not a
 // resource policy; no operator, matrix, height or memory proof is implied.
 static void SourceCoordinatorResourceTests()
 {
  Test("coordinator structurally declares the sink prerequisites interface without claiming authorization",()=>
  {
   Need(T("IMixedAuditSinkPrerequisites").IsAssignableFrom(T("MixedSourcePreparationCoordinator")),"compile-checked member conformance");
   var parameters=T("MixedSourcePreparationCoordinator").GetConstructors().Single().GetParameters();
   Need(parameters.Single(p=>p.Name=="admitResources").ParameterType.GetGenericArguments()[1]==T("MixedProducerAdmission+Report")&&parameters.All(p=>!p.IsOptional),
    "mandatory explicit resource policy callback receiving the live producer report");
  });
  Test("coordinator resource check follows pending and open-point contexts and hands over the live report",()=>
  {
   using var f=new SourceCoordinatorFixture();f.Freeze();f.Bind("point0");object? seen=null;f.OnResourceAdmission=(_,report)=>seen=report;
   using(var scope=f.Geometry.Scope())f.Resources("point0");
   Need(seen is not null&&seen.GetType()==T("MixedProducerAdmission+Report")&&!(bool)Get(seen,"Poisoned"),"live unpoisoned producer report delivered to the policy");
   f.Background("point0");using(var scope=f.Geometry.Scope())f.Resources("point0");
   f.Bind("point0/m0_j0");
   using(var scope=f.Geometry.Scope()){f.Resources("point0/m0_j0");f.Resources("point0");}
   f.Context("point0/m0_j0");using(var scope=f.Geometry.Scope())f.Resources("point0");
   Need(f.ResourceStages.SequenceEqual(new[]{"point0","point0","point0/m0_j0","point0","point0"}),"each boundary reached the mandatory policy exactly once");
  });
  Test("coordinator refuses a synchronous producer callback from a second thread",()=>
  {
   using var f=new SourceCoordinatorFixture();f.Freeze();f.Bind("point0");Exception? other=null;
   var thread=new Thread(()=>{try{using var scope=f.Geometry.Scope();f.Resources("point0");}catch(Exception e){other=e;}});thread.Start();thread.Join();
   Need(other is InvalidOperationException&&other.Message.Contains("single producer thread",StringComparison.Ordinal)&&(bool)Get(f.Coordinator,"Failed")&&f.ResourceStages.Count==0,
    "cross-thread callback poisons the coordinator before any policy runs");
  });
  Test("coordinator resource check rejects foreign stale early and scope-less contexts",()=>
  {
   foreach(string mode in new[]{"early","scope","foreign","other-point","stale","null"})
   {
    using var f=new SourceCoordinatorFixture();if(mode=="early")f.Start();else{f.Freeze();f.Bind("point0");}
    if(mode=="stale"){f.Background("point0");f.Bind("point0/m0_j0");f.Context("point0/m0_j0");}
    void Try()=>f.Reject(()=>f.Resources(mode=="foreign"?"point0/m0_j0":mode=="other-point"?"point1":mode=="stale"?"point0/m0_j0":mode=="null"?null:"point0"));
    if(mode=="scope")Try();else{using var scope=f.Geometry.Scope();Try();}
    Need(f.ResourceStages.Count==0,"no policy callback for a rejected boundary");
   }
  });
  Test("coordinator resource check enforces count and managed-heap ceilings and fails closed on policy refusal reentry or poison",()=>
  {
   foreach(string mode in new[]{"count","heap","throw","reentry","poison"})
   {
    using var f=new SourceCoordinatorFixture(resourceChecks:mode=="count"?1:100000000,managedBytes:mode=="heap"?1:1L<<40);f.Freeze();f.Bind("point0");
    using var scope=f.Geometry.Scope();
    if(mode=="count")f.Resources("point0");
    if(mode=="throw")f.OnResourceAdmission=(_,_)=>throw new InvalidOperationException("manufactured resource policy refusal");
    if(mode=="reentry")f.OnResourceAdmission=(_,_)=>{try{f.Resources("point0");}catch{}};
    if(mode=="poison")f.OnResourceAdmission=(_,_)=>Call(scope,"Poison");
    f.Reject(()=>f.Resources("point0"));
   }
  });
 }
 static readonly string EmptyParameterHash=Convert.ToHexString(SHA256.HashData(Array.Empty<byte>())).ToLowerInvariant();
 static string ParameterFinal(IReadOnlyList<(string Op,string Json)> operations)
 {
  using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
  foreach(var (op,json) in operations)hash.AppendData(Encoding.ASCII.GetBytes(op+"\n"+json+"\n"));
  return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
 }
}
