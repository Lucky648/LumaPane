using System;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Drawing.Imaging;

namespace LumaPane {
 // Source Reader, video only. Native interfaces are released on the decoder thread.
 static class WindowsVideo {
  [DllImport("mfplat.dll")] static extern int MFStartup(int version,int flags);
  [DllImport("mfplat.dll")] static extern int MFShutdown();
  [DllImport("mfplat.dll")] static extern int MFCreateAttributes(out IntPtr a,int count);
  [DllImport("mfplat.dll")] static extern int MFCreateMediaType(out IntPtr mt);
  [DllImport("mfreadwrite.dll",CharSet=CharSet.Unicode,ExactSpelling=true)] static extern int MFCreateSourceReaderFromURL(string path,IntPtr a,out IntPtr reader);
  delegate int Put(IntPtr p,ref Guid key,int v);
  delegate int GuidPut(IntPtr p,ref Guid key,ref Guid val);
  delegate int GetSize(IntPtr p,ref Guid key,out ulong n);
  delegate int Select(IntPtr p,int index,int yes);
  delegate int SetType(IntPtr p,int index,IntPtr r,IntPtr t);
  delegate int GetTypeAt(IntPtr p,int index,out IntPtr t);
  delegate int GetSample(IntPtr p,int stream,int f,out int idx,out int flag,out long stamp,out IntPtr sample);
  delegate int GetBuffer(IntPtr p,out IntPtr buf);
  delegate int Lock(IntPtr p,out IntPtr ptr,out int capacity,out int n);
  delegate int End(IntPtr p);
  static T Fn<T>(IntPtr ptr,int slot) where T:class{
   return Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(ptr),slot*IntPtr.Size),typeof(T)) as T;
  }
  static void Check(int hr){if(hr<0)Marshal.ThrowExceptionForHR(hr);}
  static void Free(IntPtr p){if(p!=IntPtr.Zero)Marshal.Release(p);}
  public static void Play(string path,Func<bool> stopped,Action<Bitmap,int> accept){
   const int video=-4;
   Check(MFStartup(0x20070,0));
   IntPtr attrs=IntPtr.Zero,mt=IntPtr.Zero;
   try{
    Guid convert=new Guid("fb394f3d-ccf1-42ee-bbb3-f9b845d5681d");
    Guid major=new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f"),type=new Guid("73646976-0000-0010-8000-00aa00389b71");
    Guid sub=new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5"),rgb=new Guid("00000016-0000-0010-8000-00aa00389b71");
    Guid size=new Guid("1652c33d-d6b2-4012-b834-72030849a37d");
    Check(MFCreateAttributes(out attrs,1));Check(Fn<Put>(attrs,21)(attrs,ref convert,1));
    Check(MFCreateMediaType(out mt));Check(Fn<GuidPut>(mt,24)(mt,ref major,ref type));Check(Fn<GuidPut>(mt,24)(mt,ref sub,ref rgb));
    while(!stopped()){
     IntPtr reader=IntPtr.Zero,format=IntPtr.Zero;
     try{
      Check(MFCreateSourceReaderFromURL(path,attrs,out reader));
      Check(Fn<Select>(reader,4)(reader,-2,0));Check(Fn<Select>(reader,4)(reader,video,1));
      Check(Fn<SetType>(reader,7)(reader,video,IntPtr.Zero,mt));
      Check(Fn<GetTypeAt>(reader,6)(reader,video,out format));
      ulong dimensions;Check(Fn<GetSize>(format,8)(format,ref size,out dimensions));
      int w=(int)(dimensions>>32),h=(int)dimensions;
      if(w<=0||h<=0||w>8192||h>8192)throw new InvalidOperationException();
      long previous=-1;
      while(!stopped()){
       IntPtr sample=IntPtr.Zero,buf=IntPtr.Zero;
       try{
        int idx,flags;long ts;
        Check(Fn<GetSample>(reader,9)(reader,video,0,out idx,out flags,out ts,out sample));
        if((flags&2)!=0)break;
        if((flags&1)!=0)throw new InvalidOperationException("stream failure");
        if((flags&32)!=0){
         Free(format);format=IntPtr.Zero;Check(Fn<GetTypeAt>(reader,6)(reader,video,out format));
         ulong updated;Check(Fn<GetSize>(format,8)(format,ref size,out updated));
         if(updated!=dimensions)throw new InvalidOperationException("resolution changed");
        }
        if(sample==IntPtr.Zero||(previous>=0&&ts-previous<320000))continue;
        int ms=previous<0?42:(int)Math.Min(200,Math.Max(15,(ts-previous)/10000));previous=ts;
        Check(Fn<GetBuffer>(sample,41)(sample,out buf));
        int length,cap;IntPtr data;
        Check(Fn<Lock>(buf,3)(buf,out data,out cap,out length));
        try{
         if(length<w*h*4)throw new InvalidOperationException();
         using(var view=new Bitmap(w,h,w*4,PixelFormat.Format32bppRgb,data))accept(view,ms);
        }finally{Fn<End>(buf,4)(buf);}
       }finally{Free(buf);Free(sample);}
      }
      if(previous<0&&!stopped())throw new InvalidOperationException();
     }finally{Free(format);Free(reader);}
    }
   }finally{Free(mt);Free(attrs);MFShutdown();}
  }
 }
}
