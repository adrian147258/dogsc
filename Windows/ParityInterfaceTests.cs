using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using DogSC.Windows;

namespace DogSC.Replica {
    public partial class Studio {
        public async Task VerifyParityUI() {
            var folder=Path.Combine(Media.Root,"bin","parity-ui",Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            string path=Path.Combine(folder,"demo.mp4");
            await Task.Run(()=>StudioMedia.Run("-v error -f lavfi -i testsrc2=size=640x360:rate=30"+
                " -f lavfi -i sine=frequency=440:sample_rate=48000 -t 4 -c:v libx264 -preset ultrafast -c:a aac "+
                Media.Q(path),CancellationToken.None));
            await Load(path);
            if(Doc==null||!Doc.Audio)throw new Exception("Synthetic project failed to load");
            Doc.Markers.Add(new RecordingMarker{Number=1,SourceTime=1.5});
            Doc.Zooms.Add(new Zoom{Start=0,End=1,Scale=2});
            selectedZoom=0;tab="运镜";motionTab="缩放";position=2;
            BuildRail();BuildInspector();DrawTimeline();
            var flag=timeline.Children.OfType<Button>().Single(b=>(string)b.Content=="◆");
            DialogTestDriver.Click(flag);
            if(position!=1.5)throw new Exception("Marker jump failed");
            flag=timeline.Children.OfType<Button>().Single(b=>(string)b.Content=="◆");
            ((MenuItem)flag.ContextMenu.Items[0]).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            if(Doc.Markers.Count!=0)throw new Exception("Marker delete failed");
            History(false);
            if(Doc.Markers.Count!=1)throw new Exception("Marker undo failed");
            selectedZoom=0;CopyEffect();
            Doc.Zooms.Add(new Zoom {Start=2,End=3,Scale=1.2});selectedZoom=1;
            PasteEffect(true);
            if(Doc.Zooms[1].Scale!=2||Doc.Zooms[1].Start!=2)throw new Exception("Paste attributes failed");
            History(false);
            if(Doc.Zooms[1].Scale!=1.2)throw new Exception("Paste undo failed");
            var quality=Find<Button>("PreviewQuality");
            DialogTestDriver.Click(quality);
            ((MenuItem)quality.ContextMenu.Items[2]).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            quality.ContextMenu.IsOpen=false;
            if(previewQuality!=.5)throw new Exception("Playback quality menu failed");
            var originalLength=Doc.Length;
            await ImportClips(new[]{path},"append");
            if(Doc.Cuts.Count!=2||Math.Abs(Doc.Length-originalLength*2)>.01)throw new Exception("Append footage");
            Seek(.8);InsertHold();
            if(Doc.Cuts[selectedCut].Hold!=2)throw new Exception("Hold insertion");
            History(false);
            if(Doc.Cuts.Count!=2)throw new Exception("Hold undo");
            Seek(.2);await ImportClips(new[]{path},"layer");await ImportClips(new[]{path},"audio");
            if(Doc.Lanes.Count!=2||!Doc.Lanes[0].Video||Doc.Lanes[1].Video)throw new Exception("Add media lanes");
            await PrepareSound(Doc.RenderSnapshot(),CancellationToken.None);
            if(!File.Exists(mixPath))throw new Exception("Playback mix");
            ReleaseMix();selectedLane=selectedCut=-1;
            Doc.Camera.Source=path;Doc.Subtitles=Subtitle.Parse("1\n00:00:00,100 --> 00:00:03,800\nDogSC · 字幕");
            selectedOverlay=selectedZoom=-1;
            foreach(string name in new[]{"素材","声音","摄像头","字幕","动效","画面"}){
                tab=name;frameTab="布局";BuildRail();BuildInspector();DrawTimeline();
                await SettleEffects();
                if(inspector.Children.Count==0)throw new Exception("Empty inspector "+name);
                UI.SaveImage((FrameworkElement)Window.Content,Path.Combine(folder,name+".png"));
            }
            var recorderWindow=new RecorderWindow(this);
            recorderWindow.Show();
            try{recorderWindow.VerifyDeviceControls();}finally{recorderWindow.Close();}
            var dialog=new ExportWindow(this,Doc,preview.Source);
            dialog.Show();
            try{await dialog.VerifyAudioPanel(folder);}finally{dialog.Close();}
            dirty=false;
            File.WriteAllText(Path.Combine(Media.Root,"bin","parity-ui-results.txt"),
                "PASS: marker jump/delete/undo, clip attribute paste and undo, playback quality, camera/caption/crop panels, device controls, append/split hold/undo, lanes, preview mix, M4A export.\nArtifacts: "+folder);
        }
    }

    public partial class RecorderWindow {
        internal void VerifyDeviceControls(){
            if(!cameraButton.IsEnabled||!soundButton.IsEnabled||recordSystem||cameraDevice!=null||markButton.IsVisible)
                throw new Exception("Recorder defaults");
            DialogTestDriver.Click(soundButton);
            if(!recordSystem)throw new Exception("Loopback switch failed");
            DialogTestDriver.Click(soundButton);
        }
    }

    public partial class ExportWindow {
        internal async Task VerifyAudioPanel(string folder){
            outputFolder=folder;fileName.Text="audio-trial";
            DialogTestDriver.Click((Button)kindChoices.Children[1]);
            if(!settings.AudioOnly||extensionLabel.Text!=".m4a"||fileName.Text!="audio-trial"||
                videoSettings.Any(c=>c.Visibility!=Visibility.Collapsed))throw new Exception("Audio-only panel");
            UI.SaveImage((FrameworkElement)Content,Path.Combine(folder,"audio-export.png"));
            DialogTestDriver.Click(start);
            var watch=Stopwatch.StartNew();
            while(cancellation!=null&&watch.Elapsed.TotalSeconds<60)await Task.Delay(50);
            if(!done||!support.IsVisible||!File.Exists(Path.Combine(folder,"audio-trial.m4a")))throw new Exception("M4A failed");
        }
    }
}
