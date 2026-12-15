using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using DogSC.Windows;

namespace DogSC.Replica {
    static class MediaTimelineTests {
        static void Assert(bool ok,string message){if(!ok)throw new Exception(message);}
        static void RunMedia(string args){StudioMedia.Run("-v error -n "+args,CancellationToken.None);}
        static string Fixture(string root,string color,int tone,string size){
            var file=Path.Combine(root,color+" sample.mp4");
            RunMedia("-f lavfi -i color="+color+":s="+size+":r=30:d=1 "+
                (tone==0?"":"-f lavfi -i sine=frequency="+tone+":sample_rate=48000:duration=1 -c:a aac ")+
                "-c:v libx264 -preset ultrafast "+Media.Q(file));return file;
        }
        internal static double Tone(string path,double at,double hz){
            using(var p=Media.Start("ffmpeg","-v error -ss "+Media.N(at)+" -i "+Media.Q(path)+
                " -vn -t 0.14 -ac 1 -ar 48000 -f s16le pipe:1",true))
            using(var data=new MemoryStream()){
                var errors=p.StandardError.ReadToEndAsync();p.StandardOutput.BaseStream.CopyTo(data);p.WaitForExit();
                Assert(p.ExitCode==0&&data.Length>12000,"Audio missing "+errors.Result);
                double real=0,imag=0;var bytes=data.ToArray();
                for(int i=0;i<bytes.Length/2;i++){
                    double angle=2*Math.PI*hz*i/48000;
                    double sample=BitConverter.ToInt16(bytes,2*i);
                    real+=sample*Math.Cos(angle);imag+=sample*Math.Sin(angle);
                }
                return 4*Math.Sqrt(real*real+imag*imag)/bytes.Length;
            }
        }
        static Color Pixel(string file,double time,int x=160,int y=90){
            using(var bytes=new MemoryStream(StudioMedia.Frame(file,time,320)))
            using(var bmp=new Bitmap(bytes))return bmp.GetPixel(x,y);
        }
        static string Export(EditDocument doc,string root,string name){
            string output=Path.Combine(root,name);
            var settings=new ExportSettings{AudioOnly=name.EndsWith(".m4a")};
            StudioRenderer.Export(doc,output,180,30,(x,s)=>{},CancellationToken.None,null,settings);
            return output;
        }
        static void TestStems(string root,string red){
            RunMedia("-f lavfi -i sine=frequency=880:sample_rate=48000:duration=1 -c:a aac "+Media.Q(red+".system.m4a"));
            var part=RecordingMedia.Mix(red,true,0,1);
            string source=Path.Combine(root,"stitched.mp4");
            RecordingTake.Assemble(new[]{part,part},source,Path.Combine(root,"segments.ffconcat")).GetAwaiter().GetResult();
            var d=StudioMedia.Import(source);d.SeparateInputs=true;d.SystemGain=0;d.MicrophoneGain=1;
            var mic=Export(d,root,"mic.m4a");
            Assert(Tone(mic,1.2,440)>900&&Tone(mic,1.2,880)<80,"Microphone isolation after pause");
            d.SystemGain=1;d.MicrophoneGain=0;
            var sys=Export(d,root,"system.m4a");
            Assert(Tone(sys,.3,880)>900&&Tone(sys,.3,440)<80,"System isolation");
        }
        static void Beauty(string root,string red){
            byte[] source=new byte[36],output=new byte[36];
            for(int i=0;i<36;i+=4){source[i]=115;source[i+1]=145;source[i+2]=198;source[i+3]=255;}
            source[17]=154;source[0]=source[1]=source[2]=90;
            CameraBeauty.Filter(source,output,3,3,1,0);
            Assert(output[17]<154&&source[17]==154&&output[0]==90,"Edge-aware smoothing");
            CameraBeauty.Filter(source,output,3,3,0,1);
            Assert(output[18]>198&&output[0]==90&&output[19]==255,"Chroma gate");
            string test=Fixture(root,"0xc69173",0,"180x180");
            var d=StudioMedia.Import(red);d.Camera=new CameraLayout {Source=test,Mask="圆形",Size=.65,Whitening=1,Smoothing=.6,X=.5,Y=.5};
            string video=Export(d,root,"beauty.mp4");
            Assert(Pixel(video,.5).G>150&&Pixel(video,.5,110,40).G<30,"Camera filter and mask output");
        }

