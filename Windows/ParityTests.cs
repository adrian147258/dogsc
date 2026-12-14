using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using DogSC.Windows;

namespace DogSC.Replica {
    static class ParityTests {
        static void Check(bool ok,string message) {
            if (!ok) throw new Exception(message);
        }
        static void AssertTone(byte[] samples,double hz) {
            double real=0,imag=0;
            for(int i=0;i<samples.Length/2;i++){
                double angle=2*Math.PI*hz*i/48000;
                short sample=BitConverter.ToInt16(samples,i*2);
                real+=sample*Math.Cos(angle);imag+=sample*Math.Sin(angle);
            }
            Check(Math.Sqrt(real*real+imag*imag)>samples.Length*50,"Missing mixed frequency "+hz);
        }

        static void CheckSpatial(EditDocument doc) {
            var clone=doc.RenderSnapshot();
            clone.Style.Left=.5;clone.Style.Ratio="适应";
            clone.Validate();
            using(var motion=new MotionEvaluator(clone)){
                var pose=motion.At(0);
                Check(pose.X==.75&&pose.ZoomX==2&&pose.ZoomY==1,"Crop transform");
                var layout=SceneLayout.Make(clone,640,360,pose);
                var area=EffectRenderer.SourceRect(new OverlayClip {X=.5,Y=0,Width=.5,Height=1},layout,pose);
                Check(Math.Abs(area.Width-layout.Video.Width)<.001&&Math.Abs(area.Left-layout.Video.Left)<.001,"Cropped overlay mapping");
            }
            clone.Style.Left=0;
            clone.ScreenMotions.Add(new ScreenMotionClip {Start=0,End=3,Focus=new SpatialFocus {Linear=true,Target="fixed",Dimming=.6,Blur=.5}});
            clone.Subtitles=Subtitle.Parse("1\r\n00:00:00,500 --> 00:00:02,250\r\n你好\r\nHello\r\n\r\n2\r\n00:00:03,000 --> 00:00:05,000\r\nAfter");
            clone.Validate();
            var parsed=Subtitle.Parse(Subtitle.Format(clone.Subtitles,4));
            Check(parsed.Count==2&&parsed[0].Text=="你好\nHello"&&parsed[0].End==2.25&&parsed[1].End==4,"SRT roundtrip");
            using(var frame=new System.Drawing.Bitmap(320,180))
            using(var motion=new MotionEvaluator(clone)){
                using(var g=System.Drawing.Graphics.FromImage(frame))g.Clear(System.Drawing.Color.White);
                using(var result=SpatialFocus.Apply(frame,clone,motion,motion.At(1.5),1.5)){
                    Check(result.GetPixel(100,90).R==255&&result.GetPixel(100,1).R<125,"Focus clear region/dimming");
                }
                using(var g=System.Drawing.Graphics.FromImage(frame))Subtitle.Render(g,clone,1,320,180);
                Check(Enumerable.Range(120,45).Any(y=>frame.GetPixel(160,y).R<200),"No visible subtitle");
            }
        }

