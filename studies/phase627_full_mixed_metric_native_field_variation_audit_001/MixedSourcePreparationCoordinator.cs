using System.Security.Cryptography;
using System.Text.Json;
using FT=System.Collections.Generic.Dictionary<(int Form,int Blade,int K0,int K1),Scalar>;

internal sealed record MixedContextPlanValidationLimits(long PlanBytes,long TotalSerializedBytes);
internal sealed record MixedLeafValidationLimits(long Fingerprints,long TotalSerializedBytes);
// Cumulative, never reset per context. OperationBytes also sizes one reused buffer.
// Checks is cumulative. ManagedBytes bounds GC.GetTotalMemory(false) at each
// boundary: a managed-heap observation, NOT RSS, native, stack or peak memory.
internal sealed record MixedResourceCheckLimits(long Checks,long ManagedBytes);
internal sealed record MixedParameterValidationLimits(long Operations,long ZeroOperations,long TotalBytes,int OperationBytes);

// Actual catalog/callback connection for a separately owned producer session.
// Declares every IMixedAuditSinkPrerequisites member so signature drift is a
// compile error. That is STRUCTURAL completeness only, not an authorization:
// CheckResources binds context, scope health and a managed-heap ceiling, then
// DELEGATES the operator/matrix/dual/height/scratch/lifetime policy to a
// mandatory reviewed callback that does not exist yet. Parameter validation is
// a block-granular commitment check. Exclusive producer ownership, the full
// resource pack and every process/certificate/review gate remain required.
// No process launcher, scientific entry point or implicit FIRST authorization.
internal sealed class MixedSourcePreparationCoordinator:IMixedAuditSinkPrerequisites,IDisposable
{
 readonly MixedResourceCheckLimits resourceLimits;
 readonly Action<string,MixedProducerAdmission.Report> admitResources;
 long resourceChecks;int ownerThread=-1;
 readonly MixedSourcePreparationClient client;
 readonly MixedContextTemplateCatalog catalog;
 readonly Action<string> admitConstruction;
 readonly MixedContextPlanValidationLimits planLimits;
 readonly Action<string,string> admitPlanValidation;
 readonly MixedLeafValidationLimits leafLimits;
 readonly Action<string,string,int> admitLeafValidation;
 readonly Action<string> admitDiagnosticMenu;
 readonly MixedGeometryWire geometryWriter;
 readonly Action<string,string,int> admitGeometryValidation;
 internal const int ParameterBlock=256;
 readonly MixedParameterValidationLimits parameterLimits;
 readonly Action<string,int> admitParameterSchedule;
 MixedParameterSchedule? parameters;IncrementalHash? parameterHash;byte[]? parameterBuffer;
 int parameterAt,parameterZeros,parameterContexts;long parameterBytes,parameterOperations,parameterZeroOperations,parameterTotalBytes;
 readonly object gate=new();
 bool begun,captureAccepted,templatesCompleted,completed,failed,busy,disposed;
 int admitted,validated,secondAdmissions,bound,next;
 string? pendingValidation,pendingCheckpoint;
 (long Bytes,string Sha256)? expectedPlan;
 bool planValidated;long planSerializedBytes;
 IReadOnlyList<MixedTrace.LeafSpec>? expectedLeaves;
 IReadOnlyDictionary<string,string>? expectedRoles;
 MixedTrace.Limits? expectedTrace;
 bool[]? acceptedLeaves;int acceptedLeafCount;long fingerprints,leafSerializedBytes;
 string? acceptedDiagnostic;int diagnosticMenus;
 int currentGeometry,geometryChecks;string? geometryStage;
 MixedBackground? parentBackground;string? parentContext,parentSha;long parentBytes;
 public MixedSourcePreparationCoordinator(MixedSourcePreparationClient client,MixedContextTemplateCatalog catalog,Action<string> admitConstruction,
  MixedContextPlanValidationLimits planLimits,Action<string,string> admitPlanValidation,
  MixedLeafValidationLimits leafLimits,Action<string,string,int> admitLeafValidation,Action<string> admitDiagnosticMenu,
  MixedGeometryWireLimits geometryLimits,Action<string,string,int> admitGeometryValidation,
  MixedParameterValidationLimits parameterLimits,Action<string,int> admitParameterSchedule,
  MixedResourceCheckLimits resourceLimits,Action<string,MixedProducerAdmission.Report> admitResources)
 {
  this.resourceLimits=resourceLimits??throw new ArgumentNullException(nameof(resourceLimits));
  this.admitResources=admitResources??throw new ArgumentNullException(nameof(admitResources));
  Need(resourceLimits.Checks>0&&resourceLimits.ManagedBytes>0,"explicit positive resource-check ceilings");
  this.parameterLimits=parameterLimits??throw new ArgumentNullException(nameof(parameterLimits));
  this.admitParameterSchedule=admitParameterSchedule??throw new ArgumentNullException(nameof(admitParameterSchedule));
  Need(parameterLimits.Operations>0&&parameterLimits.ZeroOperations>0&&parameterLimits.TotalBytes>0&&parameterLimits.OperationBytes is >=3 and <=16777216,
   "explicit positive bounded parameter ceilings");
  this.client=client??throw new ArgumentNullException(nameof(client));
  this.catalog=catalog??throw new ArgumentNullException(nameof(catalog));
  this.admitConstruction=admitConstruction??throw new ArgumentNullException(nameof(admitConstruction));
  this.planLimits=planLimits??throw new ArgumentNullException(nameof(planLimits));
  this.admitPlanValidation=admitPlanValidation??throw new ArgumentNullException(nameof(admitPlanValidation));
  Need(planLimits.PlanBytes>0&&planLimits.TotalSerializedBytes>0,"explicit positive plan serialization ceilings");
  this.leafLimits=leafLimits??throw new ArgumentNullException(nameof(leafLimits));
  this.admitLeafValidation=admitLeafValidation??throw new ArgumentNullException(nameof(admitLeafValidation));
  Need(leafLimits.Fingerprints>0&&leafLimits.TotalSerializedBytes>0,"explicit positive leaf fingerprint ceilings");
  this.admitDiagnosticMenu=admitDiagnosticMenu??throw new ArgumentNullException(nameof(admitDiagnosticMenu));
  this.admitGeometryValidation=admitGeometryValidation??throw new ArgumentNullException(nameof(admitGeometryValidation));
  geometryWriter=new(geometryLimits,(kind,count)=>
  {
   Need(pendingCheckpoint is not null&&geometryStage is not null&&
    (geometryStage=="germ"?kind=="germ":kind=="background"),"active geometry capture admission");
   Healthy();this.admitGeometryValidation(pendingCheckpoint!,geometryStage!,count);Healthy();
  });
 }
 static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException("A68 source coordinator: "+why);}
 void Healthy()
 {
  Need(!failed&&!disposed&&!client.Failed&&!catalog.Snapshot().Failed,"healthy coordinator client and actual catalog");
  Need(!geometryWriter.Snapshot().Failed,"healthy geometry snapshot owner");
  if(templatesCompleted)Need(client.TemplatesCompleted,"live full-template phase acceptance");
  if(completed)Need(client.Completed,"live terminal client acceptance");
 }
 async Task Guard(Func<Task> action)
 {
  bool entered=false;
  try
  {
   lock(gate){Need(!failed&&!disposed&&!busy&&!completed,"failed reentrant or closed operation");busy=true;entered=true;Healthy();}
   await action().ConfigureAwait(false);
   lock(gate)Healthy();
  }
  catch{lock(gate){failed=true;ClearPlan();ClearParent();}client.Dispose();throw;}
  finally{if(entered)lock(gate)busy=false;}
 }
 // Every synchronous producer callback must arrive on ONE managed thread,
 // fixed by the first of them. This is thread affinity only: it does not stop
 // another thread from mutating the producer's public raw arrays, so it is
 // not by itself exclusive ownership of geometry or tensors.
 void Sync(Action action)=>Guard(()=>
 {
  int thread=Environment.CurrentManagedThreadId;
  lock(gate){if(ownerThread<0)ownerThread=thread;Need(ownerThread==thread,"single producer thread for every synchronous callback");}
  action();return Task.CompletedTask;
 }).GetAwaiter().GetResult();
 void ClearPlan()
 {expectedPlan=null;planValidated=false;expectedLeaves=null;expectedRoles=null;expectedTrace=null;acceptedLeaves=null;acceptedLeafCount=0;acceptedDiagnostic=null;currentGeometry=0;geometryStage=null;ClearParameters();}
 void ClearParameters(){parameters=null;parameterHash?.Dispose();parameterHash=null;parameterAt=0;parameterZeros=0;parameterBytes=0;}
 void ClearParent(){parentBackground=null;parentContext=null;parentSha=null;parentBytes=0;}
 static bool AliasRole(string role)=>role=="baseline/GradientPieces[0]";
 void RequireAllLeaves()=>Need(expectedLeaves is not null&&acceptedLeaves is not null&&acceptedLeafCount==expectedLeaves.Count,
  "every independently bound canonical leaf accepted before checkpoint");
 // Only one digest is retained across Materialize, never the full705 plans.
 // Mandatory admission precedes callback-array projection and serializer/hash
 // allocation. Byte ceilings bound writes, NOT serializer scratch or whole RSS;
 // those remain the reviewed admission owner's responsibility.
 (long Bytes,string Sha256) FingerprintPlan(object wire)
 {
  using var stream=new PlanHashStream(planLimits.PlanBytes,n=>
  {Need(n<=planLimits.TotalSerializedBytes-planSerializedBytes,"cumulative plan serialization ceiling");planSerializedBytes=checked(planSerializedBytes+n);});
  JsonSerializer.Serialize(stream,wire,MixedTrace.JsonOptions);stream.WriteByte(10);
  return(stream.Length,stream.Finish());
 }
 static object PlanWire(string id,string graphPath,string metadataPath,MixedSinkResources resources,
  MixedPointCheckpointPlan? pointCheckpoint,IReadOnlyList<MixedTrace.LeafSpec> leaves,
  IReadOnlyDictionary<string,string> leafRoles,IReadOnlyList<MixedSinkMark> marks,MixedContextPlan callbacks)=>
  new{schema="phase627-bound-context-plan-v1",id,graphPath,metadataPath,resources,pointCheckpoint,leaves,leafRoles,marks,callbacks};
 sealed class PlanHashStream(long ceiling,Action<int> charge):Stream
 {
  readonly IncrementalHash hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);long count;bool finished;
  public override void Write(ReadOnlySpan<byte> bytes)
  {Need(!finished&&bytes.Length<=ceiling-count,"plan serialization prewrite ceiling");charge(bytes.Length);hash.AppendData(bytes);count+=bytes.Length;}
  public string Finish(){Need(!finished,"one plan hash completion");finished=true;return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();}
  public override void Write(byte[] bytes,int offset,int length)=>Write(bytes.AsSpan(offset,length));
  public override bool CanRead=>false;public override bool CanSeek=>false;public override bool CanWrite=>true;public override long Length=>count;
  public override long Position{get=>count;set=>throw new NotSupportedException();}public override void Flush(){}
  public override int Read(byte[] b,int o,int c)=>throw new NotSupportedException();public override long Seek(long o,SeekOrigin s)=>throw new NotSupportedException();public override void SetLength(long l)=>throw new NotSupportedException();
  protected override void Dispose(bool disposing){if(disposing)hash.Dispose();base.Dispose(disposing);}
 }
 void FirstPass(int factories,int frozen)
 {
  var state=catalog.Snapshot();
  Need(!state.Failed&&!state.Frozen&&state.FactoryCalls==factories&&state.FrozenContexts==frozen&&state.BoundContexts==0,
   "actual unbound first-pass catalog state");
 }
 void Frozen(int constructions,int bindings)
 {
  var state=catalog.Snapshot();
  Need(!state.Failed&&state.Frozen&&state.FrozenContexts==705&&state.FactoryCalls==705+constructions&&state.BoundContexts==bindings,
   "actual frozen construction and binding counts");
 }
 (string Kind,string Context) Event()
 {
  Need(next is >=0 and <707,"fixed707 checkpoint sequence");
  if(next>=704)return("diagnostic","diagnostic/"+new[]{"grade10","acceleration","secondJets"}[next-704]);
  int point=next/352,offset=next%352;string id="point"+point;
  return offset==0?("background",id):offset==351?("final",id):("germ",id+"/m"+((offset-1)/35)+"_j"+((offset-1)%35));
 }
 public Task BeginAsync()=>Guard(async()=>
 {
  Need(!begun&&!captureAccepted&&admitted==0&&validated==0,"one initial producer handshake");FirstPass(0,0);
  await client.BeginAsync().ConfigureAwait(false);FirstPass(0,0);begun=true;
 });
 public void ValidateCaptureDeclaration(MixedCaptureDeclaration declaration)=>Sync(()=>
 {
  Need(begun&&!captureAccepted&&admitted==0&&validated==0,"actual sink capture immediately after handshake");FirstPass(0,0);
  client.RequireCaptureDeclaration(declaration);captureAccepted=true;
 });
 public void CheckTemplateConstructionResources(string context)=>Sync(()=>
 {
  Need(begun&&captureAccepted,"capture acceptance before construction");
  if(!templatesCompleted)
  {
   Need(pendingValidation is null&&admitted==validated&&validated<705&&context==catalog.ContextIds[validated],"one ordered first-pass admission");
   FirstPass(validated,validated);admitConstruction(context);Healthy();FirstPass(validated,validated);
   pendingValidation=context;admitted++;
  }
  else
  {
   var expected=Event();
   Need(pendingCheckpoint is null&&expected.Kind!="final"&&bound<705&&secondAdmissions==bound&&
    context==catalog.ContextIds[bound]&&context==expected.Context,"one source construction after previous evidence acceptance");
   Need(expected.Kind=="diagnostic"?acceptedDiagnostic==context:acceptedDiagnostic is null,"complete independent diagnostic menu before factory admission");
   Frozen(bound,bound);admitConstruction(context);Healthy();Frozen(bound,bound);secondAdmissions++;
  }
 });
 public void ValidateContextTemplate(MixedSinkContextTemplate template)=>Sync(()=>
 {
  Need(begun&&captureAccepted&&!templatesCompleted&&pendingValidation is not null&&template is not null&&
   template.Id==pendingValidation&&admitted==validated+1,"exact pending full-template validation");
  FirstPass(admitted,validated);catalog.RequireCurrentValidation(template!);
  client.ValidateAsync(template!).GetAwaiter().GetResult();Healthy();FirstPass(admitted,validated);catalog.RequireCurrentValidation(template!);
  pendingValidation=null;validated++;
 });
 public void CompleteTemplateValidation()=>Sync(()=>
 {
  Need(begun&&captureAccepted&&!templatesCompleted&&pendingValidation is null&&admitted==705&&validated==705,"complete producer's actual705 prepass");
  Frozen(0,0);client.CompleteTemplateValidationAsync().GetAwaiter().GetResult();Healthy();Frozen(0,0);
  Need(client.TemplatesCompleted,"template-phase acknowledgement without transport EOF");templatesCompleted=true;
 });
 public void ValidateDiagnosticMenu(string diagnostic,DiagnosticMenu menu)=>Sync(()=>
 {
  var expected=Event();
  Need(templatesCompleted&&pendingCheckpoint is null&&acceptedDiagnostic is null&&expected.Kind=="diagnostic"&&
   secondAdmissions==bound&&diagnosticMenus==next-704&&diagnostic is not null&&expected.Context=="diagnostic/"+diagnostic&&
   menu is not null&&menu.Id==diagnostic,"one next full diagnostic menu before materialization admission");
  Frozen(bound,bound);admitDiagnosticMenu(expected.Context);Healthy();Frozen(bound,bound);
  client.ValidateDiagnosticMenuAsync(diagnostic!,menu!).GetAwaiter().GetResult();Healthy();Frozen(bound,bound);
  acceptedDiagnostic=expected.Context;diagnosticMenus++;
 });
 public IReadOnlyList<MixedTrace.LeafSpec> BindContextLeaves(MixedSinkContextTemplate template)
 {
  IReadOnlyList<MixedTrace.LeafSpec>? leaves=null;
  Sync(()=>
  {
   var expected=Event();
   Need(templatesCompleted&&pendingCheckpoint is null&&expected.Kind!="final"&&template is not null&&
    template.Id==expected.Context&&bound<705&&template.Id==catalog.ContextIds[bound]&&secondAdmissions==bound+1,
    "exact next admitted materialization before source binding");
   Need(expected.Kind=="diagnostic"?acceptedDiagnostic==expected.Context:acceptedDiagnostic is null,"accepted full diagnostic menu before source binding");
   Frozen(secondAdmissions,bound);catalog.RequireCurrentMaterialization(template!);
   leaves=client.PrepareAsync(template!).GetAwaiter().GetResult();Healthy();Frozen(secondAdmissions,bound);catalog.RequireCurrentMaterialization(template!);
   Need(expectedPlan is null&&!planValidated&&parameters is null&&parameterHash is null,"no previous plan binding retained");
   // Independent schedule accepted BEFORE any operation of this context can
   // be recorded. Cumulative ceilings are reserved prospectively and in full.
   var schedule=client.TakeParameterSchedule(template!.Id);Healthy();
   Need(schedule.BlockNodes==ParameterBlock&&schedule.Checkpoints.Count==schedule.Count/ParameterBlock&&
    schedule.Count<=parameterLimits.Operations-parameterOperations&&schedule.Zeros<=parameterLimits.ZeroOperations-parameterZeroOperations&&
    schedule.Bytes<=parameterLimits.TotalBytes-parameterTotalBytes&&schedule.Count<=template.Resources.Trace.Nodes&&
    schedule.Zeros<=template.Resources.Trace.Nodes-schedule.Count,"prospective cumulative parameter schedule ceilings within declared trace nodes");
   admitParameterSchedule(template.Id,schedule.Count);Healthy();Frozen(secondAdmissions,bound);catalog.RequireCurrentMaterialization(template);
   parameterOperations+=schedule.Count;parameterZeroOperations+=schedule.Zeros;parameterTotalBytes+=schedule.Bytes;
   admitPlanValidation(template!.Id,"expected-plan");Healthy();Frozen(secondAdmissions,bound);catalog.RequireCurrentMaterialization(template);
   // Template identity is catalog-owned; all four leaf fields come from the
   // client's exact authenticated ACK, never from a caller-submitted plan.
   expectedPlan=FingerprintPlan(PlanWire(template.Id,template.GraphPath,template.MetadataPath,template.Resources,
    template.PointCheckpoint,leaves,template.LeafRoles,template.Marks,template.Callbacks));
   admitLeafValidation(template.Id,"bindings",leaves.Count);Healthy();Frozen(secondAdmissions,bound);catalog.RequireCurrentMaterialization(template);
   // Retain only this context's independently bound leaf authority, never FT
   // values or the full template. Source's sole alias is not a second import.
   foreach(var leaf in leaves)
   {
    int roles=0;foreach(var role in template.LeafRoles)if(!AliasRole(role.Key)&&role.Value==leaf.Id)roles++;
    Need(roles==1,"exactly one canonical import role per source-bound leaf");
   }
   expectedLeaves=leaves;expectedRoles=template.LeafRoles;expectedTrace=template.Resources.Trace;
   acceptedLeaves=new bool[leaves.Count];acceptedLeafCount=0;
   parameters=schedule;parameterHash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);parameterAt=0;parameterZeros=0;parameterBytes=0;
   pendingCheckpoint=template!.Id;bound++;acceptedDiagnostic=null;
  });
  return leaves!;
 }
 public void ValidateContextPlan(MixedSinkContextPlan plan)=>Sync(()=>
 {
  Need(templatesCompleted&&pendingCheckpoint is not null&&expectedPlan is not null&&!planValidated&&
   plan is not null&&plan.Id==pendingCheckpoint,"one exact pending materialized plan");
  // BoundContexts increments only AFTER the catalog's actual Bind completes.
  Frozen(bound,bound);catalog.RequireLatestBoundPlan(plan!);
  admitPlanValidation(plan!.Id,"actual-plan");Healthy();Frozen(bound,bound);catalog.RequireLatestBoundPlan(plan);
  var actual=FingerprintPlan(PlanWire(plan.Id,plan.GraphPath,plan.MetadataPath,plan.Resources,
   plan.PointCheckpoint,plan.Leaves,plan.LeafRoles,plan.Marks,plan.Callbacks));
  Need(actual==expectedPlan!.Value,"all materialized plan fields match accepted template and source ACK");expectedPlan=null;planValidated=true;
 });
 public void ValidateLeaf(string context,string role,MixedTrace.LeafSpec declared,FT actual)=>Sync(()=>
 {
  // Genuine scope admission in BOTH builds; the callback does not replace it.
  var admission=MixedProducerAdmission.Current;
  try
  {
   Need(templatesCompleted&&planValidated&&pendingCheckpoint==context&&context is not null&&
    expectedLeaves is not null&&expectedRoles is not null&&expectedTrace is not null&&acceptedLeaves is not null,
    "active independently bound plan before leaf validation");
   Frozen(bound,bound);
   Need(role is not null&&!AliasRole(role)&&expectedRoles!.TryGetValue(role,out _),"canonical declared leaf role, not an alias");
   string id=expectedRoles![role!];int index=-1;
   for(int i=0;i<expectedLeaves!.Count;i++)if(expectedLeaves[i].Id==id){index=i;break;}
   Need(index>=0&&!acceptedLeaves![index]&&declared is not null&&declared==expectedLeaves[index]&&actual is not null,
    "unconsumed exact source-bound leaf declaration and actual tensor");
   Need(fingerprints<leafLimits.Fingerprints,"prospective cumulative fingerprint count");fingerprints++;
   admitLeafValidation(context!,"fingerprint",actual!.Count);Healthy();admission.EnsureActive();Frozen(bound,bound);
   var digest=MixedTrace.FingerprintAdmitted(actual,expectedLeaves[index].Degree,expectedTrace!,n=>
   {
    Healthy();admission.EnsureActive();Need(n<=leafLimits.TotalSerializedBytes-leafSerializedBytes,"cumulative leaf serialization ceiling");
    leafSerializedBytes=checked(leafSerializedBytes+n);
   });
   Healthy();admission.EnsureActive();Frozen(bound,bound);
   Need(digest.Sha256==expectedLeaves[index].Sha256,"actual full tensor matches independent source leaf SHA");
   acceptedLeaves![index]=true;acceptedLeafCount++;
  }
  catch{admission.Poison();throw;}
 });
 // Called by the recorder for EVERY explicit Record, before the node exists.
 // Each operation extends one running SHA-256 over "op LF rawJson LF"; every
 // 256th must equal the independent prefix digest. A wrong parameter therefore
 // fails at its block boundary or at the checkpoint, not necessarily at once.
 // Explicit zeros have no content and only consume an independent ceiling.
 // Names/parameter text ONLY: operands, degrees and results are bound by the
 // mandatory late graph replay, which this does not replace.
 public void ValidateParameter(string context,string operation,JsonElement parameter)=>Sync(()=>
 {
  MixedProducerAdmission.Scope? scope=null;
  try
  {
   scope=MixedProducerAdmission.Current;
   Need(templatesCompleted&&planValidated&&pendingCheckpoint is not null&&context==pendingCheckpoint&&parameters is not null&&parameterHash is not null,
    "active independently bound plan and parameter schedule");
   Need(operation is {Length:>=1 and <=32}&&operation!="leaf"&&parameter.ValueKind==JsonValueKind.Object,"closed recorded operation and object parameters");
   foreach(char c in operation!)Need(c is >= 'A' and <= 'Z' or >= 'a' and <= 'z',"ASCII operation name");
   if(operation=="zero")
   {
    using var none=parameter.EnumerateObject();Need(!none.MoveNext()&&parameterZeros<parameters!.Zeros,"parameterless zero within independent ceiling");
    parameterZeros++;return;
   }
   Need(parameterAt<parameters!.Count,"no recorded operation beyond the independent schedule");
   string raw=parameter.GetRawText();int length=checked(operation.Length+raw.Length+2);
   Need(length<=parameterLimits.OperationBytes&&length<=parameters.Bytes-parameterBytes,"prospective per-operation and schedule byte ceilings");
   var buffer=parameterBuffer??=new byte[parameterLimits.OperationBytes];int at=0;
   foreach(char c in operation)buffer[at++]=(byte)c;buffer[at++]=10;
   foreach(char c in raw){Need(c is >= ' ' and <= '~',"printable ASCII canonical parameters");buffer[at++]=(byte)c;}
   buffer[at++]=10;parameterHash!.AppendData(buffer,0,at);parameterBytes+=at;parameterAt++;
   if(parameterAt%ParameterBlock==0)
   {
    Span<byte> digest=stackalloc byte[32];Need(parameterHash.GetCurrentHash(digest)==32,"prefix digest");
    Need(Convert.ToHexString(digest).ToLowerInvariant()==parameters.Checkpoints[parameterAt/ParameterBlock-1],
     "recorded operation parameters match independent schedule prefix");
    scope.EnsureActive();Frozen(bound,bound);
   }
  }
  catch{scope?.Poison();throw;}
 });
 // Sink boundary/prewrite callback for its ACTIVE context. Read against the
 // sink: every write and boundary happens either while the context is still
 // pending (germ/diagnostic files and the point checkpoint are written BEFORE
 // their independent validation) or while the sealed point stays active
 // around its children up to its own final metadata write. Nothing else is
 // accepted; an already validated child or a later point is refused.
 // The live producer scope must be healthy; its logical counters are handed
 // to the mandatory owner callback, which holds the actual resource policy.
 public void CheckResources(string context)=>Sync(()=>
 {
  MixedProducerAdmission.Scope? scope=null;
  try
  {
   scope=MixedProducerAdmission.Current;
   Need(templatesCompleted&&!completed&&context is not null&&next<=707,"resource checks only during source traversal");
   bool openPoint=next<704&&next%352>=1&&context=="point"+(next/352);
   Need(context==pendingCheckpoint||openPoint,"pending or open-point sink context");
   Need(resourceChecks<resourceLimits.Checks,"prospective cumulative resource-check ceiling");resourceChecks++;
   var report=scope.Snapshot();Need(!report.Poisoned,"unpoisoned producer admission");
   Need(GC.GetTotalMemory(false)<=resourceLimits.ManagedBytes,"managed heap within explicit ceiling");
   admitResources(context!,report);Healthy();scope.EnsureActive();
   Need(!scope.Snapshot().Poisoned,"producer admission still healthy after resource policy");
  }
  catch{scope?.Poison();throw;}
 });
 void RequireAllParameters()
 {
  Need(parameters is not null&&parameterHash is not null&&parameterAt==parameters.Count&&parameterBytes==parameters.Bytes&&parameterZeros<=parameters.Zeros,
   "complete independent parameter schedule consumed before checkpoint");
  Span<byte> digest=stackalloc byte[32];Need(parameterHash!.GetCurrentHash(digest)==32,"final parameter digest");
  Need(Convert.ToHexString(digest).ToLowerInvariant()==parameters!.Sha256,"all recorded operation parameters match independent schedule");
 }
 int GeometryCount()
 {
  var expected=Event();
  return expected.Kind switch
  {
   "background" or "germ"=>1,
   "diagnostic"=>expected.Context switch{"diagnostic/grade10"=>5,"diagnostic/acceleration"=>2,"diagnostic/secondJets"=>0,_=>throw new InvalidOperationException("A68 unknown diagnostic geometry")},
   _=>throw new InvalidOperationException("A68 no geometry at point final")
  };
 }
 void RequireAllGeometry()=>Need(currentGeometry==GeometryCount(),"complete live geometry census before checkpoint");
 (string Kind,string Context) GeometryContext(string context)
 {
  var expected=Event();
  Need(templatesCompleted&&planValidated&&pendingCheckpoint is not null&&context==pendingCheckpoint&&context==expected.Context&&
   currentGeometry<GeometryCount()&&geometryChecks<709,"active independently bound plan and unconsumed geometry slot");
  Frozen(bound,bound);return expected;
 }
 void GeometryHealthy(MixedProducerAdmission.Scope scope)
 {Healthy();scope.EnsureActive();Frozen(bound,bound);}
 MixedGeometryWireValue CaptureBackground(MixedBackground background,string stage)
 {geometryStage=stage;try{return geometryWriter.Background(background);}finally{geometryStage=null;}}
 MixedGeometryWireValue CaptureGerm(MixedMetricGerm germ)
 {geometryStage="germ";try{return geometryWriter.Germ(germ);}finally{geometryStage=null;}}
 // These methods validate immediate geometry WITHOUT consuming the later
 // checkpoint source comparison. Diagnostics emit background before future
 // germ leaves exist, so complete leaf census belongs only at checkpoint.
 public void ValidateBackground(string context,string name,MixedBackground background)=>Sync(()=>
 {
  MixedProducerAdmission.Scope? scope=null;
  try
  {
   scope=MixedProducerAdmission.Current;var expected=GeometryContext(context);
   int point=expected.Kind=="background"?next/352:expected.Context=="diagnostic/grade10"?0:expected.Context=="diagnostic/acceleration"?1:-1;
   Need(point>=0&&expected.Kind is "background" or "diagnostic"&&currentGeometry==0&&name=="background"&&
    background is not null&&background.Point==point&&parentBackground is null&&parentContext is null,"exact next actual background identity");
   using var value=CaptureBackground(background!,"background");GeometryHealthy(scope);
   Need(background!.Point==point,"stable expected background point after capture admission");
   client.ValidateGeometryAsync(context,"background/geometry",value).GetAwaiter().GetResult();GeometryHealthy(scope);
   Need(background.Point==point,"stable background point after transport");
   parentBackground=background;parentContext=context;parentBytes=value.Bytes;parentSha=value.Sha256;currentGeometry++;geometryChecks++;
  }
  catch{scope?.Poison();throw;}
 });
 public void ValidateGeometry(string context,string name,MixedBackground background,MixedMetricGerm germ)=>Sync(()=>
 {
  MixedProducerAdmission.Scope? scope=null;
  try
  {
   scope=MixedProducerAdmission.Current;var expected=GeometryContext(context);
   int point,basis,jet;string expectedName,expectedParent;
   if(expected.Kind=="germ")
   {int offset=next%352-1;point=next/352;basis=offset/35;jet=offset%35;expectedName="geometry";expectedParent=context[..6];}
   else if(expected.Context=="diagnostic/grade10"&&currentGeometry is >=1 and <=4)
   {point=0;basis=currentGeometry-1;jet=4;expectedName="basis"+basis;expectedParent=context;}
   else if(expected.Context=="diagnostic/acceleration"&&currentGeometry==1)
   {point=1;basis=0;jet=10;expectedName="germ";expectedParent=context;}
   else throw new InvalidOperationException("A68 source coordinator: exact next germ geometry slot");
   void Identity()
   {
    Need(name==expectedName&&background is not null&&ReferenceEquals(background,parentBackground)&&parentContext==expectedParent&&
     parentSha is not null&&parentBytes>0&&background.Point==point&&germ is not null&&germ.MetricBasis==basis&&germ.JetIndex==jet,
     "exact germ identity and accepted parent object");
   }
   Identity();
   using var value=CaptureGerm(germ);GeometryHealthy(scope);Identity();
   // Perform the parent capture LAST: the germ admission callback must not
   // mutate Matrix.Data after a parent-only check and silently evade it.
   // Exclusive producer access is still a separate owner obligation; these
   // sequential snapshots are not an atomic lock over public raw arrays.
   using var parent=CaptureBackground(background,"parent-fingerprint");GeometryHealthy(scope);Identity();
   Need(parent.Bytes==parentBytes&&parent.Sha256==parentSha,"full actual parent unchanged since independent acceptance");
   client.ValidateGeometryAsync(context,expectedName+"/geometry",value).GetAwaiter().GetResult();GeometryHealthy(scope);Identity();
   currentGeometry++;geometryChecks++;
  }
  catch{scope?.Poison();throw;}
 });
 public void ValidatePointBackground(MixedPointBackgroundCheckpoint checkpoint)=>Sync(()=>
 {
  var expected=Event();Need(templatesCompleted&&planValidated&&expected.Kind=="background"&&pendingCheckpoint==expected.Context&&
   checkpoint is not null&&checkpoint.Context==expected.Context,"prepared exact background before child traversal");
  Frozen(bound,bound);RequireAllLeaves();RequireAllGeometry();RequireAllParameters();
  Need(parentBackground is not null&&parentContext==expected.Context,"accepted live point parent before checkpoint");
  client.AcceptBackgroundAsync(checkpoint!).GetAwaiter().GetResult();Healthy();Frozen(bound,bound);
  parameterContexts++;pendingCheckpoint=null;ClearPlan();next++;
 });
 public void ValidateContextEvidence(MixedContextComputationalCheckpoint checkpoint)=>Sync(()=>
 {
  var expected=Event();Need(templatesCompleted&&planValidated&&(expected.Kind is "germ" or "diagnostic")&&pendingCheckpoint==expected.Context&&
   checkpoint is not null&&checkpoint.Context==expected.Context,"prepared exact germ or diagnostic checkpoint");
  Frozen(bound,bound);RequireAllLeaves();RequireAllGeometry();RequireAllParameters();client.AcceptContextAsync(checkpoint!).GetAwaiter().GetResult();Healthy();Frozen(bound,bound);
  parameterContexts++;pendingCheckpoint=null;ClearPlan();if(expected.Kind=="diagnostic")ClearParent();next++;
 });
 public void ValidatePointCompletion(MixedPointCompletionCheckpoint checkpoint)=>Sync(()=>
 {
  var expected=Event();Need(templatesCompleted&&expected.Kind=="final"&&pendingCheckpoint is null&&
   checkpoint is not null&&checkpoint.Context==expected.Context&&parentBackground is not null&&parentContext==expected.Context,
   "point final after all350 accepted children with same accepted parent");
  Frozen(bound,bound);client.CompletePointAsync(checkpoint!).GetAwaiter().GetResult();Healthy();Frozen(bound,bound);ClearParent();next++;
 });
 // Sink ownership is thread-affine. Keep BOTH actual sink checks on the
 // original caller thread while the private client's async I/O is awaited.
 public void Complete(MixedAuditSink sink)=>Sync(()=>
 {
  Need(templatesCompleted&&next==707&&bound==705&&diagnosticMenus==3&&geometryChecks==709&&parameterContexts==705&&parentBackground is null&&
   acceptedDiagnostic is null&&pendingCheckpoint is null&&sink is not null,"all evidence geometry and diagnostic menus before actual sink completion");
  Frozen(705,705);sink!.RequireCompletedCatalog(catalog);
  client.CompleteAsync().GetAwaiter().GetResult();Healthy();Frozen(705,705);sink.RequireCompletedCatalog(catalog);
  Need(client.Completed,"clean final transport completion");completed=true;
 });
 public bool TemplatesCompleted{get{lock(gate)return templatesCompleted&&!failed&&!disposed&&!busy&&client.TemplatesCompleted&&!catalog.Snapshot().Failed;}}
 public bool Completed{get{lock(gate)return completed&&!failed&&!disposed&&!busy&&client.Completed&&!catalog.Snapshot().Failed;}}
 public bool Failed{get{lock(gate)return failed||client.Failed||catalog.Snapshot().Failed;}}
 public void Dispose(){lock(gate){if(disposed)return;if(!completed||busy)failed=true;disposed=true;ClearPlan();ClearParent();}client.Dispose();}
}
