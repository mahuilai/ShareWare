using UnityEngine;
public sealed partial class ShareWare {
 static Color white=Color.white,muted=new Color(.69f,.72f,.8f),blue=new Color(.61f,.76f,1);
 static Color Tint(float a)=>new Color(.84f,.88f,1,a);
 GUIStyle text;
 Vector2 offset;
 void Box(float x,float y,float w,float h,Color c,float radius=0){
   GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,0,radius);
 }
 void L(float x,float y,string s,int size,Color color,bool bold=false){
   text.fontSize=size;text.normal.textColor=color;text.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
   GUI.Label(new Rect(x,y,300,size+10),s,text);
 }
 bool Hit(float x,float y,float w,float h)=>GUI.Button(new Rect(x,y,w,h),GUIContent.none,GUIStyle.none);
 void Card(int x,int y,string title,int first,int count){
   L(x+6,y,title,13,muted,true);
   y+=32;Box(x,y,322,count*51,Tint(.073f),17);
   for(int i=first;i<first+count;i++,y+=51){
     if(i!=first)Box(x+16,y,290,1,Tint(.065f));
     if(new Rect(x,y,322,51).Contains(Event.current.mousePosition))Box(x+2,y+2,318,47,Tint(.06f),12);
     if(Hit(x,y,322,51))b[i]=!b[i];
     L(x+19,y+13,labels[i],16,b[i]?white:muted);
     Box(x+260,y+14,43,23,b[i]?Tint(.65f):new Color(0,0,0,.7f),12);
     Box(x+(b[i]?282:262),y+16,19,19,b[i]?white:muted,10);
   }
 }
 void ActionButton(int x,int y,string title,System.Action action){
   Box(x,y,322,44,Tint(new Rect(x,y,322,44).Contains(Event.current.mousePosition)?.18f:.09f),12);
   L(x+17,y+9,title,15,white);L(x+290,y+8,"›",19,blue);
   if(Hit(x,y,322,44))action();
 }
 Material glass; Texture2D mask;
 void EnsureGlass(){
     if(!glass&&Shader.GetGlobalFloat("_BattleHudBlurReady")>.5f){
       var shader=Shader.Find("UI/SsjjBattleFrostedGlass");
       if(!shader)foreach(var sh in Resources.FindObjectsOfTypeAll<Shader>())if(sh.name=="UI/SsjjBattleFrostedGlass"){shader=sh;break;}
       if(shader){
         glass=new Material(shader);
         glass.SetColor("_Color",new Color(.042f,.062f,.088f,.68f));
         glass.SetFloat("_BlurStrength",.90f);glass.SetFloat("_SheenStrength",.075f);glass.SetFloat("_Desaturate",.28f);
         mask=new Texture2D(920,740,TextureFormat.RGBA32,false);
         var pixels=new Color32[920*740];
         for(int j=0;j<740;j++)for(int i=0;i<920;i++){
           float dx=Mathf.Max(0,Mathf.Abs(i-459.5f)-428),dy=Mathf.Max(0,Mathf.Abs(j-369.5f)-338);
           pixels[j*920+i]=new Color32(255,255,255,(byte)(255*Mathf.Clamp01(32.5f-Mathf.Sqrt(dx*dx+dy*dy))));
         }
         mask.SetPixels32(pixels);mask.Apply(false,true);
         Logger.LogInfo("Tab glass active "+shader.name);
       }
     }
 }
 void Glass(){
   var tex=Shader.GetGlobalFloat("_BattleHudBlurReady")>.5f?Shader.GetGlobalTexture("_BattleHudBlurTex"):null;
   if(Event.current.type==EventType.Repaint){
     EnsureGlass();
     if(glass&&tex)Graphics.DrawTexture(new Rect(0,0,920,740),mask,new Rect(0,0,1,1),0,0,0,0,new Color(.042f,.068f,.102f,.54f),glass);
     else Box(0,0,920,740,new Color(.042f,.068f,.102f,.97f),32);
   }
   Box(34,1,852,1.5f,new Color(.45f,.83f,1,.85f));   Nav(tex);
   if(page==3){
#if EXTENDED
     Options(226,537,"蹲跳","CrouchAssist|蹲跳辅助","CrouchAssistKey|触发键");
#endif
#if EXTENDED
     Options(568,537,"移动模式","Airglide|手动起跳滑行","GhostStep|幽灵步");
#endif
     Card(226,107,"移动   /   BHOP",0,5);Card(568,107,"激活方式",5,1);
     ActionButton(568,204,waiting?"按下新快捷键，Esc 取消":"快捷键                         "+key,()=>waiting=true);
     L(572,263,b[5]?"按一次启动，再按一次停止":"按住快捷键启动，松开停止",14,muted);
     Card(568,316,"实时反馈",10,3);
     L(234,423,"W A S D     /     八向输入",15,blue,true);
     L(234,459,"空中随方向键调整加速方向。",15,white);
     L(234,491,"开启转向优先后，鼠标控制左右摆动。",14,muted);
   }else if(page==2){
     Card(226,107,"近战   /   BLADE",6,4);
     L(575,107,"拔刀距离    "+range+" u",16,white);
     range=Mathf.Round(GUI.HorizontalSlider(new Rect(575,158,290,24),range,80,350));
     Options(568,193,"索敌模式","Fury|暴力拔刀","Ring|显示攻击范围","Pink|粉色粒子光效","Glow|光污染强度|0|100");
     L(232,416,Fx.Fury?"暴力   /   转向圈内最近目标":"Lite   /   正前方 90° 内出刀",15,rose,true);
     L(232,458,"幻锋使用 E 入鞘、左键拔刀。重刀仅用于其他近战。",14,white);
     L(232,493,"开启自动收刀后会在空闲时入鞘。",14,muted);
     L(232,528,"实际半径取设定距离和当前刀距的较小值。",14,muted);
   }else if(page==7){Card(226,107,"速度   /   SPEED",10,6);Card(568,107,"本轮   /   SESSION",19,3);}
   else if(page!=9)Pages();
   else{
     ActionButton(226,114,"保存当前配置",Save);ActionButton(226,171,"重新载入配置",Load);
     ActionButton(568,114,"重置本轮统计",()=>{record=chain=0;peak=travel=0;started=Time.unscaledTime;System.Array.Clear(history,0,64);});
     ActionButton(568,171,"关闭所有功能",()=>{System.Array.Clear(b,0,b.Length);ResetExtras();});
     L(232,245,"关闭菜单时自动保存到 ShareWare.txt",14,muted);
   }
   
 }
 void OnGUI(){
   if(text==null)text=new GUIStyle(GUIStyle.none){alignment=TextAnchor.MiddleLeft};
   GUI.depth=-11000;
   float x=Screen.width/2f,y=Screen.height/2f;
   if(open){
     var original=GUI.matrix;
     float scale=Mathf.Clamp(Mathf.Min(Screen.width/1030f,Screen.height/860f),.35f,3.5f);
     GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
     x/=scale;y/=scale;
     var ev=Event.current;
     Rect r=new Rect(x-460+offset.x,y-370+offset.y,920,740);
     if(ev.type==EventType.MouseDrag&&new Rect(r.x,r.y,920,78).Contains(ev.mousePosition)){
       offset+=ev.delta;offset.x=Mathf.Clamp(offset.x,-Mathf.Max(0,x-460),Mathf.Max(0,x-460));offset.y=Mathf.Clamp(offset.y,-Mathf.Max(0,y-370),Mathf.Max(0,y-370));
     }
     GUI.BeginGroup(r);Glass();GUI.EndGroup();GUI.matrix=original;
     if(ev.isMouse||ev.isKey)ev.Use();return;
   }
   if(!offline||Event.current.type!=EventType.Repaint)return;
   Effects();
   Color ink=b[23]&&speed>300?blue:white;
   if(b[17])Box(x-2,y-2,4,4,blue,2);
   if(b[22]&&Time.unscaledTime-landed<.16f)Box(x-22,y+25,44,2,blue);
   if(b[11])for(int i=0;i<64;i++){float h=Mathf.Min(history[(i+head)&63]*.06f,55);Box(x-96+i*3,y+146-h,2,h,Tint(.72f));}
   float row=Screen.height*.24f;
   void Stat(string s){Box(24,row,188,28,new Color(0,0,0,.55f),6);if(!Fx.Rainbow)L(34,row+2,s,14,ink,true);else{
     float cursor=34;
     for(int i=0;i<s.Length;i++){string ch=s[i].ToString();L(cursor,row+2,ch,14,Color.HSVToRGB(Mathf.Repeat(Time.unscaledTime*1.35f+i*.052f+row*.001f,1),.59f,1),true);cursor+=text.CalcSize(new GUIContent(ch)).x;}
   }row+=30;}
#if EXTENDED
   if(Vape.Cfg.Config.StateStrip)Stat((held?"BHOP  ":"")+(b[6]?"BLADE  ":"")+"LOCAL");
#endif
   if(b[10])Stat($"速度    {speed:F0} u/s");
   if(b[12])Stat($"峰值    {peak:F0} u/s");
   if(b[13])Stat($"腾空    {(grounded?lastAir:Time.unscaledTime-airTime):F2} s");
   if(b[14])Stat("连跳    "+chain);
   if(b[15])Stat($"增速    {gain:+0;-0;0} u/s");
   if(b[16])Stat((Input.GetKey(KeyCode.W)?"W ":"- ")+(Input.GetKey(KeyCode.A)?"A ":"- ")+(Input.GetKey(KeyCode.S)?"S ":"- ")+(Input.GetKey(KeyCode.D)?"D ":"- ")+(Input.GetKey(KeyCode.Space)?" JUMP":""));
   if(b[18])Stat($"{1/Mathf.Max(frame,.001f):F0} FPS");
   if(b[19])Stat($"计时    {Time.unscaledTime-started:F1} s");
   if(b[20])Stat($"路程    {travel:F0} u");
   if(b[21])Stat("最佳连跳    "+record);
 }
}





