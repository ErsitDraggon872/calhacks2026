// Run in Play mode: unity command script eval_file --file tools/verify_juice.cs
// Results: Temp/juice-results.txt. Wins the run for real (B walks into the exit) and measures the confetti from the
// game camera, then checks that F5 in the middle of effects leaves nothing behind. No AI or drawing server needed.
System.Collections.IEnumerator VerifyJuice() {
var run=CalHacks.RunManager.Instance; var player=run.Player;
var juice=run.GetComponent<CalHacks.Juice>(); var effects=juice.transform.Find("Juice Effects");
var cam=UnityEngine.Camera.main;
var results=new System.Collections.Generic.List<string>();
run.ResetRun();
yield return new UnityEngine.WaitForSeconds(.3f);
// Arrive on the finish ledge first so the camera has settled on B, as it has after the rocket ride.
player.Teleport(new UnityEngine.Vector3(46.5f,8.6f,.5f),UnityEngine.Quaternion.LookRotation(UnityEngine.Vector3.right));
yield return new UnityEngine.WaitForSeconds(1.5f);
var before=effects.childCount;
player.Teleport(new UnityEngine.Vector3(49f,8.6f,.5f),UnityEngine.Quaternion.LookRotation(UnityEngine.Vector3.right));
UnityEngine.ParticleSystem confetti=null;
for(var t=0f;t<1f&&confetti==null;t+=UnityEngine.Time.unscaledDeltaTime){
 yield return null;
 if(effects.childCount>before) confetti=effects.GetChild(effects.childCount-1).GetComponent<UnityEngine.ParticleSystem>();
}
results.Add("win fires confetti="+(confetti!=null&&run.State.Finished));
if(confetti!=null){
 var burstAt=UnityEngine.Time.unscaledTime;
 // Height on screen of one metre at distance d, as a fraction of the view's height.
 float perMetre(float d)=>1f/(2f*d*Mathf.Tan(cam.fieldOfView*.5f*Mathf.Deg2Rad));
 (float median,float inView,int count) Measure(){
  if(confetti==null) return (0f,0f,0);
  var parts=new UnityEngine.ParticleSystem.Particle[confetti.particleCount];
  var n=confetti.GetParticles(parts);
  var sizes=new System.Collections.Generic.List<float>(); var seen=0;
  for(var k=0;k<n;k++){
   var vp=cam.WorldToViewportPoint(parts[k].position);
   // On screen, and not behind level geometry you can see (invisible edge walls don't hide anything).
   var toPiece=parts[k].position-cam.transform.position;
   var hidden=UnityEngine.Physics.RaycastAll(cam.transform.position,toPiece.normalized,toPiece.magnitude-.05f,UnityEngine.Physics.AllLayers,UnityEngine.QueryTriggerInteraction.Ignore)
    .Any(h=>h.collider.TryGetComponent<UnityEngine.Renderer>(out var r)&&r.enabled);
   if(vp.z>0f&&vp.x>0f&&vp.x<1f&&vp.y>0f&&vp.y<1f&&!hidden) seen++;
   sizes.Add(parts[k].GetCurrentSize3D(confetti).x*perMetre(vp.z));
  }
  sizes.Sort();
  return (sizes.Count>0?sizes[sizes.Count/2]:0f,n>0?seen/(float)n:0f,n);
 }
 while(UnityEngine.Time.unscaledTime-burstAt<.5f) yield return null;
 var early=Measure();
 // On a projector a piece must read as a scrap of paper, not a speck: at least 2.5% of the screen's height.
 results.Add("confetti pieces big enough="+(early.median>=.025f)+" (median "+(early.median*100f).ToString("0.0")+"% of screen height, "+early.count+" pieces)");
 while(UnityEngine.Time.unscaledTime-burstAt<1f) yield return null;
 var late=Measure();
 results.Add("confetti stays in view="+(late.inView>=.75f)+" ("+(late.inView*100f).ToString("0")+"% visible at 1 s)");
 results.Add("confetti still big at 1 s="+(late.median>=.02f)+" (median "+(late.median*100f).ToString("0.0")+"%)");
}
// F5 in the middle of the win: no effect objects and no sound left.
run.ResetRun();
yield return null;
yield return null;
var playing=juice.GetComponents<UnityEngine.AudioSource>().Count(s=>s.isPlaying);
results.Add("F5 clears effects="+(effects.childCount==0&&playing==0)+" ("+effects.childCount+" objects, "+playing+" sounds)");
System.IO.File.WriteAllText("Temp/juice-results.txt",string.Join("; ",results));
}
System.IO.File.WriteAllText("Temp/juice-results.txt","running");
CalHacks.RunManager.Instance.StartCoroutine(VerifyJuice()); return "juice verification started";
