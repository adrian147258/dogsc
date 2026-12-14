// Deterministic offline subset of DogSC HTML Motion. Parse once, store only
// typed geometry, colours and text. Never instantiate a web view or run JS.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;

namespace DogSC.Replica {
    public partial class EditDocument {
        public List<MotionTitle> Titles=new List<MotionTitle>();
    }

    public sealed class MotionTitle {
        public string Text="输入标题",Foreground="#FFFFFF",Background="#18594F",Easing="smooth";
        public double Start,End=3,Entrance=.6,Exit=.2,Left=.07,Top=.72,Width=.40,Height=.14;
        public double FromX=.01,FromY=.78,FromAlpha,Alpha=1,Radius=18,FontSize=40;
        internal MotionTitle Copy(){return (MotionTitle)MemberwiseClone();}
        internal void Validate(){
            if(string.IsNullOrWhiteSpace(Text)||Text.Length>1024||!ColorValue(Foreground)||!ColorValue(Background)||
                new[]{Start,End,Entrance,Exit,Left,Top,Width,Height,FromX,FromY,Alpha,FromAlpha,Radius,FontSize}.Any(x=>!EditDocument.Finite(x))||
                Start<0||End<=Start||End>36000000||Entrance<0||Exit<0||Entrance>3600||Exit>3600||
                Width<.01||Width>1||Height<.01||Height>1||FontSize<4||FontSize>360||Radius<0||Radius>500||
                new[]{Left,Top,FromX,FromY}.Any(x=>x< -1||x>1)||Alpha<0||Alpha>1||FromAlpha<0||FromAlpha>1)
                throw new InvalidDataException("动效文字、时间、尺寸或颜色无效。");
        }
        static bool ColorValue(string value){return value=="transparent"||Regex.IsMatch(value??"","^#[0-9A-Fa-f]{6}$");}
        static Color Paint(string value,double alpha){
            return value=="transparent"?Color.Transparent:Color.FromArgb((int)Math.Round(255*alpha),ColorTranslator.FromHtml(value));
        }
        double Fraction(double at){
            return Entrance<=0?1:MotionEvaluator.Ease((at-Start)/Entrance,Easing);
        }
        internal RectangleF Bounds(double time,float w,float h){
            double f=Fraction(time);
            return new RectangleF((float)(w*(FromX+(Left-FromX)*f)),(float)(h*(FromY+(Top-FromY)*f)),
                (float)(w*Width),(float)(h*Height));
        }
        internal void Draw(Graphics g,double time,int w,int h){
            if(time<Start||time>=End)return;
            double a=(FromAlpha+(Alpha-FromAlpha)*Fraction(time))*(Exit==0?1:Math.Min(1,(End-time)/Exit));
            float unit=Math.Min(w,h)/720f;
            var box=Bounds(time,w,h);
            using(var fill=new SolidBrush(Paint(Background,a)))
            using(var ink=new SolidBrush(Paint(Foreground,a)))
            using(var round=StudioRenderer.Round(box,Math.Min((float)Radius*unit,Math.Min(box.Width,box.Height)/2)))
            using(var font=new Font("Microsoft YaHei UI",Math.Max(1,(float)FontSize*unit),FontStyle.Bold,GraphicsUnit.Pixel))
            using(var format=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter}){
                g.FillPath(fill,round);g.DrawString(Text,font,ink,box,format);
            }
        }

