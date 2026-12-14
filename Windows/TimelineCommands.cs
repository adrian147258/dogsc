// DogSC Windows, MIT, Copyright (c) 2026 神烦老狗.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;

namespace DogSC.Replica {
    public partial class RecorderWindow {
        const int MarkerKey=0x4447;
        [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr window,int id,uint modifiers,uint key);
        [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr window,int id);
        HwndSource markerSource;
        Button markButton, editorButton;
        readonly List<RecordingMarker> markers=new List<RecordingMarker>();
        int firstMarker;

        void AddRecordingCommands(Grid details) {
            var commands=new StackPanel {Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Left};
            markButton=UI.Button("◆ 标记",AddMarker);
            markButton.Padding=new Thickness(8,3,8,3);
            commands.Children.Add(markButton);
            editorButton=UI.Button("编辑器",()=>{
                studio.ResumeAfterRecording();
                studio.Window.Show();
                studio.Window.Activate();
            });
            editorButton.Margin=new Thickness(6,0,0,0);
            editorButton.Padding=markButton.Padding;
            editorButton.ToolTip="打开编辑器。显示器或区域录制可能录入编辑器，播放会占用编码资源。";
            commands.Children.Add(editorButton);
            Grid.SetColumn(commands,2);details.Children.Add(commands);
            Closed+=(s,e)=>ReleaseMarkerKey();
            UpdateRecordingCommands();
        }

        void UpdateRecordingCommands() {
            if(markButton==null)return;
            bool active=take!=null&&!busy&&!take.IsPaused;
            markButton.Visibility=editorButton.Visibility=take==null?Visibility.Collapsed:Visibility.Visible;
            state.Margin=new Thickness(take==null?0:160,0,0,0);
            markButton.IsEnabled=active;
            editorButton.IsEnabled=take!=null&&!busy;
            if(!active){ReleaseMarkerKey();return;}
            if(markerSource!=null)return;
            var source=PresentationSource.FromVisual(this) as HwndSource;
            // Ctrl + Alt + M, MOD_NOREPEAT. Leave conflicting shortcuts alone.
            if(source!=null&&RegisterHotKey(source.Handle,MarkerKey,0x4003,0x4D)){
                markerSource=source;source.AddHook(MarkerMessage);
                markButton.ToolTip="添加剪辑标记  Ctrl+Alt+M";
            }else markButton.ToolTip="全局快捷键不可用，请点击添加标记";
        }

        IntPtr MarkerMessage(IntPtr window,int msg,IntPtr key,IntPtr data,ref bool handled) {
            if(msg==0x0312&&key.ToInt32()==MarkerKey){handled=true;AddMarker();}
            return IntPtr.Zero;
        }

        void ReleaseMarkerKey() {
            if(markerSource==null)return;
            if(!markerSource.IsDisposed){
                UnregisterHotKey(markerSource.Handle,MarkerKey);
                markerSource.RemoveHook(MarkerMessage);
            }
            markerSource=null;
        }

        void AddMarker() {
            if(busy||take==null||take.IsPaused)return;
            var item=new RecordingMarker {Number=markers.Count+1,SourceTime=take.Seconds};
            markers.Add(item);
            markButton.Content="◆ 标记 "+item.Number;
            state.Text="已标记 "+UI.Time(item.SourceTime);
        }
    }

    public partial class Studio {
        EffectClipboard effectClipboard;

        void DrawMarkers(double px) {
            if(Doc.Markers.Count==0)return;
            var list=new ContextMenu {Resources=Window.Resources};
            foreach(var entry in RecordingMarker.OnTimeline(Doc)){
                var marker=entry.Value;
                double time=entry.Key;
                string label="标记 "+marker.Number+" · "+UI.Time(time);
                var item=new MenuItem {Header=label};
                item.Click+=(s,e)=>Seek(time); list.Items.Add(item);
                var flag=UI.Button("◆",()=>Seek(time));
                flag.Padding=new Thickness(0);flag.Width=17;flag.MinHeight=0;flag.Height=16;
                flag.Background=System.Windows.Media.Brushes.Transparent;
                flag.BorderThickness=new Thickness(0);flag.Foreground=UI.Brush("#CE8026");
                flag.ToolTip=label+" · 单击跳转，右键删除";
                flag.ContextMenu=new ContextMenu {Resources=Window.Resources};
                var remove=new MenuItem {Header="删除录制标记 "+marker.Number};
                remove.Click+=(s,e)=>{Checkpoint();Doc.Markers.Remove(marker);Changed();};
                flag.ContextMenu.Items.Add(remove);
                Canvas.SetLeft(flag,Math.Max(0,Math.Min(TimelineWidth-17,time*px-8)));
                Canvas.SetTop(flag,17);timeline.Children.Add(flag);
            }
            if(list.Items.Count>0){
                var header=(Border)Find<StackPanel>("TimelineLabels").Children[0];
                var button=UI.Button("◆ "+list.Items.Count+" 个标记",()=>list.IsOpen=true);
                button.Padding=new Thickness(2);button.FontSize=11;
                list.PlacementTarget=button;header.Child=button;
            }
        }

        object SelectedEffect() {
            if(selectedZoom>=0&&selectedZoom<Doc.Zooms.Count)return Doc.Zooms[selectedZoom];
            if(selectedScreen>=0&&selectedScreen<Doc.ScreenMotions.Count)return Doc.ScreenMotions[selectedScreen];
            if(selectedOverlay>=0&&selectedOverlay<Doc.Overlays.Count)return Doc.Overlays[selectedOverlay];
            return null;
        }

        void CopyEffect() {
            var selected=SelectedEffect();
            if(selected==null){Status("请先选择效果片段。");return;}
            effectClipboard=new EffectClipboard(selected);
            Status("已复制效果 · Ctrl+V 粘贴片段，Ctrl+Shift+V 只粘贴属性");
        }

        void PasteEffect(bool attributes) {
            if(effectClipboard==null){Status("请先复制效果片段。");return;}
            object target=attributes?SelectedEffect():null;
            if(attributes&&!effectClipboard.CanApply(target)){Status("请选择同类效果粘贴属性。");return;}
            double time=position;
            if(!attributes){
                if(timeline.IsMouseOver)time=Mouse.GetPosition(timeline).X*Doc.Length/TimelineWidth;
                try{time=effectClipboard.Placement(Doc,time,snap?7*Doc.Length/TimelineWidth:0);}
                catch(InvalidOperationException ex){Status(ex.Message);return;}
            }
            Checkpoint();
            int index=effectClipboard.Paste(Doc,time,target);
            selectedZoom=selectedScreen=selectedOverlay=selectedCut=-1;
            switch(effectClipboard.Kind){
                case "zoom": selectedZoom=index;tab="运镜";motionTab="缩放";break;
                case "screen": selectedScreen=index;tab="运镜";motionTab="屏幕 3D";break;
                default: selectedOverlay=index;tab=effectClipboard.Kind=="sticker"?"贴图":effectClipboard.Kind=="camera"?"摄像头":"柔化";break;
            }
            if(!attributes)position=time;
            Changed();BuildRail();BuildInspector();
            Status(attributes?"已粘贴属性":"已粘贴效果片段");
        }
    }
}
