using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using DogSC.Windows;

namespace DogSC.Replica {
    static class ExportPerformanceTests {
        public static void Run(string[] args) {
            string root=Path.Combine(Media.Root,"bin","export-performance",Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            string report=Path.Combine(Media.Root,"bin","export-performance-results.txt");
            try{
                int height=args.Contains("--4k")?2160:args.Contains("--1080p")?1080:720;
                int width=height*16/9, fps=args.Contains("--60fps")?60:30;
                int duration=args.Contains("--long")?30:3;
                string input=Path.Combine(root,"source.mp4");
                StudioMedia.Run("-v error -n -f lavfi -i testsrc2=size="+width+"x"+height+":rate="+fps+
                    " -f lavfi -i sine=frequency=440:sample_rate=48000 -t "+duration+
                    " -c:v libx264 -preset ultrafast -threads 2 -c:a aac "+Media.Q(input),CancellationToken.None);
                var doc=StudioMedia.Import(input);
                doc.Name="Benchmark";
                if(args.Contains("--no-shadow"))doc.Style.Shadow=0;
                if(args.Contains("--motion")){
                    doc.Zooms.Add(new Zoom {Start=.1,End=duration-.1,Scale=1.6,X=.6,Y=.5});
                    doc.IndependentCursor=true;
                    for(int i=0;i<duration*fps;i++)doc.Pointer.Add(new PointerSample {
                        Time=i/(double)fps,X=.25+.5*i/(duration*fps),Y=.5,Click=i%fps==0});
                }
                var settings=new ExportSettings {Hardware=args.Contains("--hardware"),Hevc=args.Contains("--hevc")};
                string output=Path.Combine(root,"export.mp4");
                double first=-1;
                string detail="";
                var watch=Stopwatch.StartNew();
                StudioRenderer.Export(doc,output,height,fps,(n,s)=>{
                    if(first<0&&n>=.1)first=watch.Elapsed.TotalSeconds;
                },CancellationToken.None,s=>detail=s,settings);
                double elapsed=watch.Elapsed.TotalSeconds;
                var exported=StudioMedia.Import(output);
                if(!exported.Audio||exported.Width!=width||exported.Height!=height||
                    Math.Abs(exported.FrameRate-fps)>.1||Math.Abs(exported.Duration-doc.Length)>.1)
                    throw new Exception("Output media properties incorrect");
                using(var p=Media.Start("ffprobe","-v error -select_streams v:0 -show_entries stream=nb_frames "+
                    "-of default=noprint_wrappers=1:nokey=1 "+Media.Q(output),true)){
                    int count;
                    if(!int.TryParse(p.StandardOutput.ReadToEnd().Trim(),out count)||count!=duration*fps)
                        throw new Exception("Video frame count mismatch");
                }
                File.WriteAllText(report,string.Format(CultureInfo.InvariantCulture,
                    "PASS: {0}s {1}x{2} @ {3} fps. Motion={4} requestedHardware={5} actual={6}\n"+
                    "Preflight={7:F3}s total={8:F3}s throughput={9:F2}fps size={10} bytes\nArtifacts: {11}\n",
                    duration,width,height,fps,args.Contains("--motion"),settings.Hardware,detail,first,elapsed,
                    duration*fps/elapsed,new FileInfo(output).Length,root));
            }catch(Exception ex){File.WriteAllText(report,"FAIL\n"+ex+"\nArtifacts: "+root);Environment.ExitCode=1;}
        }
    }
}
