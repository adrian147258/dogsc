using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace DogSC.Replica {
    public sealed class Subtitle {
        public string Text;
        public double Start,End;
        internal Subtitle Copy(){return (Subtitle)MemberwiseClone();}

        static double Seconds(string timestamp) {
            var parts=timestamp.Split(':',',','.');
            int h=int.Parse(parts[0]),m=int.Parse(parts[1]),s=int.Parse(parts[2]),ms=int.Parse(parts[3]);
            if(m>=60||s>=60)throw new FormatException("SRT 时间码超出范围。");
            return h*3600+m*60+s+ms*.001;
        }

        static string Timestamp(double time) {
            var span=TimeSpan.FromMilliseconds(Math.Round(time*1000));
            return ((int)span.TotalHours).ToString("D2",CultureInfo.InvariantCulture)+span.ToString(@"\:mm\:ss\,fff",CultureInfo.InvariantCulture);
        }

        internal static List<Subtitle> Parse(string file) {
            var result=new List<Subtitle>();
            string input=file.TrimStart('\uFEFF').Replace("\r\n","\n").Replace('\r','\n').Trim();
            const string time=@"([0-9]{1,4}:[0-9]{2}:[0-9]{2}[,.][0-9]{3})";
            foreach(var block in Regex.Split(input,@"\n[ \t]*\n+")){
                var lines=block.Split('\n');
                int row=Regex.IsMatch(lines[0].Trim(),@"^\d+$")?1:0;
                if(lines.Length<row+2)throw new FormatException("SRT 条目缺少时间或正文。");
                var m=Regex.Match(lines[row],@"^\s*"+time+@"\s*-->\s*"+time+@"\s*$");
                if(!m.Success)throw new FormatException("无法解析 SRT 时间码。");
                var cue=new Subtitle {Start=Seconds(m.Groups[1].Value),End=Seconds(m.Groups[2].Value),
                    Text=string.Join("\n",lines.Skip(row+1)).Trim()};
                cue.Validate();result.Add(cue);
            }
            return result.OrderBy(c=>c.Start).ToList();
        }

        internal void Validate(){
            if(!EditDocument.Finite(Start)||!EditDocument.Finite(End)||Start<0||End<=Start||End>=36000000||
                string.IsNullOrWhiteSpace(Text)||Text.Length>8192)
                throw new InvalidDataException("字幕时间或正文无效。");
        }

        internal static string Format(IEnumerable<Subtitle> cues,double length) {
            var output=new StringBuilder();int number=0;
            foreach(var c in cues.Where(c=>c.Start<length).OrderBy(c=>c.Start)){
                var start=Timestamp(c.Start);var end=Timestamp(Math.Min(length,c.End));
                if(start==end)continue;
                output.AppendLine((++number).ToString(CultureInfo.InvariantCulture));
                output.AppendLine(start+" --> "+end).AppendLine(c.Text).AppendLine();
            }
            return output.ToString();
        }

        internal static void Render(Graphics g,EditDocument doc,double time,int w,int h){
            if(!doc.ShowSubtitles||doc.Subtitles.Count==0)return;
            string text=string.Join("\n",doc.Subtitles.Where(c=>time>=c.Start&&time<c.End).Select(c=>c.Text));
            if(text.Length==0)return;
            float unit=Math.Min(w,h)/720f;
            using(var font=new Font("Microsoft YaHei UI",Math.Max(1,(float)doc.SubtitleSize*unit),FontStyle.Bold,GraphicsUnit.Pixel))
            using(var format=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
            using(var background=new SolidBrush(Color.FromArgb(174,15,16,18))){
                var size=g.MeasureString(text,font,Math.Max(1,(int)(w*.86)),format);
                float height=Math.Min(h*.8f,size.Height+12*unit),width=Math.Min(w*.92f,size.Width+28*unit);
                var box=new RectangleF((w-width)/2,h*.92f-height,width,height);
                using(var path=StudioRenderer.Round(box,8*unit))g.FillPath(background,path);
                g.DrawString(text,font,Brushes.White,box,format);
            }
        }
    }
}
