using UnityEngine;
using UnityEngine.Networking;
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
public sealed partial class ShareWare{
 AudioSource audioOut;Texture2D cover,seal;Material aura;GameObject plane;
 string[] songs;int song,requestId;bool paused,loading;
 readonly List<KeyValuePair<float,string>> lines=new List<KeyValuePair<float,string>>();
 Color rose=new Color(1,.46f,.75f);
 void Index(){if(songs!=null)return;var path=Path.Combine(media,"index.txt");songs=File.Exists(path)?Array.ConvertAll(File.ReadAllLines(path),s=>s.Replace("、、u0026"," & ").Replace("u0026","&")):new string[0];}
 void Play(int i){
   Index();if(songs.Length==0)return;
   if(!audioOut){audioOut=gameObject.AddComponent<AudioSource>();audioOut.playOnAwake=false;audioOut.spatialBlend=0;audioOut.ignoreListenerPause=true;}
   audioOut.Stop();paused=false;loading=true;song=(i+songs.Length)%songs.Length;
   StartCoroutine(LoadSong(++requestId,Path.Combine(media,song.ToString())));
 }
 IEnumerator LoadSong(int id,string path){
   using(var req=UnityWebRequestMultimedia.GetAudioClip(new Uri(path+".ogg").AbsoluteUri,AudioType.OGGVORBIS)){
     yield return req.SendWebRequest();
     if(id!=requestId)yield break;
     loading=false;
     if(!string.IsNullOrEmpty(req.error)){Logger.LogWarning(req.error);paused=true;yield break;}
     var clip=DownloadHandlerAudioClip.GetContent(req);
     if(!clip){paused=true;yield break;}
     if(audioOut.clip)Destroy(audioOut.clip);
     audioOut.clip=clip;audioOut.volume=Fx.Volume*.01f;
     if(!cover)cover=new Texture2D(2,2);
     cover.LoadImage(File.ReadAllBytes(path+".jpg"));
     lines.Clear();
     foreach(var line in File.ReadAllLines(path+".lrc")){
       string lyric=Regex.Replace(line,@"\[[^\]]+\]","").Trim();
       if(lyric.Length==0)continue;
       foreach(Match m in Regex.Matches(line,@"\[(\d+):(\d+(?:\.\d+)?)\]"))
        lines.Add(new KeyValuePair<float,string>(int.Parse(m.Groups[1].Value)*60+float.Parse(m.Groups[2].Value,System.Globalization.CultureInfo.InvariantCulture),lyric));
     }
     lines.Sort((a,b)=>a.Key.CompareTo(b.Key));audioOut.Play();Logger.LogInfo("Island track "+song+" cues "+lines.Count);
   }
 }
 void MusicUpdate(){
   if(!Fx.Island||!offline){if(audioOut){requestId++;loading=false;audioOut.Stop();if(audioOut.clip)Destroy(audioOut.clip);Destroy(audioOut);audioOut=null;}return;}
   if(!audioOut){Play(song);return;}
   audioOut.volume=Fx.Volume*.01f;
   if(!loading&&!paused&&!audioOut.isPlaying&&audioOut.clip)Play(song+1);
 }
 void MusicMenu(){
   Index();Options(226,100,"本地音乐","Island|歌词灵动岛","Volume|播放音量|0|100","Rainbow|高速彩虹字体","Pink|粉色粒子光效","Glow|光污染强度|0|100");
   ActionButton(226,370,paused?"继续播放":"暂停播放",()=>{if(!audioOut||loading)return;paused=!paused;if(paused)audioOut.Pause();else audioOut.UnPause();});
   ActionButton(226,423,"下一首",()=>{Fx.Island=true;Play(song+1);});
   if(cover)GUI.DrawTexture(new Rect(226,480,150,150),cover);
   L(574,101,"本地歌单    /    "+songs.Length,14,muted,true);
   for(int i=0;i<songs.Length&&i<11;i++){
     int y=134+i*46;
     Box(568,y,322,42,i==song?new Color(.98f,.39f,.68f,.24f):Tint(.07f),10);
     Short(582,y+9,291,songs[i],14,i==song?rose:white);
     if(Hit(568,y,322,42)){Fx.Island=true;Play(i);}
   }
 }
 void Short(float x,float y,float width,string s,int size,Color color){
   text.fontSize=size;text.fontStyle=FontStyle.Normal;text.normal.textColor=color;text.clipping=TextClipping.Clip;
   GUI.Label(new Rect(x,y,width,size+10),s,text);
 }
 string Clock(float sec)=>((int)sec/60)+":"+((int)sec%60).ToString("00");
 void Island(){
   if(!Fx.Island||!audioOut||!audioOut.clip||!cover)return;
   float t=audioOut.time,len=audioOut.clip.length;
   int i=lines.FindLastIndex(l=>l.Key<=t);
   float x=Screen.width*.5f-222,y=Mathf.Max(6,Screen.height*.12f);
   var area=new Rect(x,y,444,124);
   EnsureGlass();
   if(glass&&Shader.GetGlobalFloat("_BattleHudBlurReady")>.5f)Graphics.DrawTexture(area,mask,new Rect(0,0,1,1),0,0,0,0,new Color(.042f,.068f,.102f,.54f),glass);
   Box(x,y,444,124,new Color(.06f,.025f,.075f,.46f),15);
   GUI.DrawTexture(new Rect(x+14,y+12,56,56),cover);
   Short(x+84,y+9,337,songs[song],16,white);L(x+84,y+33,Clock(t)+" / "+Clock(len),12,muted);
   Box(x+85,y+60,336,3,Tint(.24f),1);Box(x+85,y+60,336*t/Mathf.Max(1,len),3,rose,1);
   if(i>=0)Short(x+16,y+71,412,lines[i].Value,16,white);
   if(i+1<lines.Count)Short(x+16,y+95,412,lines[i+1].Value,13,rose);
 }
 void AuraUpdate(){
   var p=localPlayer;
   if(!offline||open||!Fx.Ring||!b[6]||liveRadius<=0||p==null||!p.hasFpos||p.IsDead()){LightsOff();if(plane)plane.SetActive(false);return;}
   if(!plane){
     var shader=Shader.Find("Legacy Shaders/Particles/Additive")??Shader.Find("Particles/Additive")??Shader.Find("Sprites/Default");
     if(!shader)return;
     var ringFile=Path.Combine(media,"ring.png");
     if(File.Exists(ringFile)){seal=new Texture2D(2,2);seal.LoadImage(File.ReadAllBytes(ringFile));}else seal=LightMap(true);
     aura=new Material(shader);aura.mainTexture=seal;
     plane=new GameObject("ShareWare.Radius");DontDestroyOnLoad(plane);
     var mesh=new Mesh();mesh.vertices=new[]{new Vector3(-1,0,-1),new Vector3(-1,0,1),new Vector3(1,0,1),new Vector3(1,0,-1)};
     mesh.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};mesh.triangles=new[]{0,1,2,0,2,3};
     mesh.colors=new[]{Color.white,Color.white,Color.white,Color.white};
     plane.AddComponent<MeshFilter>().sharedMesh=mesh;
     var renderer=plane.AddComponent<MeshRenderer>();renderer.sharedMaterial=aura;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
   }
   plane.SetActive(true);Corona();plane.transform.position=SSJJMath.VectorCoordConverter.SsjjToUnity(Pos(p))+Vector3.up*3;
   plane.transform.localScale=Vector3.one*liveRadius;plane.transform.rotation=Quaternion.Euler(0,Time.unscaledTime*35,0);
   Emit();Color c=Fx.Pink?new Color(1,.08f,.51f):blue;c.a=.44f+.35f*Mathf.Clamp01(1-(Time.unscaledTime-pulse)*3);
   aura.SetColor(aura.HasProperty("_TintColor")?"_TintColor":"_Color",c);
 }
 void Effects(){
   Bloom();if(Fx.Pink)OrbLight();Island();
   float t=Time.unscaledTime;
   if(t<noteUntil)L(Screen.width*.5f-70,Screen.height*.7f,note,18,rose,true);
 }
 void DisposeFx(){
   LightsOff();if(filament)Destroy(filament);requestId++;if(audioOut){audioOut.Stop();if(audioOut.clip)Destroy(audioOut.clip);Destroy(audioOut);}
   if(plane){Destroy(plane.GetComponent<MeshFilter>().sharedMesh);Destroy(plane);}
   if(glow)Destroy(glow);if(halo)Destroy(halo);if(neon)Destroy(neon);
   if(seal)Destroy(seal);if(aura)Destroy(aura);if(cover)Destroy(cover);
 }
}



