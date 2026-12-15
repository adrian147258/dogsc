// One 48 kHz clock for the editor mix, M4A, caption input and MP4.
// All offsets are in output time. Padding each cut prevents a short track
// or a silent film from pulling the next clip forward.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using DogSC.Windows;

namespace DogSC.Replica {
    sealed class AudioTimeline {
        readonly StringBuilder graph=new StringBuilder(), extra=new StringBuilder();
        readonly Dictionary<string,int> ids=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
        readonly List<string> bed=new List<string>(), voice=new List<string>();
        int next,id;
        const string Format="aresample=48000,aformat=sample_fmts=fltp:channel_layouts=stereo";
        public string Inputs {get{return extra.ToString();}}
        public string Graph {get{return graph.ToString();}}
        static string N(double d){return Media.N(d);}
        static string Samples(double seconds){return Math.Round(seconds*48000).ToString(System.Globalization.CultureInfo.InvariantCulture);}
        int Input(string file) {
            int n;
            if(!ids.TryGetValue(file,out n)){
                n=next++;ids.Add(file,n);extra.Append(" -i "+Media.Q(file));
            }
            return n;
        }
        string Pad(string filter) {
            string output="[aud"+(id++)+"]";
            graph.Append(filter).Append(output).Append(";\n");return output;
        }
        string Timed(string file,int stream,double start,double end,double rate,double gain,double length){
            string filter="["+Input(file)+":a:"+stream+"]"+Format+",atrim=start="+N(start)+":end="+N(end)+
                ",asetpts=PTS-STARTPTS"+(rate==1?"":",atempo="+N(rate))+",volume="+N(gain);
            return Pad(filter+",apad,atrim=end_sample="+Samples(length));
        }
        string Silent(double length){
            return Pad("anullsrc=r=48000:cl=stereo,atrim=end_sample="+Samples(length)+",aformat=sample_fmts=fltp");
        }
        string Sum(List<string> tracks){
            if(tracks.Count==1)return tracks[0];
            return Pad(string.Join("",tracks)+"amix=inputs="+tracks.Count+":duration=longest:normalize=0");
        }
        string Join(List<string> tracks){
            if(tracks.Count==1)return tracks[0];
            return Pad(string.Join("",tracks)+"concat=n="+tracks.Count+":v=0:a=1");
        }
        public AudioTimeline(EditDocument doc,int first,int nextInput) {
            next=nextInput;
            // The static single-cut decoder is limited by both -ss and -t. A detached track can extend past that cut.
            var single=doc.Cuts.Count==1?doc.Cuts[0]:null;
            if(single==null||(single.Start==0&&single.Hold==0&&single.End>=doc.AssetOf(single).Duration))
                ids[primary(doc,single)]=first;
            var cuts=new List<string>();var mic=new List<string>();
            double offset=0;
            foreach(var c in doc.Cuts){
                var a=doc.AssetOf(c);
                double length=(Math.Round((offset+c.Length)*48000)-Math.Round(offset*48000))/48000;
                offset+=c.Length;
                bool active=a.Audio&&c.Hold==0&&!c.Muted&&c.Gain>0;
                bool split=doc.SeparateInputs&&c.Asset==null;
                cuts.Add(active?Timed(a.Path,split?2:0,c.Start,c.End,c.Speed,c.Gain*(split?doc.SystemGain:1),length):Silent(length));
                if(doc.SeparateInputs)
                    mic.Add(active&&split?Timed(a.Path,1,c.Start,c.End,c.Speed,c.Gain*doc.MicrophoneGain,length):Silent(length));
            }
            bed.Add(Join(cuts));
            if(mic.Count>0)voice.Add(Join(mic));
            foreach(var lane in doc.Lanes){
                if(!lane.Asset.Audio||lane.Muted||lane.Hold>0||lane.Start>=doc.Length||lane.Gain==0)continue;
                double duration=Math.Min(lane.Length,doc.Length-lane.Start);
                string source=Timed(lane.Asset.Path,0,lane.In,lane.End,lane.Speed,lane.Gain,duration);
                double fade=Math.Min(lane.Fade,duration/2);
                if(fade>0)source=Pad(source+"afade=t=in:d="+N(fade)+",afade=t=out:st="+N(duration-fade)+":d="+N(fade));
                (lane.Voice?voice:bed).Add(Pad(source+"adelay="+Samples(lane.Start)+"S:all=1,apad,atrim=end_sample="+Samples(doc.Length)));
            }
            string main=Sum(bed);
            if(voice.Count>0){
                string speaking=Sum(voice);
                if(doc.Duck){
                    graph.Append(speaking+"asplit=2[key][speech];\n");
                    // FFmpeg can drain an uneven final sidechain block before
                    // the last music packet. Feed both clocks equal-size chunks
                    // with a silent key tail, then trim to the project length.
                    string block="asetnsamples=n=1024:p=0";
                    string music=Pad(main+block);
                    string key=Pad("[key]apad=pad_len=8192,"+block);
                    main=Pad(music+key+"sidechaincompress=threshold=0.025:ratio=8:attack=15:release=350");
                    speaking="[speech]";
                }
                main=Sum(new List<string>{main,speaking});
            }
            graph.Append(main+(doc.Level?"dynaudnorm=f=150:g=7:p=0.90:m=5:b=1,":"")+
                "volume="+N(doc.Style.Volume)+",atrim=end_sample="+Samples(doc.Length)+"[mix]");
        }
        static string primary(EditDocument doc,Cut single){return single==null?doc.Source:doc.AssetOf(single).Path;}
    }
}
