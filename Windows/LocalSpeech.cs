// Installed desktop recognizers only. No microphone, cloud API or bundled models.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Speech.Recognition;
using System.Speech.Synthesis;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using DogSC.Windows;

namespace DogSC.Replica {
    static class LocalSpeech {
        internal static List<Subtitle> Recognize(RecognizerInfo language,string wave,double duration,CancellationToken token){
            var cues=new List<Subtitle>();
            using(var recognizer=new SpeechRecognitionEngine(language))
            using(var finished=new ManualResetEvent(false)){
                Exception failure=null;
                recognizer.SetInputToWaveFile(wave);
                recognizer.LoadGrammar(new DictationGrammar());
                recognizer.InitialSilenceTimeout=TimeSpan.Zero;
                recognizer.BabbleTimeout=TimeSpan.Zero;
                recognizer.SpeechRecognized+=(s,e)=>{
                    var result=e.Result;
                    if(result.Audio==null||string.IsNullOrWhiteSpace(result.Text))return;
                    double start=Math.Max(0,result.Audio.AudioPosition.TotalSeconds);
                    double end=Math.Min(duration,start+result.Audio.Duration.TotalSeconds);
                    if(end>start)cues.Add(new Subtitle{Text=result.Text.Trim(),Start=start,End=end});
                };
                recognizer.RecognizeCompleted+=(s,e)=>{failure=e.Error;finished.Set();};
                token.ThrowIfCancellationRequested();
                recognizer.RecognizeAsync(RecognizeMode.Multiple);
                using(token.Register(()=>{try{recognizer.RecognizeAsyncCancel();}catch(InvalidOperationException){}})){
                    if(!finished.WaitOne(TimeSpan.FromSeconds(Math.Min(86400,60+duration*4)))){
                        recognizer.RecognizeAsyncCancel();
                        throw new TimeoutException("本机听写超时，原字幕未更改。");
                    }
                }
                token.ThrowIfCancellationRequested();
                if(failure!=null)throw failure;
            }
            return cues.OrderBy(c=>c.Start).ToList();
        }
        internal static List<Subtitle> Generate(EditDocument doc,RecognizerInfo language,CancellationToken token){
            string wave=Path.Combine(Path.GetTempPath(),"dogsc-transcript-"+Guid.NewGuid().ToString("N")+".wav");
            try{
                StudioRenderer.Export(doc,wave,180,30,(x,s)=>{},token,null,new ExportSettings{AudioOnly=true,SpeechPcm=true});
                return Recognize(language,wave,doc.Length,token);
            }finally{if(File.Exists(wave))File.Delete(wave);}
        }

        // End-to-end hardware-free test using a matching installed local voice.
        // Missing language components remain explicitly unverified.
        public static void Test(){
            string log=Path.Combine(Media.Root,"bin","speech-results.txt");
            string folder=Path.Combine(Media.Root,"bin","speech",Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try {
                using(var synth=new SpeechSynthesizer()){
                    var languages=SpeechRecognitionEngine.InstalledRecognizers();
                    var voice=synth.GetInstalledVoices().Where(v=>v.Enabled).Select(v=>v.VoiceInfo)
                        .FirstOrDefault(v=>(v.Culture.TwoLetterISOLanguageName=="en"||v.Culture.TwoLetterISOLanguageName=="zh")&&
                            languages.Any(l=>l.Culture.Name==v.Culture.Name));
                    if(voice==null)throw new InvalidOperationException("未找到匹配的中文或英文离线听写引擎和系统语音。");
                    var info=languages.First(l=>l.Culture.Name==voice.Culture.Name);
                    string wave=Path.Combine(folder,"test.wav");
                    synth.SelectVoice(voice.Name);synth.SetOutputToWaveFile(wave);
                    string phrase=voice.Culture.TwoLetterISOLanguageName=="zh"?"今天的天气很好。欢迎使用视频编辑器。":"The weather is nice today. Welcome to the video editor.";
                    synth.Speak(phrase);synth.SetOutputToNull();
                    double length=ClipAsset.AudioFile(wave).Duration;
                    string video=Path.Combine(folder,"test.mp4");
                    StudioMedia.Run("-v error -f lavfi -i color=blue:s=320x180:r=30 -i "+Media.Q(wave)+
                        " -t "+Media.N(length)+" -c:v libx264 -preset ultrafast -c:a aac "+Media.Q(video),CancellationToken.None);
                    var doc=StudioMedia.Import(video);
                    var cues=Generate(doc,info,CancellationToken.None);
                    if(cues.Count==0||cues.Any(c=>c.Start<0||c.End>doc.Length||c.End<=c.Start))
                        throw new Exception("No timed dictation results.");
                    string text=Subtitle.Format(cues,doc.Length);
                    File.WriteAllText(Path.Combine(folder,"actual.srt"),text);
                    File.WriteAllText(log,"PASS timed local recognition, review accuracy separately.\nLanguage="+voice.Culture.Name+
                        "\nExpected="+phrase+"\nActual="+text+"\nArtifacts: "+folder);
                }
            }catch(Exception ex){File.WriteAllText(log,"FAIL or unavailable\n"+ex);Environment.ExitCode=1;}
        }
    }