        static void CheckMedia(EditDocument doc,string folder) {
            var files=new[]{Path.Combine(folder,"first.mp4"),Path.Combine(folder,"second.mp4")};
            for(int i=0;i<files.Length;i++) {
                string cmd="-v error -f lavfi -i color=black:s=320x180:r=30:d=1"+
                    " -f lavfi -i sine=frequency=440:sample_rate=48000:duration=1"+
                    " -f lavfi -i color="+(i==0?"red":"blue")+":s=160x120:r=30:d=1"+
                    " -map 0:v -map 1:a -c:v libx264 -preset ultrafast -c:a aac "+Media.Q(files[i])+
                    RecordingMedia.CameraOutput(files[i],2);
                StudioMedia.Run(cmd,CancellationToken.None);
            }
            string camera=Path.Combine(folder,"camera.mp4");
            RecordingMedia.CameraJoin(files,new[]{1d,1d},camera);
            StudioMedia.Run("-v error -f lavfi -i sine=frequency=880:sample_rate=48000:duration=1.25 -c:a aac "+
                Media.Q(files[0]+".system.m4a"),CancellationToken.None);
            string mix=RecordingMedia.Mix(files[0],true,.25,1);
            string pcm=Path.Combine(folder,"mixed.pcm");
            StudioMedia.Run("-v error -i "+Media.Q(mix)+" -vn -ac 1 -ar 48000 -f s16le "+Media.Q(pcm),CancellationToken.None);
            byte[] samples=File.ReadAllBytes(pcm);
            Check(samples.Length>=94000&&samples.Length<=99000,"Mixed audio duration");
            AssertTone(samples,440);AssertTone(samples,880);
            doc.Camera.Source=camera;doc.Camera.X=doc.Camera.Y=.5;
            doc.Cuts=new List<Cut>{new Cut{Start=1,End=2,Speed=2},new Cut{Start=0,End=1}};
            var movement=new OverlayClip {Kind="camera",Start=0,End=.4,Width=.4,X=.5,Y=.5,Corner=.5,Transition="smooth"};
            doc.Overlays.Add(movement);
            var copy=new EffectClipboard(movement);
            int n=copy.Paste(doc,copy.Placement(doc,.4,.01),null);
            Check(doc.Overlays[n].Kind=="camera"&&doc.Overlays[n].Id!=movement.Id,"Camera motion paste");
            string video=Path.Combine(folder,"camera-edited.mp4");
            string packed=Path.Combine(folder,"packed");
            ProjectFolder.Create(doc,packed);
            string moved=Path.Combine(folder,"moved");
            Directory.Move(packed,moved);
            string path=Path.Combine(moved,"project.dogscwin");
            var restored=ProjectFolder.Read(path,File.ReadAllText(path));
            ProjectFolder.Save(restored,path);
            Check(Path.GetDirectoryName(restored.Source)==moved&&Path.GetDirectoryName(restored.Camera.Source)==moved&&
                !File.ReadAllText(path).Contains(moved),"Portable folder references");
            StudioRenderer.Export(restored,video,180,30,(x,s)=>{},CancellationToken.None);
            foreach(double t in new[]{.2,.9}) {
                using(var data=new MemoryStream(StudioMedia.Frame(video,t,320)))
                using(var image=new System.Drawing.Bitmap(data)){
                    var color=image.GetPixel(160,90);
                    Check(t<.5?color.B>200&&color.R<40:color.R>200&&color.B<40,"Camera missing or out of order at "+t+": "+color);
                }
            }
        }

