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
                if(args.Contains("--montage")||args.Contains("--layers")){
                    // A synthetic portrait clip, a hold and a 2x edit. Keep
                    // the exact original total duration for comparable runs.
                    string file=Path.Combine(root,"secondary.mp4");
                    StudioMedia.Run("-v error -n -f lavfi -i testsrc2=size=360x640:rate="+fps+
                        " -f lavfi -i sine=frequency=880:sample_rate=48000 -t "+duration+
                        " -c:v libx264 -preset ultrafast -threads 2 -c:a aac "+Media.Q(file),CancellationToken.None);
                    var other=ClipAsset.From(StudioMedia.Import(file));
                    doc.Cuts.Clear();
                    doc.Cuts.Add(new Cut{Start=0,End=duration/3d});
                    doc.Cuts.Add(new Cut{Asset=other,Start=0,End=duration*2/3d,Speed=2});
                    doc.Cuts.Add(new Cut{Start=duration*2/3d,End=duration-.5});
                    doc.FreezeAt(duration/3d,.5);
                    if(args.Contains("--layers")){
                        doc.Lanes.Add(new MediaLane{Asset=other,Start=.25,End=duration-.5,Video=true,Mask="圆形",Gain=.4,Size=.32});
                        doc.Titles.Add(new MotionTitle{Text="DogSC",Start=.15,End=duration-.15});
                        doc.Duck=true;doc.Lanes[0].Voice=true;
                    }
                }
                var settings=new ExportSettings {Hardware=args.Contains("--hardware"),Hevc=args.Contains("--hevc")};
                var runs=new System.Collections.Generic.List<double>();
                int repeat=args.Contains("--repeat")?5:1;
                string output="",detail="";double first=-1,elapsed=0;
                for(int trial=0;trial<repeat;trial++){
                first=-1;
                output=Path.Combine(root,trial==repeat-1?"export.mp4":"trial-"+trial+".mp4");

                var watch=Stopwatch.StartNew();
                StudioRenderer.Export(doc,output,height,fps,(n,s)=>{
                    if(first<0&&n>=.1)first=watch.Elapsed.TotalSeconds;
                },CancellationToken.None,s=>detail=s,settings);
                elapsed=watch.Elapsed.TotalSeconds;runs.Add(elapsed);
                if(args.Contains("--layers")||args.Contains("--montage")){
                    if(MediaTimelineTests.Tone(output,duration-.16,440)<850||
                       MediaTimelineTests.Tone(output,duration/3d+.65,880)<850)
                        throw new Exception("Missing inserted audio or primary tail after mix");
                }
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
                }
                if(repeat>1)elapsed=runs.Skip(1).OrderBy(x=>x).Skip(1).Take(2).Average();
                File.WriteAllText(report,string.Format(CultureInfo.InvariantCulture,
                    "PASS: {0}s {1}x{2} @ {3} fps. Motion={4} requestedHardware={5} actual={6}\n"+
                    "Preflight={7:F3}s total={8:F3}s throughput={9:F2}fps size={10} bytes\nArtifacts: {11}\n",
                    duration,width,height,fps,args.Contains("--motion"),settings.Hardware,detail,first,elapsed,
                    duration*fps/elapsed,new FileInfo(output).Length,root)+
                    "Flags="+string.Join(" ",args)+"\n"+
                    "Seconds="+string.Join(",",runs.Select(Media.N))+(repeat>1?" (warm-up, then 4 runs, total=median)":"")+"\n");
            }catch(Exception ex){File.WriteAllText(report,"FAIL\n"+ex+"\nArtifacts: "+root);Environment.ExitCode=1;}
        }
    }
}
