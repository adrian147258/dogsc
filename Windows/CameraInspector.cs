using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using DogSC.Windows;

namespace DogSC.Replica {
    public partial class Studio {
        void BuildCameraInspector() {
            var camera=Doc.Camera;
            inspector.Children.Add(InspectorAction("folder",string.IsNullOrEmpty(camera.Source)?"导入摄像头视频…":"替换摄像头视频…",ChooseCamera));
            if(string.IsNullOrEmpty(camera.Source)){
                Note("可在录制浮条选择摄像头同录，或导入与录屏同步的视频。");
                return;
            }
            Toggle("显示摄像头",camera.Visible,v=>camera.Visible=v);
            Toggle("镜像",camera.Mirror,v=>camera.Mirror=v);
            Number("画面延后 / 毫秒",camera.Delay*1000,v=>camera.Delay=EditDocument.Clamp(v/1000,-2,2));
            InspectorDisclosure("取景与美颜",()=>camera.Mask+" · "+camera.FramingZoom.ToString("0.0")+"×",()=>{
                Buttons(new[]{"方形","圆形","原始","竖屏"},camera.Mask,v=>{Checkpoint();camera.Mask=v;Changed();BuildInspector();});
                Slider("取景放大",1,4,camera.FramingZoom,"×",v=>camera.FramingZoom=v);
                PositionPad(camera.FramingX,camera.FramingY,(x,y)=>{camera.FramingX=x;camera.FramingY=y;});
                Percent("磨皮",0,1,camera.Smoothing,v=>camera.Smoothing=v);
                Percent("提亮",0,1,camera.Whitening,v=>camera.Whitening=v);
                Note("在本机调整相近肤色区域。原视频保持不变。");
            });
            var clip=selectedOverlay>=0&&selectedOverlay<Doc.Overlays.Count?Doc.Overlays[selectedOverlay]:null;
            if(clip!=null&&clip.Kind=="camera"){
                Section("摄像运动");
                PositionPad(clip.X,clip.Y,(x,y)=>{clip.X=x;clip.Y=y;});
                Percent("目标大小",.05,1,clip.Width,v=>clip.Width=v);
                Percent("圆角",0,.5,clip.Corner,v=>clip.Corner=v);
                Percent("不透明度",0,1,clip.Opacity,v=>clip.Opacity=v);
                Slider("进入时长",0,2,clip.Enter," 秒",v=>clip.Enter=v);
                Slider("退出时长",0,2,clip.Exit," 秒",v=>clip.Exit=v);
                inspector.Children.Add(UI.Button("返回初始布局",()=>{selectedOverlay=-1;BuildInspector();DrawTimeline();}));
                inspector.Children.Add(InspectorAction("trash","删除运动片段",Delete,true));
            }else{
                Section("初始布局");
                Buttons(new[]{"画中画","全屏"},camera.Fullscreen?"全屏":"画中画",v=>{
                    Checkpoint();camera.Fullscreen=v=="全屏";Changed();BuildInspector();
                });
                if(!camera.Fullscreen){
                    PositionPad(camera.X,camera.Y,(x,y)=>{camera.X=x;camera.Y=y;});
                    Percent("画面大小",.05,1,camera.Size,v=>camera.Size=v);
                    Percent("圆角",0,.5,camera.Roundness,v=>camera.Roundness=v);
                    inspector.Children.Add(InspectorAction("plus","添加摄像运动",()=>{
                        double end=Math.Min(Doc.Length,position+3);
                        if(end-position<.05||Doc.Overlays.Any(o=>o.Kind=="camera"&&position<o.End&&end>o.Start)){
                            Status("请将播放头移到空间足够的空白处。");return;
                        }
                        Checkpoint();
                        Doc.Overlays.Add(new OverlayClip {Kind="camera",Name="摄像运动",Start=position,End=end,
                            X=.5,Y=.5,Width=.6,Corner=camera.Roundness,Transition="smooth",Enter=.5,Exit=.5});
                        SelectEffect(Doc.Overlays.Count-1);Changed();
                    }));
                }
                Percent("不透明度",0,1,camera.Opacity,v=>camera.Opacity=v);
                inspector.Children.Add(InspectorAction("trash","移除摄像头轨道",()=>{
                    Checkpoint();Doc.Camera=new CameraLayout();Doc.Overlays.RemoveAll(o=>o.Kind=="camera");Changed();BuildInspector();
                },true));
            }
        }

        async void ChooseCamera() {
            var picker=new Microsoft.Win32.OpenFileDialog {Filter="摄像头视频|*.mp4;*.mkv;*.mov;*.webm"};
            if(picker.ShowDialog(Window)!=true)return;
            var original=Doc;
            try{
                var media=await System.Threading.Tasks.Task.Run(()=>StudioMedia.Import(picker.FileName));
                if(Doc!=original)return;
                Checkpoint();Doc.Camera.Source=media.Source;Doc.Camera.Visible=true;Changed();BuildInspector();
            }catch(Exception ex){Error(ex);}
        }
    }
}
