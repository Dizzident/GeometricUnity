#if A68_GUARDED_EXACT_ARITHMETIC
using System.Numerics;
using System.Security.Cryptography;
using System.Text.Json;
using FT=System.Collections.Generic.Dictionary<(int Form,int Blade,int K0,int K1),Scalar>;

// Producer-side loader for the retained phase626 polynomial X=P5(1/907712)
// and its certified off-shell error. UNCALLED by the closed Program. The
// summary is pinned by constant size and SHA-256; the X shard and point
// context are pinned by that summary. Every file is hashed from the exact
// bytes that are parsed. This authenticates retained bytes only: it does not
// re-prove the phase626 certificate, and X is NOT an exact stationary root.
// Path components are not checked for symbolic links here; the frozen driver
// must own its root.
internal sealed record MixedCertifiedInput(int Point,FT X,Rational Epsilon,string ShardSha256,string ContextSha256);
internal static class MixedCertifiedInputLoader
{
 const string Root="studies/phase626_fixed_cubic_full_stationary_residual_certificate_001/output/";
 const string SummaryPath=Root+"fixed_cubic_full_stationary_residual_certificate_summary.json";
 const string SummarySha256="b19b56392ce3cf7880aacecc7bd85ea75fc189d326ee0ca8a5cd87958ad95d09";
 const long SummaryBytes=1543546,ShardCeiling=1097699,ContextCeiling=19274;
 internal const string EpsilonText="187031043155169336808079187600453282921/10404029315299191495351705759193144686118652855489848424722539216896";
 static void Need(bool ok,string why){if(!ok)MixedProducerAdmission.Current.Reject("certified input: "+why);}
 static byte[] ReadPinned(string root,string relative,long bytes,string sha256,long ceiling)
 {
  var admission=MixedProducerAdmission.Current;
  Need(bytes>0&&bytes<=ceiling&&sha256.Length==64,"pinned size within prospective ceiling");
  try
  {
   using var stream=new FileStream(Path.Combine(root,relative),FileMode.Open,FileAccess.Read,FileShare.Read);
   Need(stream.Length==bytes,"pinned size before allocation");admission.ReadBytes(bytes+1);
   var data=new byte[(int)bytes];stream.ReadExactly(data);Need(stream.ReadByte()==-1,"file grew while reading");
   Need(Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant()==sha256,"pinned SHA-256");
   return data;
  }
  catch{admission.Poison();throw;}
 }
 static (long Bytes,string Sha256) Pin(JsonElement list,string path,Func<JsonElement,bool> identity)
 {
  (long,string)? found=null;
  foreach(var row in list.EnumerateArray())
  {
   if(row.GetProperty("path").GetString()!=path)continue;
   Need(found is null&&identity(row),"unique pin with expected identity");
   found=(row.GetProperty("bytes").GetInt64(),row.GetProperty("sha256").GetString()!);
  }
  Need(found is not null,"pin present");return found!.Value;
 }
 static void Keys(JsonElement value,params string[] names)
 {
  Need(value.ValueKind==JsonValueKind.Object,"object");int i=0;
  foreach(var p in value.EnumerateObject()){Need(i<names.Length&&p.Name==names[i],"closed ordered keys");i++;}
  Need(i==names.Length,"complete keys");
 }
 public static MixedCertifiedInput Load(string repoRoot,int point)
 {
  ArgumentNullException.ThrowIfNull(repoRoot);Need(point is 0 or 1,"audit point");
  string shardPath=Root+$"chunks/p{point}_kinetic_X_inputs_g000.json",contextPath=Root+$"point{point}_context.json",collection=$"p{point}_kinetic_X_inputs";
  (long Bytes,string Sha256) shardPin,contextPin;
  using(var summary=JsonDocument.Parse(ReadPinned(repoRoot,SummaryPath,SummaryBytes,SummarySha256,SummaryBytes)))
  {
   var s=summary.RootElement;
   Need(s.GetProperty("phase").GetInt32()==626&&s.GetProperty("auditPassed").GetBoolean()&&s.GetProperty("promotedPhysicalMassClaimCount").GetInt32()==0,"passed phase626 summary");
   var e=s.GetProperty("evidence");
   shardPin=Pin(e.GetProperty("shards"),shardPath,r=>r.GetProperty("collection").GetString()==collection&&r.GetProperty("degree").GetInt32()==1);
   contextPin=Pin(e.GetProperty("contexts"),contextPath,r=>r.GetProperty("point").GetInt32()==point);
  }
  Rational epsilon;
  using(var context=JsonDocument.Parse(ReadPinned(repoRoot,contextPath,contextPin.Bytes,contextPin.Sha256,ContextCeiling)))
  {
   var c=context.RootElement;
   Need(c.GetProperty("schemaVersion").GetInt32()==1&&c.GetProperty("phase").GetInt32()==626&&c.GetProperty("point").GetInt32()==point
    &&c.GetProperty("gamma").GetInt32()==1&&c.GetProperty("kappa").GetInt32()==907712&&c.GetProperty("lambda").GetString()=="1/907712"
    &&c.GetProperty("certificate").GetProperty("certifiedError").GetString()==EpsilonText,"conditional polynomial/certificate identity");
   epsilon=MixedCanonicalRational.Parse(EpsilonText,16384);
  }
  var x=new FT();
  using(var shard=JsonDocument.Parse(ReadPinned(repoRoot,shardPath,shardPin.Bytes,shardPin.Sha256,ShardCeiling)))
  {
   var r=shard.RootElement;var metadata=r.GetProperty("metadata");
   Need(r.GetProperty("schemaVersion").GetInt32()==1&&r.GetProperty("phase").GetInt32()==626
    &&r.GetProperty("encoding").GetString()=="expanded-rational-tensor-chunks-v1"&&r.GetProperty("collection").GetString()==collection
    &&r.GetProperty("degree").GetInt32()==1&&metadata.GetProperty("point").GetInt32()==point&&metadata.GetProperty("field").GetString()=="X","polynomial chunk identity");
   int at=0;foreach(var f in r.GetProperty("forms").EnumerateArray()){Need(at<14&&f.GetInt32()==1<<at,"complete one-form menu");at++;}
   Need(at==14,"fourteen one-forms");
   long previous=-1;
   foreach(var row in r.GetProperty("tensors").GetProperty("input").EnumerateArray())
   {
    Keys(row,"form","blade","k0","k1","real","imaginary");
    int form=row.GetProperty("form").GetInt32(),blade=row.GetProperty("blade").GetInt32();
    Need(form is >=1 and <16384&&BitOperations.PopCount((uint)form)==1&&blade is >=0 and <16384
     &&row.GetProperty("k0").GetInt32()==0&&row.GetProperty("k1").GetInt32()==0,"complete local one-form domain");
    long key=(long)form*16384+blade;Need(key>previous,"strict unique tensor order");previous=key;
    var real=MixedCanonicalRational.Parse(row.GetProperty("real").GetString(),16384);
    var imaginary=MixedCanonicalRational.Parse(row.GetProperty("imaginary").GetString(),16384);
    Need(real!=0||imaginary!=0,"sparse zero omitted");
    int grade=BitOperations.PopCount((uint)blade);bool anti=grade*(grade+1)/2%2==1;
    Need((anti?imaginary:real)==0,"full H-anti real Clifford domain");
    x.Add((form,blade,0,0),new Scalar(real,imaginary));
   }
  }
  Need(x.Count>0,"nonempty polynomial");
  return new(point,x,epsilon,shardPin.Sha256,contextPin.Sha256);
 }
}
#endif
