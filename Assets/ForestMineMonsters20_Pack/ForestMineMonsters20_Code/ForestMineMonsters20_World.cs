using System;
using System.Collections.Generic;
using UnityEngine;
namespace Knock.ForestMineMonsters20 {
[Serializable] public sealed class ForestMineMonsters20_Clip {public string name;public Sprite[] frames;public float[] durations;public bool loop;public float Length {get{float n=0;foreach(float d in durations)n+=d;return n;}}}
[Serializable] public sealed class ForestMineMonsters20_Species {public string id;public string displayName;public int zone;public float size=1;public ForestMineMonsters20_Clip[] clips;}
public sealed class ForestMineMonsters20_World : MonoBehaviour {
 public bool gallery;public Sprite background;public ForestMineMonsters20_Species[] species;
 public bool paused;public float playbackSpeed=1;public bool labels=true,encounters=true;
 public int[] visits=new int[5];public int hits,deaths,respawns;
 sealed class Actor {public int index,state,hp=3;public Vector2 p,goal;public float clock,wait,cooldown,deadWait;public bool struck;public Actor enemy;public SpriteRenderer renderer;}
 readonly List<Actor> actors=new List<Actor>();System.Random rng=new System.Random(731);int selected,chosen;int inspectFrame;float inspectClock;bool inspectPlay=true;GUIStyle text,title;
 float Rand(float a,float b){return a+(float)rng.NextDouble()*(b-a);}
 Vector2 Point(int zone){float lo=zone==1?-13:zone==0?-4:5;return new Vector2(Rand(lo,lo+7),Rand(-5.5f,1.1f));}
 void Start(){
  if(species==null||species.Length==0){Debug.LogError("ForestMineMonsters20: catalog is missing");enabled=false;return;}
  Camera c=Camera.main;if(c!=null){c.orthographic=true;c.orthographicSize=9;c.transform.position=new Vector3(0,0,-10);c.backgroundColor=new Color(.04f,.07f,.10f);}
  if(!gallery&&background!=null){var b=new GameObject("ForestMineMonsters20_Habitat_Backdrop").AddComponent<SpriteRenderer>();b.sprite=background;b.sortingOrder=-10000;float scale=32/background.bounds.size.x;b.transform.localScale=Vector3.one*scale;}
  for(int i=0;i<species.Length;i++){var a=new Actor{index=i,p=Point(species[i].zone),wait=Rand(.4f,2.5f)};a.goal=a.p;var g=new GameObject("ForestMineMonsters20_"+species[i].id);a.renderer=g.AddComponent<SpriteRenderer>();g.transform.localScale=Vector3.one*species[i].size;actors.Add(a);Set(a,0);}
  if(gallery){foreach(var a in actors)a.renderer.enabled=false;}Render();
 }
 ForestMineMonsters20_Clip Clip(Actor a){return species[a.index].clips[a.state];}
 void Set(Actor a,int state){a.state=state;a.clock=0;a.struck=false;visits[state]++;}
 int Frame(ForestMineMonsters20_Clip c,float time){if(c.frames.Length==0)return 0;if(c.loop)time%=Mathf.Max(.01f,c.Length);for(int i=0;i<c.frames.Length;i++){time-=c.durations[Mathf.Min(i,c.durations.Length-1)];if(time<0)return i;}return c.frames.Length-1;}
 Actor Nearest(Actor a){Actor found=null;float dist=5;foreach(var b in actors){if(b==a||b.state==4||species[b.index].zone!=species[a.index].zone)continue;float n=Vector2.Distance(a.p,b.p);if(n<dist){dist=n;found=b;}}return found;}
 void BeginIdle(Actor a){a.enemy=null;Set(a,0);a.wait=Rand(.6f,2.2f);}
 void Damage(Actor a){if(a.state==4||a.state==3)return;hits++;a.hp--;if(a.hp<=0){Set(a,4);a.deadWait=5;deaths++;}else Set(a,3);a.cooldown=Rand(1.4f,2.3f);}
 public void Simulate(float dt){
  if(gallery){if(inspectPlay){inspectClock+=dt;var c=species[selected].clips[chosen];inspectFrame=Frame(c,inspectClock);if(!c.loop&&inspectClock>=c.Length)inspectPlay=false;}return;}
  foreach(var a in actors){
   a.clock+=dt;a.cooldown=Mathf.Max(0,a.cooldown-dt);
   if(a.state==4){if(a.clock>=Clip(a).Length+a.deadWait){a.hp=3;a.p=Point(species[a.index].zone);a.cooldown=2;BeginIdle(a);respawns++;}continue;}
   if(a.state==3){if(a.clock>=Clip(a).Length)BeginIdle(a);continue;}
   if(a.state==2){var clip=Clip(a);float strike=clip.durations[0]+clip.durations[1];if(!a.struck&&a.clock>=strike){a.struck=true;if(a.enemy!=null&&a.enemy.state!=4&&Vector2.Distance(a.p,a.enemy.p)<2.1f)Damage(a.enemy);}if(a.clock>=clip.Length){a.cooldown=Rand(1.4f,2.5f);BeginIdle(a);}continue;}
   if(a.state==0){a.wait-=dt;if(a.wait<=0){a.enemy=encounters&&a.cooldown<=0?Nearest(a):null;a.goal=a.enemy!=null?a.enemy.p:Point(species[a.index].zone);Set(a,1);}continue;}
   if(a.enemy!=null&&(a.enemy.state==4||!encounters))a.enemy=null;
   if(a.enemy!=null){a.goal=a.enemy.p;if(Vector2.Distance(a.p,a.goal)<1.6f){a.renderer.flipX=a.enemy.p.x<a.p.x;Set(a,2);continue;}}
   Vector2 delta=a.goal-a.p;if(delta.sqrMagnitude<.025f){BeginIdle(a);continue;}
   float speed=.65f+((a.index*7)%5)*.08f;Vector2 next=Vector2.MoveTowards(a.p,a.goal,speed*dt);if(Mathf.Abs(next.x-a.p.x)>.0001f)a.renderer.flipX=next.x<a.p.x;a.p=next;
  }
 }
 void Update(){if(!paused)Simulate(Time.deltaTime*playbackSpeed);Render();}
 void Render(){foreach(var a in actors){if(gallery)continue;var c=Clip(a);a.renderer.sprite=c.frames[Frame(c,a.clock)];a.renderer.transform.position=new Vector3(a.p.x,a.p.y,0);a.renderer.sortingOrder=Mathf.RoundToInt(-a.p.y*100);}}
 public void ResetHabitat(){rng=new System.Random(731);foreach(var a in actors){a.hp=3;a.p=Point(species[a.index].zone);a.cooldown=0;BeginIdle(a);}Render();}
 void DrawSprite(Sprite s,Rect rect,bool flip=false){if(s==null)return;var r=s.rect;GUI.DrawTextureWithTexCoords(rect,s.texture,new Rect(flip?(r.x+r.width)/s.texture.width:r.x/s.texture.width,r.y/s.texture.height,(flip?-1:1)*r.width/s.texture.width,r.height/s.texture.height),true);}
 void SyncInspectClock(){inspectClock=0;for(int i=0;i<inspectFrame;i++)inspectClock+=species[selected].clips[chosen].durations[i];}
 void OnGUI(){if(species==null||species.Length==0)return;if(text==null){text=new GUIStyle(GUI.skin.label){fontSize=14,wordWrap=true};text.normal.textColor=Color.white;title=new GUIStyle(text){fontSize=22,fontStyle=FontStyle.Bold};}
  float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);GUI.matrix=Matrix4x4.Scale(Vector3.one*scale);
  GUI.Box(new Rect(0,0,1280,75),"");GUI.Label(new Rect(18,8,690,30),gallery?"KNOCK / MONSTER INSPECTION SHOWCASE":"KNOCK / FOREST & MINE — AUTONOMOUS HABITAT",title);
  if(GUI.Button(new Rect(780,16,100,34),paused?"Resume":"Pause"))paused=!paused;
  GUI.Label(new Rect(895,10,140,20),"Speed "+playbackSpeed.ToString("0.0")+"x",text);playbackSpeed=GUI.HorizontalSlider(new Rect(895,40,140,20),playbackSpeed,.25f,2);
  if(!gallery){if(GUI.Button(new Rect(1055,16,100,34),"Reset"))ResetHabitat();labels=GUI.Toggle(new Rect(1170,20,100,24),labels,"Names");encounters=GUI.Toggle(new Rect(18,45,170,24),encounters,"Monster encounters");GUI.Label(new Rect(205,45,550,24),"No player | 20 independent creatures | Death -> respawn",text);
   if(labels&&Camera.main!=null)foreach(var a in actors){var p=Camera.main.WorldToScreenPoint(new Vector3(a.p.x,a.p.y+1.45f,0));GUI.Label(new Rect(p.x/scale-65,(Screen.height-p.y)/scale,160,40),species[a.index].displayName+"\n"+Clip(a).name,text);}return;}
  for(int i=0;i<species.Length;i++){Rect r=new Rect(16+i%5*150,90+i/5*150,142,142);GUI.Box(r,"");DrawSprite(species[i].clips[0].frames[0],new Rect(r.x+23,r.y+4,96,96));if(GUI.Button(new Rect(r.x+3,r.y+104,136,34),species[i].displayName)){selected=i;chosen=0;inspectClock=0;inspectFrame=0;inspectPlay=true;}}
  GUI.Box(new Rect(780,90,480,600),"");GUI.Label(new Rect(800,102,440,34),species[selected].displayName,title);var clipNow=species[selected].clips[chosen];DrawSprite(clipNow.frames[Mathf.Clamp(inspectFrame,0,clipNow.frames.Length-1)],new Rect(850,143,320,320));
  for(int i=0;i<5;i++)if(GUI.Button(new Rect(795+i%3*150,475+i/3*40,144,34),species[selected].clips[i].name)){chosen=i;inspectClock=0;inspectFrame=0;inspectPlay=true;}
  if(GUI.Button(new Rect(795,570,140,34),inspectPlay?"Pause action":"Play action")){if(inspectClock>=clipNow.Length)inspectClock=0;inspectPlay=!inspectPlay;}
  if(GUI.Button(new Rect(945,570,140,34),"Previous")){inspectPlay=false;inspectFrame=Mathf.Max(0,inspectFrame-1);SyncInspectClock();}
  if(GUI.Button(new Rect(1095,570,140,34),"Next")){inspectPlay=false;inspectFrame=Mathf.Min(clipNow.frames.Length-1,inspectFrame+1);SyncInspectClock();}
  GUI.Label(new Rect(800,620,440,50),clipNow.name+" | Frame "+(inspectFrame+1)+" / "+clipNow.frames.Length+"\nSide view sprites. Left-facing uses mirroring.",text);
 }
}
}
