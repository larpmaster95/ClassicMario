using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Collections.Generic;
using MCGalaxy;
using MCGalaxy.Commands;
using MCGalaxy.Network;
using MCGalaxy.Events;
using MCGalaxy.Events.PlayerEvents;

public sealed class ClassicMario : Plugin {
 public override string name { get { return "ClassicMario"; } }
 public override string MCGalaxy_Version { get { return "1.9.5.4"; } }
 internal static readonly Dictionary<Player, Session> Sessions = new Dictionary<Player, Session>();
 public override void Load(bool startup) { Command.Register(new CmdMario()); OnJoiningLevelEvent.Register(Joining, Priority.High); OnPlayerDisconnectEvent.Register(Disconnected, Priority.High); }
 public override void Unload(bool shutdown) { Command.Unregister(Command.Find("Mario")); Session[] all; lock(Sessions){all=new List<Session>(Sessions.Values).ToArray();} foreach(var s in all)s.Stop(); foreach(var s in all)if(s.Thread!=null)s.Thread.Join(2000); OnJoiningLevelEvent.Unregister(Joining); OnPlayerDisconnectEvent.Unregister(Disconnected); }
 static void Joining(Player p, Level map, ref bool canJoin) { if(!map.name.StartsWith("cm_session_",StringComparison.OrdinalIgnoreCase))return; lock(Sessions){Session s; if(!Sessions.TryGetValue(p,out s)||s.Map!=map)canJoin=false;} }
 static void Disconnected(Player p,string reason){lock(Sessions){Session s;if(Sessions.TryGetValue(p,out s)){s.Disconnected=true;s.Stop();}}}
 internal static readonly string[] Keys={"left","right","up","down","a","b","startbutton","select","righta","lefta","rightb","stop"};
 internal static readonly int[] Codes={203,205,200,208,44,45,28,15,46,47,48,19};
 internal static void Hotkeys(Player p,bool enable){if(!p.Supports(CpeExt.TextHotkey))return;for(int i=0;i<Keys.Length;i++)p.Send(Packet.TextHotKey(enable?"Mario "+Keys[i]:"",enable?"/mario "+Keys[i]+"\n":"",Codes[i],0,p.Supports(CpeExt.FullCP437)));}
 internal sealed class Session {
  internal Player P; internal Level Map, Previous; internal volatile bool Disconnected; internal Process Worker; internal volatile bool Running=true; internal int Mask; internal long Until; internal readonly object InputLock=new object(); internal Thread Thread;
  internal Session(Player p) { P=p; Previous=p.level; Map=new Level("cm_session_"+Guid.NewGuid().ToString("N").Substring(0,12),128,124,160); Map.SaveChanges=false; Map.Config.AutoUnload=false; Map.Config.Buildable=false; Map.Config.Deletable=false; Map.Config.MOTD="-hax"; Map.spawnx=64; Map.spawny=59; Map.spawnz=145; Map.rotx=128; Map.roty=0; for(ushort x=0;x<128;x++)for(ushort z=140;z<150;z++)Map.SetTile(x,58,z,Block.Stone); LevelInfo.Add(Map); }
  internal void Stop(){Running=false; try { if(Worker!=null&&!Worker.HasExited)Worker.Kill(); }catch{} }
  static readonly byte[] IDs={21,22,23,24,25,26,27,28,29,30,31,32,33,34,35,36};
  static readonly int[,] RGB={{255,0,0},{255,128,0},{255,255,0},{128,255,0},{0,255,0},{0,255,128},{0,255,255},{0,128,255},{0,0,255},{128,0,255},{128,0,255},{255,0,255},{255,128,192},{32,32,32},{128,128,128},{255,255,255}};
  static byte Color(int r,int g,int b){int best=int.MaxValue;byte id=0;for(int i=0;i<IDs.Length;i++){int x=r-RGB[i,0],y=g-RGB[i,1],z=b-RGB[i,2];int d=x*x+y*y+z*z;if(d<best){best=d;id=IDs[i];}}return id;}
  internal void Run(){try{
   string root=Path.GetFullPath("plugins");string rom=Path.Combine(root,"SuperMarioBros.nes");string exe=Path.Combine(root,"ClassicMario.Nes.exe");
   bool windows = Path.DirectorySeparatorChar == '\\';
   string core = Path.Combine(root, windows ? "fceumm_libretro.dll" : "fceumm_libretro.so");
   if (!File.Exists(exe)) throw new FileNotFoundException("Missing emulator worker: " + exe);
   if (!File.Exists(rom)) throw new FileNotFoundException("Missing ROM: " + rom);
   if (!File.Exists(core) && (windows || !File.Exists(Path.Combine(root, "libfceumm_libretro.so"))))
       throw new FileNotFoundException("Place the native emulator core in plugins: " + core);
   var info = new ProcessStartInfo(windows ? exe : "mono", windows ? "\"" + rom + "\"" : "\"" + exe + "\" \"" + rom + "\"");
   info.WorkingDirectory = root;
   info.UseShellExecute = false;
   info.RedirectStandardInput = true;
   info.RedirectStandardOutput = true;
   info.RedirectStandardError = true;
   info.CreateNoWindow = true;
   string libPath = windows ? "PATH" : "LD_LIBRARY_PATH";
   string existing = info.EnvironmentVariables[libPath];
   info.EnvironmentVariables[libPath] = root + (string.IsNullOrEmpty(existing) ? "" : Path.PathSeparator + existing);
   var errors = new System.Text.StringBuilder();
   Worker=Process.Start(info);
   Worker.ErrorDataReceived += delegate(object sender, DataReceivedEventArgs args) {
       if (args.Data != null) lock(errors) { if (errors.Length < 8192) errors.AppendLine(args.Data); }
   };
   Worker.BeginErrorReadLine();
   if(!Running){Stop();return;} var output=Worker.StandardOutput.BaseStream;var input=Worker.StandardInput.BaseStream;byte[] frame=new byte[46080];byte[] previous=new byte[15360]; bool first=true;
   while(Running && P.level==Map){var clock=Stopwatch.StartNew();int mask; lock(InputLock){mask=DateTime.UtcNow.Ticks<Until?Mask:0;}input.WriteByte((byte)mask);input.WriteByte((byte)(mask>>8));input.Flush();int n=0;while(n<frame.Length){int k=output.Read(frame,n,frame.Length-n);if(k==0) { Worker.WaitForExit(1000); string detail; lock(errors) detail=errors.ToString().Trim(); throw new EndOfStreamException("Emulator stopped. " + (Worker.HasExited ? "Exit code: " + Worker.ExitCode + ". " : "") + detail); }n+=k;}
    var sender=new BufferedBlockSender(P); for(int y=0;y<120&&Running&&P.level==Map;y++)for(int x=0;x<128;x++){int i=y*128+x;byte c=Color(frame[i*3],frame[i*3+1],frame[i*3+2]);if(first||previous[i]!=c){sender.Add(Map.PosToInt((ushort)x,(ushort)(120-y),1),c);previous[i]=c;}}if(Running&&P.level==Map)sender.Flush();first=false;
    int delay=67-(int)clock.ElapsedMilliseconds;if(delay>0)System.Threading.Thread.Sleep(delay);
   }
  }catch(Exception e){if(Running){ Logger.LogError("ClassicMario worker",e); P.Message("&cMario worker: "+e.Message.Replace("\r"," ").Replace("\n"," ")); }}finally{Stop(); try{if(!Disconnected){Hotkeys(P,false);if(P.level==Map)PlayerActions.ChangeMap(P,LevelInfo.FindExact(Previous.name)??Server.mainLevel);} Map.Unload(true,false);}catch(Exception e){Logger.LogError("ClassicMario cleanup",e);} lock(Sessions){Session current;if(Sessions.TryGetValue(P,out current)&&current==this)Sessions.Remove(P);}}}
 }
}
public sealed class CmdMario : Command2 {
 public override string name {get{return "Mario";}} public override string type {get{return "other";}} public override LevelPermission defaultRank {get{return LevelPermission.Guest;}}
 public override void Help(Player p){p.Message("/mario start|stop|left|right|up|down|a|b|startbutton|select|righta|rightb");}
 public override void Use(Player p,string message,CommandData data){if(p==null||p.IsConsole||p.level==null)return;string arg=message.Trim().ToLowerInvariant();lock(ClassicMario.Sessions){ClassicMario.Session s;ClassicMario.Sessions.TryGetValue(p,out s);if(arg=="stop"){if(s!=null)s.Stop();return;}if(arg==""||arg=="start"){if(s!=null){p.Message("Already playing.");return;}if(ClassicMario.Sessions.Count>=4){p.Message("All emulator slots busy.");return;}if(!File.Exists("plugins/SuperMarioBros.nes")||!File.Exists("plugins/ClassicMario.Nes.exe")){p.Message("Missing ROM or emulator worker.");return;}s=new ClassicMario.Session(p);ClassicMario.Sessions.Add(p,s);if(!PlayerActions.ChangeMap(p,s.Map)){ClassicMario.Sessions.Remove(p);s.Map.Unload(true,false);return;}ClassicMario.Hotkeys(p,true);p.Message("Mario: arrows move, Z jump, X run, C right+jump, V left+jump, B right+run, Enter start, Tab select, R exit.");s.Thread=new Thread(s.Run);s.Thread.IsBackground=true;s.Thread.Start();return;}if(s==null){Help(p);return;}int mask=0;switch(arg){case "left":mask=64;break;case "right":mask=128;break;case "up":mask=16;break;case "down":mask=32;break;case "a":mask=256;break;case "b":mask=1;break;case "startbutton":mask=8;break;case "select":mask=4;break;case "righta":mask=384;break;case "rightb":mask=129;break;case "lefta":mask=320;break;default:Help(p);return;}lock(s.InputLock){s.Mask=mask;s.Until=DateTime.UtcNow.AddMilliseconds(220).Ticks;}}}
}
