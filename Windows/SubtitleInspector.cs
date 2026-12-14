using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace DogSC.Replica {
    public partial class Studio {
        void ImportSubtitles(bool pair=false){
            var file=new Microsoft.Win32.OpenFileDialog {Filter="SubRip 字幕|*.srt"};
            if(file.ShowDialog(Window)!=true)return;
            try{
                var cues=Subtitle.Parse(File.ReadAllText(file.FileName,new UTF8Encoding(false,true)));
                if(cues.All(c=>c.Start>=Doc.Length))throw new InvalidDataException("所有字幕都在当前时间线之外。");
                if(pair)cues=Subtitle.Pair(Doc.Subtitles,cues);
                Checkpoint();Doc.Subtitles=cues;Doc.ShowSubtitles=true;
                Changed();BuildInspector();Status("已导入 "+cues.Count+" 条字幕");
            }catch(Exception ex){Error(ex);}
        }

        void ExportSubtitles(){
            var file=new Microsoft.Win32.SaveFileDialog {Filter="SubRip 字幕|*.srt",FileName=Doc.Name+".srt",OverwritePrompt=true};
            if(file.ShowDialog(Window)!=true)return;
            try{
                string data=Subtitle.Format(Doc.Subtitles,Doc.Length);
                if(data.Length==0)throw new InvalidDataException("当前时间线没有字幕。");
                File.WriteAllText(file.FileName,data,new UTF8Encoding(true));
                Status("字幕已导出");
            }catch(Exception ex){Error(ex);}
        }

        void SubtitleInspector(){
            AddDictation();
            inspector.Children.Add(InspectorAction("folder",Doc.Subtitles.Count==0?"导入 SRT 字幕…":"替换 SRT 字幕…",()=>ImportSubtitles()));
            inspector.Children.Add(InspectorAction("plus","在播放头添加字幕",()=>{
                if(Doc.Length-position<.01)return;
                Checkpoint();
                Doc.Subtitles.Add(new Subtitle {Start=position,End=Math.Min(position+2,Doc.Length),Text="新字幕"});
                Doc.Subtitles.Sort((a,b)=>a.Start.CompareTo(b.Start));
                Changed();BuildInspector();
            }));
            Note("字幕按成片时间定位。支持双行文本，剪辑或变速后请核对时间。");
            if(Doc.Subtitles.Count==0)return;
            inspector.Children.Add(InspectorAction("folder","叠加第二语言 SRT…",()=>ImportSubtitles(true)));
            Toggle("在预览和视频中显示",Doc.ShowSubtitles,v=>Doc.ShowSubtitles=v);
            Slider("字号",14,68,Doc.SubtitleSize,"",v=>Doc.SubtitleSize=v);
            inspector.Children.Add(InspectorAction("export","导出 SRT 字幕…",ExportSubtitles));
            var select=new ComboBox {ItemsSource=Doc.Subtitles.Select(c=>UI.Time(c.Start)+" · "+c.Text.Split('\n')[0]).ToList(),
                SelectedIndex=Doc.Subtitles.FindLastIndex(c=>position>=c.Start&&position<c.End)};
            select.SelectionChanged+=(s,e)=>{
                if(select.SelectedIndex<0)return;
                Seek(Doc.Subtitles[select.SelectedIndex].Start);
                BuildInspector();
            };
            Section("字幕列表 · "+Doc.Subtitles.Count);inspector.Children.Add(select);
            if(select.SelectedIndex<0)return;
            var cue=Doc.Subtitles[select.SelectedIndex];
            var editor=new TextBox {Text=cue.Text,TextWrapping=TextWrapping.Wrap,AcceptsReturn=true,MinHeight=64,MaxLength=8192,
                Margin=new Thickness(0,10,0,8),Padding=new Thickness(8),VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
            editor.LostKeyboardFocus+=(s,e)=>{
                string value=editor.Text.Replace("\r\n","\n").Trim();
                if(value.Length>0&&value!=cue.Text&&Doc.Subtitles.Contains(cue)){Checkpoint();cue.Text=value;Changed();}
                else editor.Text=cue.Text;
            };
            inspector.Children.Add(editor);
            Number("开始 / 秒",cue.Start,v=>cue.Start=EditDocument.Clamp(v,0,Math.Max(0,cue.End-.01)));
            Number("结束 / 秒",cue.End,v=>cue.End=EditDocument.Clamp(v,cue.Start+.01,Doc.Length));
            inspector.Children.Add(InspectorAction("trash","删除字幕",()=>{Checkpoint();Doc.Subtitles.Remove(cue);Changed();BuildInspector();},true));
        }
    }
}