    public partial class Studio {
        CancellationTokenSource speechWork;
        int revision;
        void AddDictation(){
            if(speechWork!=null){
                inspector.Children.Add(InspectorAction("close","取消本机听写",()=>{if(speechWork!=null)speechWork.Cancel();}));
                return;
            }
            Button choose=null;
            choose=UI.Button("本机离线听写…",()=>{
                try{
                    var list=SpeechRecognitionEngine.InstalledRecognizers();
                    if(list.Count==0){AppDialogs.Notice(Window,"没有可用的离线语言","请在 Windows 设置中检查语音识别语言包。");return;}
                    var menu=UI.PopupMenu(Window,choose);
                    foreach(var language in list){
                        var item=new MenuItem{Header=language.Culture.DisplayName+" · "+language.Name};
                        item.Click+=(s,e)=>StartDictation(language);
                        menu.Items.Add(item);
                    }
                    choose.ContextMenu=menu;menu.IsOpen=true;
                }catch(Exception ex){Error(ex);}
            });
            choose.IsEnabled=Doc.HasAudio;
            inspector.Children.Add(choose);
            Note("按最终混音听写，仅用已安装的 Windows 离线语言。生成后请校对。");
        }

        async void StartDictation(RecognizerInfo language){
            if(Doc==null||!Doc.HasAudio||speechWork!=null)return;
            if(Doc.Subtitles.Count>0){
                var dialog=new AppDialogWindow(Window,"替换当前字幕？","识别成功后可用 Ctrl+Z 恢复原字幕。",
                    new[]{new DialogAction("cancel","取消"),new DialogAction("replace","继续",true)});
                dialog.ShowDialog();if(dialog.Result!="replace")return;
            }
            Pause();var doc=Doc;var copy=doc.RenderSnapshot();int before=revision;
            var work=speechWork=new CancellationTokenSource();
            BuildInspector();Status("正在本机听写…");
            try{
                var cues=await Task.Run(()=>LocalSpeech.Generate(copy,language,work.Token));
                work.Token.ThrowIfCancellationRequested();
                if(doc!=Doc||before!=revision||closing){Status("工程已更改，保留当前字幕。");return;}
                if(cues.Count==0){Status("未识别到语音，保留当前字幕。");return;}
                Checkpoint();Doc.Subtitles=cues;Doc.ShowSubtitles=true;Changed();
                Status("已生成 "+cues.Count+" 条字幕 · 请校对");
            }catch(OperationCanceledException){if(!closing)Status("已取消听写");}
            catch(Exception ex){if(!closing)Error(ex);}
            finally{speechWork=null;work.Dispose();if(!closing&&tab=="字幕")BuildInspector();}
        }
    }
}
