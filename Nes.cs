using System;
using System.IO;
using System.Runtime.InteropServices;

// One libretro core instance per process. Run this helper separately for each player.
public static class Nes {
 const string Core="fceumm_libretro";
 [UnmanagedFunctionPointer(CallingConvention.Cdecl)] [return:MarshalAs(UnmanagedType.I1)] delegate bool Env(uint cmd, IntPtr data);
 [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate void Video(IntPtr data,uint w,uint h,UIntPtr pitch);
 [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate void Audio(short l,short r);
 [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate UIntPtr Batch(IntPtr data,UIntPtr frames);
 [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate void Poll();
 [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate short Input(uint port,uint device,uint index,uint id);
 [StructLayout(LayoutKind.Sequential)] struct Game { public IntPtr path,data; public UIntPtr size; public IntPtr meta; }
 [DllImport(Core,CallingConvention=CallingConvention.Cdecl)] static extern void retro_set_environment(Env cb);
 [DllImport(Core,CallingConvention=CallingConvention.Cdecl)] static extern void retro_set_video_refresh(Video cb);
 [DllImport(Core,CallingConvention=CallingConvention.Cdecl)] static extern void retro_set_audio_sample(Audio cb);
 [DllImport(Core,CallingConvention=CallingConvention.Cdecl)] static extern void retro_set_audio_sample_batch(Batch cb);
 [DllImport(Core,CallingConvention=CallingConvention.Cdecl)] static extern void retro_set_input_poll(Poll cb);
 [DllImport(Core,CallingConvention=CallingConvention.Cdecl)] static extern void retro_set_input_state(Input cb);
 [DllImport(Core,CallingConvention=CallingConvention.Cdecl)] static extern void retro_init();
 [DllImport(Core,CallingConvention=CallingConvention.Cdecl)] static extern void retro_deinit();
 [DllImport(Core,CallingConvention=CallingConvention.Cdecl)] [return:MarshalAs(UnmanagedType.I1)] static extern bool retro_load_game(ref Game game);
 [DllImport(Core,CallingConvention=CallingConvention.Cdecl)] static extern void retro_unload_game();
 [DllImport(Core,CallingConvention=CallingConvention.Cdecl)] static extern void retro_run();
 static int format, buttons; static byte[] frame=new byte[128*120*3];
 static Env env=(cmd,p)=>{if(cmd==10){int f=Marshal.ReadInt32(p);if(f<0||f>2)return false;format=f;return true;} if(cmd==3){Marshal.WriteByte(p,1);return true;}return false;};
 static Video video=Draw; static Audio audio=(l,r)=>{}; static Batch batch=(p,n)=>n; static Poll poll=()=>{}; static Input input=(p,d,i,b)=>(short)(p==0&&d==1&&b<16&&((buttons>> (int)b)&1)!=0?1:0);
 static void Draw(IntPtr p,uint w,uint h,UIntPtr pitch){if(p==IntPtr.Zero||w==0||h==0)return; for(int y=0;y<120;y++)for(int x=0;x<128;x++){int off=(int)(((ulong)y*h/120UL)*pitch.ToUInt64()+((ulong)x*w/128UL)*(format==1?4UL:2UL));int v=format==1?Marshal.ReadInt32(p,off): (ushort)Marshal.ReadInt16(p,off);int j=(y*128+x)*3;if(format==1){frame[j]=(byte)(v>>16);frame[j+1]=(byte)(v>>8);frame[j+2]=(byte)v;}else{frame[j]=(byte)(((v>>(format==2?11:10))&31)*255/31);frame[j+1]=(byte)(((v>>5)&(format==2?63:31))*255/(format==2?63:31));frame[j+2]=(byte)((v&31)*255/31);}}}
 public static void Main(string[] args){if(args.Length!=1)throw new ArgumentException("ROM path required");byte[] rom=File.ReadAllBytes(args[0]);var pin=GCHandle.Alloc(rom,GCHandleType.Pinned);IntPtr path=Marshal.StringToHGlobalAnsi(Path.GetFullPath(args[0]));try{retro_set_environment(env);retro_set_video_refresh(video);retro_set_audio_sample(audio);retro_set_audio_sample_batch(batch);retro_set_input_poll(poll);retro_set_input_state(input);retro_init();var game=new Game{path=path,data=pin.AddrOfPinnedObject(),size=(UIntPtr)rom.Length};if(!retro_load_game(ref game))throw new Exception("ROM rejected");try{var r=new BinaryReader(Console.OpenStandardInput());var output=Console.OpenStandardOutput();while(true){try{buttons=r.ReadUInt16();}catch(EndOfStreamException){break;}for(int i=0;i<4;i++)retro_run();output.Write(frame,0,frame.Length);output.Flush();}}finally{retro_unload_game();retro_deinit();}}finally{pin.Free();Marshal.FreeHGlobal(path);}}
}
