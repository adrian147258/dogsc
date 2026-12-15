using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace DogSC.Replica {
    public partial class Studio {
        int selectedLane=-1;
        const string VideoFiles="视频|*.mp4;*.mov;*.mkv;*.webm;*.avi";
        const string AudioFiles="音频或视频|*.wav;*.m4a;*.aac;*.mp3;*.flac;*.ogg;*.mp4;*.mov;*.mkv;*.webm";
        bool IsLane {get{return tab=="素材"&&selectedCut<0&&selectedLane>=0&&selectedLane<Doc.Lanes.Count;}}

        readonly MediaLibrary favorites=new MediaLibrary(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DogSC.Windows","Library"));
        bool libraryOpen;
        async void SaveFavorite(string path){
            try{
                Status("正在复制到本机收藏库…");
                await Task.Run(()=>favorites.Pin(path));
                if(closing)return;
                Status("已收藏 "+Path.GetFileName(path));
                if(libraryOpen&&Doc!=null)BuildInspector();
            }catch(Exception ex){Error(ex);}
        }
        void ShowFavorites(){
            inspector.Children.Add(InspectorAction("folder",libraryOpen?"收起收藏库":"跨项目收藏库",()=>{
                libraryOpen=!libraryOpen;BuildInspector();
            }));
            if(!libraryOpen)return;
            Note("在片段或独立轨中收藏原素材。本机保留独立副本，取消收藏后已引用的工程仍可使用。");
            try{
                var paths=favorites.List();
                if(paths.Length==0)Note("还没有收藏的音视频。");
                foreach(var path in paths){
                    Button button=null;
                    button=InspectorAction(MediaLibrary.IsVideo(path)?"monitor":"sound",Path.GetFileName(path),()=>{
                        bool video=MediaLibrary.IsVideo(path);
                        Menu(button,video?new[]{"追加到主轨","插入主轨","叠加视频","添加声音","取消收藏"}:
                            new[]{"添加声音","取消收藏"},async i=>{
                            try{
                                string action=video?new[]{"append","insert","layer","audio","remove"}[i]:(i==0?"audio":"remove");
                                if(action=="remove"){favorites.Unpin(path);BuildInspector();}
                                else await ImportClips(new[]{path},action);
                            }catch(Exception ex){Error(ex);}
                        });
                    });
                    button.ToolTip=path;inspector.Children.Add(button);
                }
            }catch(IOException){Note("暂时无法读取本机收藏库。");}
            catch(UnauthorizedAccessException){Note("没有本机收藏库的访问权限。");}
        }

        void AddMediaButtons(){
            inspector.Children.Add(InspectorAction("plus","将视频追加到主轨…",()=>ChooseMedia("append")));
            inspector.Children.Add(InspectorAction("plus","在播放头插入视频…",()=>ChooseMedia("insert")));
            inspector.Children.Add(InspectorAction("picture","叠加视频…",()=>ChooseMedia("layer")));
            inspector.Children.Add(InspectorAction("sound","添加声音…",()=>ChooseMedia("audio")));
            inspector.Children.Add(InspectorAction("camera","在播放头插入定格帧",InsertHold));
        }

        async void ChooseMedia(string action){
            var picker=new Microsoft.Win32.OpenFileDialog {Filter=action=="audio"?AudioFiles:VideoFiles,Multiselect=true};
            if(picker.ShowDialog(Window)!=true)return;
            await ImportClips(picker.FileNames,action);
        }

        async Task ImportClips(string[] paths,string action){
            if(Doc==null||paths.Length==0)return;
            Pause();var original=Doc;double at=position;Status("正在检查素材…");
            try{
                var files=await Task.Run(()=>paths.Select(path=>{
                    var asset=action=="audio"?ClipAsset.AudioFile(path):ClipAsset.From(StudioMedia.Import(path));
                    asset.Validate(action!="audio");return asset;
                }).ToArray());
                if(Doc!=original||closing||recordingWorkSuspended)return;
                Checkpoint();selectedCut=selectedZoom=selectedOverlay=selectedScreen=selectedLane=-1;
                tab="素材";at=Math.Min(at,Doc.Length);
                if(action=="append"||action=="insert"){
                    position=action=="append"?Doc.Length:at;
                    selectedCut=Doc.InsertAt(position,files.Select(f=>new Cut{Asset=f,End=f.Duration}).ToList());
                    LoadThumbnails();
                }else{
                    foreach(var asset in files)Doc.Lanes.Add(new MediaLane{Asset=asset,Start=at,End=asset.Duration,Video=action=="layer"});
                    selectedLane=Doc.Lanes.Count-1;
                }
                Changed();BuildRail();BuildInspector();Status("已加入 "+files.Length+" 份素材");
            }catch(Exception ex){Error(ex);}
        }

        void InsertHold(){
            if(Doc==null)return;
            Checkpoint();selectedCut=Doc.FreezeAt(position,2);
            selectedLane=selectedScreen=selectedOverlay=selectedZoom=-1;
            tab="素材";Changed();BuildRail();BuildInspector();
        }

        void CutInspector(Cut cut){
            var asset=Doc.AssetOf(cut);
            Section(cut.Hold>0?"定格帧":"主轨片段");Note(Path.GetFileName(asset.Path));
            inspector.Children.Add(InspectorAction("folder","收藏原素材到本机",()=>SaveFavorite(asset.Path)));
            if(cut.Hold>0){
                Number("定格时长 / 秒",cut.Hold,v=>{cut.Hold=EditDocument.Clamp(v,.05,3600);Doc.GenerateZooms();});
                Number("取帧位置 / 秒",cut.Start,v=>{
                    cut.Start=EditDocument.Clamp(v,0,Math.Max(0,asset.Duration-1/asset.Rate));
                    cut.End=Math.Min(asset.Duration,cut.Start+1/asset.Rate);
                });
                Note("画面固定，主轨静音。独立声音按成片时间继续。");
            }else{
                Number("素材起点 / 秒",cut.Start,v=>{cut.Start=EditDocument.Clamp(v,0,Math.Max(0,cut.End-.01));Doc.GenerateZooms();});
                Number("素材终点 / 秒",cut.End,v=>{cut.End=EditDocument.Clamp(v,Math.Min(asset.Duration,cut.Start+.01),asset.Duration);Doc.GenerateZooms();});
                SpeedChoices(cut.Speed,v=>{cut.Speed=v;Doc.GenerateZooms();});
                if(asset.Audio){
                    Percent("片段音量",0,2,cut.Gain,v=>cut.Gain=v);
                    Toggle("片段静音",cut.Muted,v=>{cut.Muted=v;BuildInspector();});
                    if(!cut.Muted)inspector.Children.Add(InspectorAction("sound","分离为独立音轨",()=>{
                        Checkpoint();Doc.Detach(selectedCut);selectedCut=-1;selectedLane=Doc.Lanes.Count-1;
                        tab="素材";Changed();BuildRail();BuildInspector();
                    }));
                }
            }
            inspector.Children.Add(InspectorAction("camera","在播放头插入定格帧",InsertHold));
            inspector.Children.Add(InspectorAction("folder","返回素材列表",()=>{selectedCut=selectedLane=-1;tab="素材";BuildRail();BuildInspector();}));
        }

        void SpeedChoices(double value,Action<double> change){
            Section("播放速度");var speeds=new[]{.5,1,1.5,2};
            string[] labels=speeds.Select(s=>s.ToString("0.#",System.Globalization.CultureInfo.InvariantCulture)+"×").ToArray();
            Buttons(labels,labels[Math.Max(0,Array.IndexOf(speeds,value))],v=>{
                Checkpoint();change(speeds[Array.IndexOf(labels,v)]);Changed();BuildInspector();
            });
        }

        void SelectLane(int index){
            selectedLane=index;tab="素材";selectedZoom=selectedCut=selectedScreen=selectedOverlay=-1;
            Seek(Doc.Lanes[index].Start);BuildRail();BuildInspector();
        }

        void RemoveLane(){
            if(!IsLane)return;
            Checkpoint();Doc.Lanes.RemoveAt(selectedLane);selectedLane=-1;Changed();BuildInspector();
        }

        void MediaInspector(){
            if(!IsLane){
                AddMediaButtons();ShowFavorites();
                Section("主轨 · "+Doc.Cuts.Count+" 段");
                double time=0;
                for(int i=0;i<Doc.Cuts.Count;i++){
                    int index=i;double start=time;var c=Doc.Cuts[i];
                    inspector.Children.Add(InspectorAction("monitor",UI.Time(start)+"  "+(c.Hold>0?"定格":Path.GetFileName(Doc.AssetOf(c).Path)),()=>{
                        selectedCut=index;selectedLane=-1;Seek(start);BuildInspector();
                    }));
                    time+=c.Length;
                }
                LaneList();return;
            }
            var lane=Doc.Lanes[selectedLane];
            inspector.Children.Add(InspectorAction("folder","全部素材",()=>{selectedLane=-1;BuildInspector();DrawTimeline();}));
            Section(lane.Video?"叠加视频":"独立声音");Note(Path.GetFileName(lane.Asset.Path));
            inspector.Children.Add(InspectorAction("folder","收藏原素材到本机",()=>SaveFavorite(lane.Asset.Path)));
            Number("出现在 / 秒",lane.Start,v=>lane.Start=EditDocument.Clamp(v,0,Math.Max(0,Doc.Length-.01)));
            if(lane.Hold>0)Number("定格时长 / 秒",lane.Hold,v=>lane.Hold=EditDocument.Clamp(v,.05,3600));
            else {
                Number("素材起点 / 秒",lane.In,v=>lane.In=EditDocument.Clamp(v,0,Math.Max(0,lane.End-.01)));
                Number("素材终点 / 秒",lane.End,v=>lane.End=EditDocument.Clamp(v,Math.Min(lane.Asset.Duration,lane.In+.01),lane.Asset.Duration));
                SpeedChoices(lane.Speed,v=>lane.Speed=v);
            }
            if(lane.Start+lane.Length>Doc.Length+.001)Note("超出主轨的部分保留在工程中，成片在主轨末尾结束。");
            Slider("淡入淡出",0,5,lane.Fade," 秒",v=>lane.Fade=v);
            if(lane.Asset.Audio&&lane.Hold==0){
                Toggle("静音",lane.Muted,v=>lane.Muted=v);
                Percent("轨道音量",0,2,lane.Gain,v=>lane.Gain=v);
                Toggle("作为人声",lane.Voice,v=>lane.Voice=v);
                if(lane.Video&&!lane.Muted)inspector.Children.Add(InspectorAction("sound","分离声音",()=>{
                    Checkpoint();var sound=lane.Copy();sound.Video=false;lane.Muted=true;
                    Doc.Lanes.Add(sound);selectedLane=Doc.Lanes.Count-1;Changed();BuildInspector();
                }));
            }
            if(lane.Video){
                Section("布局与运镜");
                Toggle("隐藏画面",lane.Hidden,v=>lane.Hidden=v);
                Buttons(new[]{"原始","方形","圆形"},lane.Mask,v=>{Checkpoint();lane.Mask=v;Changed();BuildInspector();});
                PositionPad(lane.X,lane.Y,(x,y)=>{lane.X=x;lane.Y=y;});
                Percent("尺寸",.05,1,lane.Size,v=>lane.Size=v);
                Percent("不透明度",0,1,lane.Opacity,v=>lane.Opacity=v);
                if(lane.Mask!="圆形")Percent("圆角",0,.5,lane.Radius,v=>lane.Radius=v);
                Slider("缓推到",1,4,lane.Zoom,"×",v=>lane.Zoom=v);
                if(lane.Hold==0)inspector.Children.Add(InspectorAction("camera","定格叠加视频",()=>{
                    if(position<lane.Start||position>=lane.Start+lane.Length){Status("请把播放头放在此视频内。");return;}
                    Checkpoint();Doc.FreezeLane(lane,position,2);selectedLane=-1;Changed();BuildInspector();
                }));
                Buttons(new[]{"置底","置顶"},"",v=>{
                    Checkpoint();Doc.Lanes.Remove(lane);selectedLane=v=="置底"?0:Doc.Lanes.Count;
                    Doc.Lanes.Insert(selectedLane,lane);Changed();BuildInspector();
                });
            }
            inspector.Children.Add(InspectorAction("trash","移除轨道",RemoveLane,true));
        }

        void LaneList(){
            if(Doc.Lanes.Count==0)return;
            Section("独立轨道 · "+Doc.Lanes.Count);
            for(int i=0;i<Doc.Lanes.Count;i++){
                int n=i;var lane=Doc.Lanes[i];
                inspector.Children.Add(InspectorAction(lane.Video?"picture":"sound",UI.Time(lane.Start)+"  "+Path.GetFileName(lane.Asset.Path),()=>SelectLane(n)));
            }
        }

        void SoundInspector(){
            inspector.Children.Add(InspectorAction("sound","添加独立声音…",()=>ChooseMedia("audio")));
            if(!Doc.HasAudio){Note("当前时间范围没有音轨。");LaneList();return;}
            Section("全片混音");Percent("总音量",0,1,Doc.Style.Volume,v=>Doc.Style.Volume=v);
            if(Doc.SeparateInputs){
                Percent("麦克风",0,2,Doc.MicrophoneGain,v=>Doc.MicrophoneGain=v);
                Percent("系统声音",0,2,Doc.SystemGain,v=>Doc.SystemGain=v);
            }
            Toggle("人声出现时压低背景",Doc.Duck,v=>Doc.Duck=v);
            Toggle("响度自适应",Doc.Level,v=>Doc.Level=v);
            Note("麦克风与标为人声的轨道触发背景压低。选择主轨片段可分离声音。");
            LaneList();
        }
        void DrawMediaTracks(double px,Action<string,string,double,double> label){
            for(int i=0;i<Doc.Lanes.Count;i++){
                var lane=Doc.Lanes[i];int index=i;double y=timeline.Height;
                label(lane.Video?"picture":"sound",(lane.Video?"视频 ":"声音 ")+(i+1),40,10);
                timeline.Height+=40;
                if(lane.Start>=Doc.Length)continue;
                double length=Math.Min(Doc.Length-lane.Start,lane.Length);
                var block=new Border {Width=Math.Max(4,length*px-2),Height=30,CornerRadius=new CornerRadius(6),
                    BorderBrush=UI.Brush(IsLane&&selectedLane==i?"#E9973C":"#69949C"),BorderThickness=new Thickness(IsLane&&selectedLane==i?2:1),
                    Background=UI.Brush(lane.Video?"#D2DEF8":"#B8E5D7"),Cursor=Cursors.Hand,ClipToBounds=true,
                    Child=new TextBlock {Text=(lane.Muted?"静音 · ":"")+Path.GetFileName(lane.Asset.Path),Margin=new Thickness(6,0,6,0),
                        VerticalAlignment=VerticalAlignment.Center,FontSize=11,Foreground=UI.Brush("#243A42"),TextTrimming=TextTrimming.CharacterEllipsis}};
                Canvas.SetTop(block,y);Canvas.SetLeft(block,lane.Start*px);timeline.Children.Add(block);
                double down=0,from=0;bool moved=false;
                block.MouseLeftButtonDown+=(s,e)=>{down=e.GetPosition(timeline).X;from=lane.Start;moved=false;block.CaptureMouse();e.Handled=true;};
                block.MouseMove+=(s,e)=>{
                    if(!block.IsMouseCaptured)return;
                    double delta=e.GetPosition(timeline).X-down;
                    if(!moved&&Math.Abs(delta)<3)return;
                    if(!moved){Checkpoint();moved=true;}
                    double start=from+delta/px;
                    if(snap)start=Math.Round(start*Doc.FrameRate)/Doc.FrameRate;
                    lane.Start=EditDocument.Clamp(start,0,Math.Max(0,Doc.Length-.01));Canvas.SetLeft(block,lane.Start*px);
                };
                block.MouseLeftButtonUp+=(s,e)=>{
                    block.ReleaseMouseCapture();if(moved)Changed();SelectLane(index);e.Handled=true;
                };
            }
        }
    }
}
