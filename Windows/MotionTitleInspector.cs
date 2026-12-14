using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace DogSC.Replica {
    public partial class Studio {
        int titleIndex=-1;
        void SelectTitle(int index,bool seek){
            titleIndex=index;selectedCut=selectedLane=selectedOverlay=selectedScreen=selectedZoom=-1;
            tab="动效";if(seek)Seek(Doc.Titles[index].Start+Math.Min(Doc.Titles[index].Entrance,(Doc.Titles[index].End-Doc.Titles[index].Start)/2));
            BuildRail();BuildInspector();DrawTimeline();
        }
        void EditTitle(MotionTitle title){
            var dialog=new AppDialogWindow(Window,"编辑画布文字","",new[]{
                new DialogAction("cancel","取消"),new DialogAction("apply","应用",true,true)},null,title.Text);
            dialog.Input.MaxLength=1024;dialog.ShowDialog();
            if(dialog.Result!="apply"||dialog.Input.Text.Trim()==title.Text)return;
            Checkpoint();title.Text=dialog.Input.Text.Trim();Changed();BuildInspector();
        }
        void EditAtPoint(object sender,MouseButtonEventArgs e){
            if(playing||Doc==null||Doc.Titles.Count==0||e.ClickCount!=2)return;
            var stage=(Grid)sender;double ratio=SceneLayout.Aspect(Doc);
            double w=Math.Min(stage.ActualWidth,stage.ActualHeight*ratio),h=w/ratio;
            var p=e.GetPosition(stage);
            int i=Doc.Titles.FindLastIndex(t=>position>=t.Start&&position<t.End&&
                t.Bounds(position,(float)w,(float)h).Contains((float)(p.X-(stage.ActualWidth-w)/2),(float)(p.Y-(stage.ActualHeight-h)/2)));
            if(i<0)return;
            e.Handled=true;SelectTitle(i,false);EditTitle(Doc.Titles[i]);
        }
        void ImportMotion(){
            var file=new Microsoft.Win32.OpenFileDialog{Filter="DogSC 文字动效|*.html;*.dmhtml"};
            if(file.ShowDialog(Window)!=true)return;
            try{
                if(new FileInfo(file.FileName).Length>1048576)throw new InvalidDataException("动效文件过大。");
                var titles=MotionTitle.Import(File.ReadAllText(file.FileName,new UTF8Encoding(false,true)),position);
                Checkpoint();int first=Doc.Titles.Count;Doc.Titles.AddRange(titles);Changed();SelectTitle(first,true);
            }catch(Exception ex){Error(ex);}
        }
        void TitleInspector(){
            inspector.Children.Add(InspectorAction("plus","添加文字动效",()=>{
                Checkpoint();Doc.Titles.Add(new MotionTitle{Start=position,End=position+3});Changed();SelectTitle(Doc.Titles.Count-1,true);
            }));
            inspector.Children.Add(InspectorAction("folder","导入 HTML 文字动效…",ImportMotion));
            Note("支持内联样式、文字参数和起止关键帧。双击预览中的文字可修改。");
            if(Doc.Titles.Count==0)return;
            var list=new ComboBox{ItemsSource=Doc.Titles.Select(t=>UI.Time(t.Start)+" · "+t.Text).ToArray(),
                SelectedIndex=titleIndex>=Doc.Titles.Count?-1:titleIndex};
            list.SelectionChanged+=(s,e)=>{if(list.SelectedIndex>=0)SelectTitle(list.SelectedIndex,true);};
            inspector.Children.Add(list);
            if(list.SelectedIndex<0)return;
            var clip=Doc.Titles[titleIndex];
            inspector.Children.Add(InspectorAction("pencil","修改文字",()=>EditTitle(clip)));
            ColorButton("文字颜色",clip.Foreground=="transparent"?"#FFFFFF":clip.Foreground,v=>clip.Foreground=v);
            ColorButton("底色",clip.Background=="transparent"?"#18594F":clip.Background,v=>clip.Background=v);
            Slider("字号",4,360,clip.FontSize,"",v=>clip.FontSize=v);
            Number("出现 / 秒",clip.Start,v=>{double length=clip.End-clip.Start;clip.Start=EditDocument.Clamp(v,0,Math.Max(0,Doc.Length-.01));clip.End=clip.Start+length;});
            Number("持续 / 秒",clip.End-clip.Start,v=>clip.End=clip.Start+EditDocument.Clamp(v,.01,3600));
            Section("布局与动画");
            PositionPad(clip.Left,clip.Top,(x,y)=>{clip.Left=x;clip.Top=y;});
            Percent("宽度",.01,1,clip.Width,v=>clip.Width=v);Percent("高度",.01,1,clip.Height,v=>clip.Height=v);
            Slider("入场时长",0,5,clip.Entrance," 秒",v=>clip.Entrance=v);
            Slider("淡出时长",0,5,clip.Exit," 秒",v=>clip.Exit=v);
            inspector.Children.Add(InspectorAction("trash","删除文字动效",()=>{
                Checkpoint();Doc.Titles.Remove(clip);titleIndex=-1;Changed();BuildInspector();
            },true));
        }
        void DrawTitleTracks(double px,Action<string,string,double,double> label){
            foreach(var t in Doc.Titles){
                var title=t;
                if(title.Start>=Doc.Length)continue;
                double y=timeline.Height;
                label("captions","文字动效",40,10);timeline.Height+=40;
                var button=UI.Button(title.Text,()=>SelectTitle(Doc.Titles.IndexOf(title),true));
                button.Width=Math.Max(3,(Math.Min(Doc.Length,title.End)-title.Start)*px-2);
                button.Padding=new Thickness(3);button.Height=30;button.FontSize=11;button.ClipToBounds=true;
                Canvas.SetLeft(button,title.Start*px);Canvas.SetTop(button,y);timeline.Children.Add(button);
            }
        }
    }
}