        static InvalidDataException Unsupported(){
            return new InvalidDataException("此 HTML 超出本机文字动效子集。仅支持内联样式、文字、JSON 参数和 from/to 关键帧。");
        }
        static double Number(string value,string suffix){
            if(!value.EndsWith(suffix,StringComparison.Ordinal))throw Unsupported();
            double number;
            if(!double.TryParse(value.Substring(0,value.Length-suffix.Length),NumberStyles.Float,CultureInfo.InvariantCulture,out number)||
                !EditDocument.Finite(number))throw Unsupported();
            return suffix=="%"?number*.01:number;
        }
        static Dictionary<string,string> Style(string raw,Dictionary<string,string> parameters){
            var result=new Dictionary<string,string>();
            foreach(var part in raw.Split(';')){
                if(part.Trim().Length==0)continue;
                var item=part.Split(':');if(item.Length!=2)throw Unsupported();
                string value=item[1].Trim();
                var m=Regex.Match(value,@"^var\(--([\w-]+)\)$");
                if(m.Success&&!parameters.TryGetValue(m.Groups[1].Value,out value))throw Unsupported();
                result[item[0].Trim()]=value;
            }
            return result;
        }
        void Apply(Dictionary<string,string> style,bool initial) {
            foreach(var pair in style){
                string value=pair.Value;
                switch(pair.Key){
                    case "left":if(initial)FromX=Number(value,"%");else Left=Number(value,"%");break;
                    case "top":if(initial)FromY=Number(value,"%");else Top=Number(value,"%");break;
                    case "opacity":if(initial)FromAlpha=Number(value,"");else Alpha=Number(value,"");break;
                    default:throw Unsupported();
                }
            }
        }
        public static List<MotionTitle> Import(string html,double at){
            if(html==null||html.Length>262144)throw Unsupported();
            var xml=new XmlDocument {XmlResolver=null};
            var settings=new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=262144};
            using(var reader=XmlReader.Create(new StringReader(html),settings))xml.Load(reader);
            var paramsMap=new Dictionary<string,string>();
            var keyframes=new Dictionary<string,string[]>();
            var titles=new List<MotionTitle>();
            double duration=3;
            foreach(XmlElement el in xml.SelectNodes("//*")){
                foreach(XmlAttribute attr in el.Attributes)
                    if(!new[]{"id","type","content","name","data-param","style","lang","charset"}.Contains(attr.Name))throw Unsupported();
                switch(el.Name){
                    case "html":case "body":case "head":case "title":break;
                    case "meta":
                        if(el.GetAttribute("name")=="dogsc-duration")duration=Number(el.GetAttribute("content"),"");
                        else if(el.GetAttribute("charset")=="")throw Unsupported();
                        break;
                    case "script":
                        if(el.GetAttribute("id")!="dogsc-params"||el.GetAttribute("type")!="application/json")throw Unsupported();
                        paramsMap=EditDocument.Serializer().Deserialize<Dictionary<string,string>>(el.InnerText);
                        if(paramsMap==null||paramsMap.Count>128)throw Unsupported();
                        break;
                    case "style":
                        string css=el.InnerText.Trim();
                        var pattern=new Regex(@"\G\s*@keyframes\s+([\w-]+)\s*\{\s*(?:from|0%)\s*\{([^{}]*)\}\s*(?:to|100%)\s*\{([^{}]*)\}\s*\}",
                            RegexOptions.None,TimeSpan.FromMilliseconds(250));
                        for(int i=0;i<css.Length;){
                            var match=pattern.Match(css,i);if(!match.Success)throw Unsupported();
                            keyframes.Add(match.Groups[1].Value,new[]{match.Groups[2].Value,match.Groups[3].Value});
                            i+=match.Length;
                        }
                        break;
                    case "div":case "p":case "h1":case "span":
                        if(el.SelectSingleNode("*")!=null)throw Unsupported();
                        break;
                    default:throw Unsupported();
                }
            }
            foreach(XmlElement el in xml.SelectNodes("//div|//p|//h1|//span")){
                if(titles.Count>=32)throw Unsupported();
                var title=new MotionTitle{Text=el.InnerText.Trim(),Start=at,End=at+duration,Exit=0,Entrance=0,Top=0,Left=0,Background="transparent"};
                string param=el.GetAttribute("data-param");
                if(param!=""&&!paramsMap.TryGetValue(param,out title.Text))throw Unsupported();
                var style=Style(el.GetAttribute("style"),paramsMap);
                string animation=null;
                foreach(var pair in style){
                    string value=pair.Value;
                    switch(pair.Key){
                        case "position":if(value!="absolute")throw Unsupported();break;
                        case "width":title.Width=Number(value,"%");break;
                        case "height":title.Height=Number(value,"%");break;
                        case "font-size":title.FontSize=Number(value,"px");break;
                        case "border-radius":title.Radius=Number(value,"px");break;
                        case "background":case "background-color":title.Background=value;break;
                        case "color":title.Foreground=value;break;
                        case "animation":animation=value;break;
                        default:title.Apply(new Dictionary<string,string>{{pair.Key,value}},false);break;
                    }
                }
                title.FromAlpha=title.Alpha;title.FromX=title.Left;title.FromY=title.Top;
                if(animation!=null){
                    string[] fields=Regex.Split(animation,@"\s+"),keys;
                    if(fields.Length<2||!keyframes.TryGetValue(fields[0],out keys)||
                        fields.Skip(2).Any(k=>k!="linear"&&k!="ease-in-out"&&k!="both"&&k!="forwards"))throw Unsupported();
                    title.Entrance=Number(fields[1],"s");title.Easing=fields.Contains("linear")?"linear":"smooth";
                    title.Apply(Style(keys[0],paramsMap),true);title.Apply(Style(keys[1],paramsMap),false);
                }
                title.Validate();titles.Add(title);
            }
            if(titles.Count==0)throw Unsupported();return titles;
        }
    }
}
