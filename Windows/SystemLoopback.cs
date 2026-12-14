// Windows shared render endpoint loopback. No virtual sound card or driver.
// https://learn.microsoft.com/windows/win32/coreaudio/loopback-recording
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using DogSC.Windows;

namespace DogSC.Replica {
    sealed class SystemLoopback:IDisposable {
        [ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class DeviceEnumerator {}
        [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IDevices {
            void EnumAudioEndpoints(int flow,uint mask,out IntPtr result);
            void GetDefaultAudioEndpoint(int flow,int role,out IDevice device);
        }
        [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IDevice {
            void Activate(ref Guid id,uint context,IntPtr activation,[MarshalAs(UnmanagedType.IUnknown)]out object value);
        }
        [ComImport,Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioClient {
            void Initialize(int mode,uint flags,long duration,long period,IntPtr format,IntPtr session);
            void GetBufferSize(out uint size);
            void GetStreamLatency(out long latency);
            void GetCurrentPadding(out uint frames);
            void IsFormatSupported(int mode,IntPtr format,out IntPtr closest);
            void GetMixFormat(out IntPtr format);
            void GetDevicePeriod(out long normal,out long minimum);
            void Start();
            void Stop();
            void Reset();
            void SetEventHandle(IntPtr handle);
            void GetService(ref Guid id,[MarshalAs(UnmanagedType.IUnknown)]out object value);
        }
        [ComImport,Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface ICapture {
            void GetBuffer(out IntPtr data,out uint frames,out uint flags,out ulong position,out ulong qpc);
            void ReleaseBuffer(uint frames);
            void GetNextPacketSize(out uint frames);
        }

        readonly ManualResetEvent stop=new ManualResetEvent(false);
        readonly TaskCompletionSource<bool> ready=new TaskCompletionSource<bool>();
        readonly Task worker;
        readonly string path;
        readonly Stopwatch clock=new Stopwatch();
        public Task Ready {get{return ready.Task;}}
        public double Seconds {get{return clock.Elapsed.TotalSeconds;}}
        public bool Failed {get{return worker.IsFaulted;}}
        public SystemLoopback(string file) {
            path=file;
            worker=Task.Factory.StartNew(Run,CancellationToken.None,TaskCreationOptions.LongRunning,TaskScheduler.Default);
        }

        static void Silence(Stream stream,byte[] zeros,long bytes) {
            while(bytes>0){
                int n=(int)Math.Min(zeros.Length,bytes);
                stream.Write(zeros,0,n);bytes-=n;
            }
        }

        void Pump(IAudioClient client,ICapture capture,Stream sink,int rate,int stride) {
            var zeros=new byte[65536];
            var buffer=new byte[rate*stride];
            long written=0;
            // WASAPI reports packet QPC timestamps in 100ns units. It may give
            // no packets at all while the device is silent.
            double origin=Stopwatch.GetTimestamp()/(double)Stopwatch.Frequency;
            client.Start();clock.Start();ready.TrySetResult(true);
            try {
                while(!stop.WaitOne(5)){
                    uint available;capture.GetNextPacketSize(out available);
                    while(available>0&&!stop.WaitOne(0)){
                        IntPtr data;uint frames,flags;ulong position,timestamp;
                        capture.GetBuffer(out data,out frames,out flags,out position,out timestamp);
                        if(frames==0)break;
                        int bytes=checked((int)frames*stride);
                        try{
                            if(bytes>buffer.Length)buffer=new byte[bytes];
                            if((flags&2)!=0)Array.Clear(buffer,0,bytes);
                            else Marshal.Copy(data,buffer,0,bytes);
                        }finally{capture.ReleaseBuffer(frames);}
                        double at=timestamp/10000000.0-origin;
                        if((flags&4)!=0||at<0||at>Seconds+.2)at=Math.Max(0,Seconds-frames/(double)rate);
                        long gap=(long)Math.Round(at*rate)-written;
                        // Correct clock drift in blocks rather than adding a
                        // sample at every noisy timestamp.
                        if(gap>rate/100){Silence(sink,zeros,gap*stride);written+=gap;}
                        int skip=gap< -rate/100?(int)Math.Min(-gap,frames):0;
                        sink.Write(buffer,skip*stride,bytes-skip*stride);written+=frames-skip;
                        capture.GetNextPacketSize(out available);
                    }
                    long missing=(long)((Seconds-.2)*rate)-written;
                    if(missing>rate/10){Silence(sink,zeros,missing*stride);written+=missing;}
                }
            }finally{clock.Stop();client.Stop();}
            Silence(sink,zeros,((long)Math.Ceiling(Seconds*rate)-written)*stride);
        }

        void Run() {
            IDevices devices=null;IDevice device=null;object clientObject=null,captureObject=null;
            IntPtr format=IntPtr.Zero;
            try{
                devices=(IDevices)new DeviceEnumerator();
                devices.GetDefaultAudioEndpoint(0,0,out device);
                var iid=typeof(IAudioClient).GUID;
                device.Activate(ref iid,23,IntPtr.Zero,out clientObject);
                var client=(IAudioClient)clientObject;
                client.GetMixFormat(out format);
                int tag=(ushort)Marshal.ReadInt16(format),channels=Marshal.ReadInt16(format,2);
                int rate=Marshal.ReadInt32(format,4),stride=Marshal.ReadInt16(format,12),bits=Marshal.ReadInt16(format,14);
                if(tag==0xFFFE&&Marshal.ReadInt16(format,16)>=22)tag=Marshal.ReadInt32(format,24);
                string pcm=tag==3&&bits==32?"f32le":tag==1&&(bits==16||bits==24||bits==32)?"s"+bits+"le":null;
                if(pcm==null||channels<1||channels>32||rate<8000||rate>384000||stride!=channels*bits/8)
                    throw new InvalidOperationException("当前播放设备的混音格式不受支持。");
                client.Initialize(0,0x00020000,1000000,0,format,IntPtr.Zero);
                iid=typeof(ICapture).GUID;client.GetService(ref iid,out captureObject);
                string args="-v error -n -f "+pcm+" -ar "+rate+" -ac "+channels+
                    " -i pipe:0 -ac 2 -ar 48000 -c:a aac -b:a 192k "+Media.Q(path);
                using(var p=Media.Start("ffmpeg",args,false)){
                    var errors=p.StandardError.ReadToEndAsync();
                    try {
                        Pump(client,(ICapture)captureObject,p.StandardInput.BaseStream,rate,stride);
                        p.StandardInput.Close();
                        if(!p.WaitForExit(8000))throw new TimeoutException("系统声音写入超时。");
                        if(p.ExitCode!=0)throw new IOException(errors.Result);
                    }finally{if(!p.HasExited){p.Kill();p.WaitForExit();}}
                }
            }catch(Exception ex){
                ready.TrySetException(new InvalidOperationException("无法录制系统声音。"+ex.Message,ex));throw;
            }finally{
                if(format!=IntPtr.Zero)Marshal.FreeCoTaskMem(format);
                foreach(object obj in new object[]{captureObject,clientObject,device,devices})
                    if(obj!=null)Marshal.ReleaseComObject(obj);
            }
        }
        public Task Finish(){stop.Set();return worker;}
        public void Dispose(){
            try{Finish().GetAwaiter().GetResult();}catch{}finally{stop.Dispose();}
        }
    }
}