        public static void Run() {
            string folder=Path.Combine(Media.Root,"bin","parity",Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            string log=Path.Combine(Media.Root,"bin","parity-results.txt");
            try {
                string path=Path.Combine(folder,"素材 A.mp4");
                StudioMedia.Run("-v error -f lavfi -i testsrc2=size=320x180:rate=30:duration=4 -c:v libx264 -preset ultrafast "+Media.Q(path),CancellationToken.None);
                var doc=StudioMedia.Import(path);
                doc.Markers.Add(new RecordingMarker{Number=1,SourceTime=.5});
                doc.Markers.Add(new RecordingMarker{Number=2,SourceTime=2});
                doc.Markers.Add(new RecordingMarker{Number=3,SourceTime=3.5});
                doc.Cuts=new List<Cut>{new Cut{Start=2,End=3,Speed=2},new Cut{Start=0,End=2,Speed=.5}};
                var saved=Path.Combine(folder,"project.dogscwin");
                doc.Save(saved);doc=EditDocument.Deserialize(File.ReadAllText(saved));doc.Validate();
                var marks=RecordingMarker.OnTimeline(doc).ToArray();
                Check(marks.Length==2&&marks[0].Value.Number==2&&marks[0].Key==0&&marks[1].Key==1.5,"Marker source mapping");
                doc.Cuts=new List<Cut>{new Cut{Start=0,End=4}};
                Check(RecordingMarker.OnTimeline(doc).Count()==3,"Trim destroyed a marker");
                var zoom=new Zoom {Start=0,End=1,Scale=1.9};
                doc.Zooms.Add(zoom);
                var copy=new EffectClipboard(zoom);zoom.Scale=2;
                int index=copy.Paste(doc,copy.Placement(doc,.985,.02),null);
                Check(doc.Zooms[index].Scale==1.9&&doc.Zooms[index].Start==1,"Detached zoom and snap");
                foreach(double t in new[]{.5,3.5}) {
                    bool blocked=false;
                    try { copy.Placement(doc,t,0); } catch(InvalidOperationException) { blocked=true; }
                    Check(blocked,"Paste overlapped or truncated");
                }
                var clip=new ScreenMotionClip {Start=1,End=2,AnimationStart=0,AnimationEnd=3};
                doc.ScreenMotions.Add(clip);
                var screen=new EffectClipboard(clip);
                var clone=doc.ScreenMotions[screen.Paste(doc,screen.Placement(doc,2.001,.01),null)];
                Check(clone.Id!=clip.Id&&clone.Target!=clip.Target&&clone.AnimationStart==null&&clone.End==3,"Screen copy");
                var image=new OverlayClip {Kind="sticker",ImageData="source",Width=.6,Start=1,End=2};
                var target=new OverlayClip {Kind="sticker",ImageData="target",Width=.2,Start=2,End=4};
                doc.Overlays.Add(target);
                var attrs=new EffectClipboard(image);
                var applied=doc.Overlays[attrs.Paste(doc,0,target)];
                Check(applied.Id==target.Id&&applied.ImageData=="target"&&applied.Start==2&&applied.End==4&&applied.Width==.6,"Sticker attribute placement");
                var blur=new OverlayClip{Intensity=.8,Kind="blur",Start=0,End=1};
                Check(!attrs.CanApply(blur),"Mixed-type paste");
                var softCopy=new EffectClipboard(blur);
                var soft=doc.Overlays[softCopy.Paste(doc,2,null)];
                Check(soft.Id!=blur.Id&&soft.Intensity==.8&&soft.End==3,"Softening copy");
                doc.Validate();
                var snapshot=doc.RenderSnapshot();
                snapshot.ScreenMotions[0].Target.X=.8;snapshot.Zooms[0].Scale=3;
                snapshot.Style.Volume=0;snapshot.Cuts[0].Speed=2;snapshot.Overlays[0].Width=1;
                Check(doc.ScreenMotions[0].Target.X!=.8&&doc.Zooms[0].Scale==2&&doc.Style.Volume==1&&
                    doc.Cuts[0].Speed==1&&doc.Overlays[0].Width==.6,"Render snapshot mutates editor");
                doc.Overlays.Clear();doc.ScreenMotions.Clear();doc.Zooms.Clear();
                string hevc=Path.Combine(folder,"hevc.mp4");
                StudioRenderer.Export(doc,hevc,180,30,(x,s)=>{},CancellationToken.None,null,new ExportSettings {Hevc=true,Quality=0});
                using(var p=Media.Start("ffprobe","-v error -select_streams v:0 -show_entries stream=codec_name,nb_frames -of csv=p=0 "+Media.Q(hevc),true)){
                    string info=p.StandardOutput.ReadToEnd().Trim();p.WaitForExit();
                    Check(p.ExitCode==0&&info=="hevc,120","HEVC output: "+info);
                }
                CheckSpatial(doc);CheckMedia(doc,folder);
                File.WriteAllText(log,"PASS: SRT join and rendering, crop projection, 3D focus, mixed tones, camera join/overlay/cuts, markers, non-destructive edits, detached effect copy, placement and snap, attributes, silent HEVC export.\n");
            }catch(Exception ex){File.WriteAllText(log,"FAIL\n"+ex);Environment.ExitCode=1;}
        }
    }
}