        static void TestPreviewPipe(EditDocument doc,double start,int frames,int blue,int green) {
            const int width=64,height=36;
            using(var p=Media.Start("ffmpeg",MediaDecode.PreviewPipe(doc,start,30,width,height),true))
            using(var data=new MemoryStream()){
                var errors=p.StandardError.ReadToEndAsync();p.StandardOutput.BaseStream.CopyTo(data);p.WaitForExit();
                int stride=width*height*4;
                Assert(p.ExitCode==0&&data.Length==frames*stride,"Preview batch length: "+data.Length+" "+errors.Result);
                var bytes=data.GetBuffer();
                for(int i=0;i<frames;i++){
                    int channel=i<blue?2:(i<green?0:1);
                    Assert(bytes[i*stride+(height/2*width+width/2)*4+channel]>180,"Preview cut or hold at "+i);
                }
            }
        }

        static void TestMotion(string root,string red){
            string html;
            using(var reader=new StreamReader(typeof(MotionTitle).Assembly.GetManifestResourceStream("DogSC.Example.dmhtml")))html=reader.ReadToEnd();
            var titles=MotionTitle.Import(html,.1);
            Assert(titles.Count==1&&titles[0].Text=="春日手记"&&titles[0].Background=="#18594F","HTML parameters");
            bool rejected=false;
            try{MotionTitle.Import("<html><script>throw 1</script><div>text</div></html>",0);}
            catch(InvalidDataException){rejected=true;}
            Assert(rejected,"Executable HTML accepted");
            var doc=StudioMedia.Import(red);doc.Titles=titles;doc.Style.Frame="none";
            doc.Style.Padding=doc.Style.Shadow=doc.Style.Radius=0;
            var clone=EditDocument.Deserialize(doc.Serialize());clone.Validate();
            var video=Export(clone,root,"titles.mp4");
            Assert(Pixel(video,.05,41,144).R>180&&Pixel(video,.8,41,144).G>60&&Pixel(video,.8,41,144).R<75,"Animated title timing");
            doc.Titles.Clear();doc.Style.Background="flow";doc.Style.ColorA="#0000FF";doc.Style.ColorB="#FFFFFF";
            doc.Style.Padding=120;doc.Zooms.Add(new Zoom{Start=0,End=1,Scale=2,Push=true});
            using(var m=new MotionEvaluator(doc))Assert(m.At(.2).Zoom<m.At(.8).Zoom,"Slow push");
            var flow=Export(doc,root,"flow.mp4");
            Assert(Math.Abs(Pixel(flow,.05,160,3).R-Pixel(flow,.9,160,3).R)>10,"Dynamic background");
        }
        public static void Run(){
            var root=Path.Combine(Media.Root,"bin","timeline",Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);var log=Path.Combine(Media.Root,"bin","timeline-results.txt");
            var watch=Stopwatch.StartNew();
            try{
                string red=Fixture(root,"red",440,"320x180"),blue=Fixture(root,"blue",880,"180x180"),
                    green=Fixture(root,"lime",0,"320x180");
                var d=StudioMedia.Import(red);
                d.Style.Frame="none";d.Style.Padding=d.Style.Shadow=d.Style.Radius=0;
                var old=d.Serialize();
                Assert(EditDocument.Deserialize(old).Version==2,"Legacy version");
                var legacy=EditDocument.Deserialize(old);
                legacy.Cuts[0].End=legacy.Duration+.02;
                legacy.Validate();legacy.Level=true;
                EditDocument.Deserialize(legacy.Serialize()).Validate();
                var shortened=EditDocument.Deserialize(old);
                var separated=shortened.Detach(0);
                shortened.Cuts[0].End=.4;separated.In=.55;separated.End=.95;
                string shifted=Export(shortened,root,"shifted.m4a");
                Assert(Tone(shifted,.1,440)>900,"Detached stem after trimming primary");
                string libraryPath=Path.Combine(root,"library");
                var library=new MediaLibrary(libraryPath);
                string duplicate=Path.Combine(root,"不同名称.mp4");
                File.Copy(blue,duplicate);
                string pin=library.Pin(duplicate);
                Assert(pin==library.Pin(blue)&&new MediaLibrary(libraryPath).List().Single()==pin,"Library deduplication");
                File.Move(duplicate,duplicate+".moved");
                var other=StudioMedia.Import(red);
                other.InsertAt(0,new[]{new Cut{Asset=ClipAsset.From(StudioMedia.Import(pin)),End=1}});
                string savedOther=other.Serialize();
                library.Unpin(pin);
                Assert(library.List().Length==0&&File.Exists(pin)&&File.Exists(blue),"Unpin removed original or media");
                EditDocument.Deserialize(savedOther).Validate();
                Assert(library.Pin(blue)==pin,"Re-pin duplicates media");
                var b=ClipAsset.From(StudioMedia.Import(blue));
                var g=ClipAsset.From(StudioMedia.Import(green));
                d.Markers.Add(new RecordingMarker{Number=1,SourceTime=.5});
                d.InsertAt(d.Length,new[]{new Cut{Asset=b,End=1,Speed=2},new Cut{Asset=g,End=1}});
                int hold=d.FreezeAt(.5,.5);
                Assert(d.Cuts[hold].Hold==.5&&Math.Abs(d.Length-3)<.0001,"Hold length");
                int index;Assert(d.SourceTime(.8,out index)==.5&&index==hold,"Hold mapping");
                Assert(RecordingMarker.OnTimeline(d).Single().Key==1,"Foreign footage duplicated marker");
                TestPreviewPipe(d,0,90,45,60);
                TestPreviewPipe(d,.8,66,21,36);
                TestPreviewPipe(d,1.7,39,0,9);
                var split=d.RenderSnapshot();
                Assert(split.SplitAt(.75)==1&&split.Cuts[2].Hold==.25&&d.Cuts[1].Hold==.5,"Detached hold split");
                var layer=new MediaLane{Video=true,Start=2.1,In=0,End=.8,Asset=b,Mask="圆形",Size=.55,
                    Muted=true,X=.5,Y=.5,Zoom=1.5};
                d.Lanes.Add(layer);
                split=d.RenderSnapshot();split.FreezeLane(split.Lanes[0],2.3,.2);
                Assert(split.Lanes.Count==3&&split.Lanes[1].Hold==.2&&split.Lanes[2].Start==2.5,"Layer hold");
                var copy=Path.Combine(root,"collected");var moved=Path.Combine(root,"moved");
                ProjectFolder.Create(d,copy);Directory.Move(copy,moved);
                var project=Path.Combine(moved,"project.dogscwin");
                var restored=ProjectFolder.Read(project,File.ReadAllText(project));
                ProjectFolder.Save(restored,project);
                Assert(restored.Version==3&&!File.ReadAllText(project).Contains(root)&&
                    Directory.GetFiles(moved,"*.mp4").Length==3&&restored.Cuts[3].Asset.Path==restored.Lanes[0].Asset.Path,"Portable asset deduplication");
                var flat=restored.RenderSnapshot();flat.Lanes.Clear();
                flat.Style.Frame="window";flat.Style.Padding=30;flat.Style.Radius=10;
                string montage=Export(flat,root,"montage.mp4");
                Assert(Math.Abs(RecordingTake.VideoSeconds(montage)-3)<.005&&Math.Abs(StudioMedia.Import(montage).FrameRate-30)<.005&&
                    Pixel(montage,.75).R>190&&Pixel(montage,1.75).B>190&&Pixel(montage,2.1).G>150&&
                    Tone(montage,.68,440)<30&&Tone(montage,1.68,880)>900,"Batched montage bounds, plate and sound");
                string video=Export(restored,root,"multi.mp4");var result=StudioMedia.Import(video);
                Assert(result.Audio&&Math.Abs(result.Duration-3)<.06,"Composition duration");
                Assert(Pixel(video,.65).R>200&&Pixel(video,1.7).B>200&&Pixel(video,1.7,25).B<30,"Cut order / portrait padding");
                Assert(Pixel(video,2.4).B>200&&Pixel(video,2.4,116,46).G>100,"PIP mask and stack");
                Assert(Tone(video,.2,440)>900&&Tone(video,.65,440)<30&&Tone(video,1.15,440)>900&&
                    Tone(video,1.63,880)>900&&Tone(video,2.5,880)<30,"Audio cut, hold, speed and silent input");
                var detached=d.Detach(3);detached.Start=.55;detached.Gain=.6;detached.Voice=true;
                var music=new MediaLane{Asset=ClipAsset.AudioFile(red),Start=0,End=1,Fade=.05};
                d.Lanes.Add(music);d.Duck=true;d.Level=true;
                string mix=Export(d,root,"layered.m4a");
                Assert(Tone(mix,.7,880)>300&&Tone(mix,1.7,880)<40,"Detached audio timing");
                d.Level=false;d.Duck=false;string uncompressed=Export(d,root,"no-duck.m4a");
                d.Duck=true;string duck=Export(d,root,"duck.m4a");
                Assert(Tone(duck,.77,440)<Tone(uncompressed,.77,440)*.85,"Speech ducking");
                var paired=Subtitle.Pair(new List<Subtitle>{new Subtitle{Start=.5,End=1,Text="原文"},new Subtitle{Start=2,End=3,Text="保留"}},
                    new List<Subtitle>{new Subtitle{Start=.6,End=1.3,Text="Test"}});
                Assert(paired[0].Text=="原文\nTest"&&paired[1].Text=="保留","Bilingual alignment");
                string speech=Path.Combine(root,"recognition.wav");
                StudioRenderer.Export(d,speech,180,30,(x,s)=>{},CancellationToken.None,null,new ExportSettings{AudioOnly=true,SpeechPcm=true});
                using(var p=Media.Start("ffprobe","-v error -show_entries stream=codec_name,sample_rate,channels -of csv=p=0 "+Media.Q(speech),true)){
                    string format=p.StandardOutput.ReadToEnd().Trim();p.WaitForExit();
                    Assert(format=="pcm_s16le,16000,1"&&Tone(speech,.7,880)>300,"Edited local recognition PCM");
                }
                CadenceMarker.Test(root);TestStems(root,red);Beauty(root,red);TestMotion(root,red);
                File.WriteAllText(log,"PASS: encoded frame counters and missing/repeated ID detection, cross-project pin, deduplication and reopen after unpin, continuous preview across holds and speed changes, legacy v2 upgrade, detached stem beyond primary trim, offline HTML motion, dynamic background, push, bilingual SRT, mixed 16 kHz mono PCM, beauty, camera crop mask, multiple sources, aspect fit, timed video mask, frame hold, source markers, detached gain, ducking, normalization, pause-joined mic/system isolation, portable deduplication.\nElapsed="+Media.N(watch.Elapsed.TotalSeconds)+"s\nArtifacts: "+root);
            }catch(Exception ex){Environment.ExitCode=1;File.WriteAllText(log,"FAIL\n"+ex+"\nArtifacts: "+root);}
        }
    }
}
