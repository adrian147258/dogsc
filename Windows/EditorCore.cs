using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using DogSC.Windows;

namespace DogSC.Replica {
 public class Zoom { public bool Push;public SpatialFocus Focus;internal Zoom Copy(){var c=(Zoom)MemberwiseClone();if(Focus!=null)c.Focus=Focus.Copy();return c;} public double Start; public double End; public double Scale=1.6; public double X=.5; public double Y=.5; public bool Automatic; public double Transition=.7; public string Easing="spring"; }
 public class Appearance { internal Appearance Copy(){return (Appearance)MemberwiseClone();}
  public string Ratio="16:9"; public string Background="dots"; public string ImagePath="";
  public string ColorA="#F5F6F7"; public string ColorB="#F5F6F7";
  public double Left,Right,Top,Bottom;
  public double CropWidth {get{return 1-Left-Right;}}
  public double CropHeight {get{return 1-Top-Bottom;}}
  public double Padding=70; public double Radius=16; public double Shadow=25; public double Border=0;
  public double Scale=1; public double X=.5; public double Y=.5; public string Frame="window";
  public bool AutoZoom=true; public bool Follow=true; public double ZoomScale=1.6;
  public double Volume=1; public double Opening=0;
 }
 public partial class EditDocument {
  public string Format="dogsc-windows-editor"; public int Version=2; public string Name="未命名项目";
  public string Source; public int Width; public int Height; public double Duration; public bool Audio;public double FrameRate=30;
  public List<Subtitle> Subtitles=new List<Subtitle>();
  public bool ShowSubtitles=true;
  public double SubtitleSize=28;
  public CameraLayout Camera=new CameraLayout();
  public Appearance Style=new Appearance(); public List<Cut> Cuts=new List<Cut>();public bool IndependentCursor=false;public CursorSettings Cursor=new CursorSettings();public List<OverlayClip> Overlays=new List<OverlayClip>();
  public List<RecordingMarker> Markers=new List<RecordingMarker>();
  public List<PointerSample> Pointer=new List<PointerSample>(); public List<Zoom> Zooms=new List<Zoom>();
  public ScreenMotionState ScreenBase;public List<ScreenMotionClip> ScreenMotions=new List<ScreenMotionClip>();
  public double Length { get { return Cuts.Sum(c=>c.Length); } }
  public static JavaScriptSerializer Serializer() { return new JavaScriptSerializer { MaxJsonLength=int.MaxValue }; }
  // Pointer samples and embedded image strings are immutable after capture.
  // Copy editable state without JSON/base64 round-trips on the dispatcher.
  public EditDocument RenderSnapshot() {
   var result=(EditDocument)MemberwiseClone();
   result.Titles=Titles.Select(t=>t.Copy()).ToList();
   result.Lanes=Lanes.Select(l=>l.Copy()).ToList();
   result.Subtitles=Subtitles.Select(c=>c.Copy()).ToList();
   result.Camera=Camera.Copy();result.Style=Style.Copy();result.Cursor=Cursor.Copy();
   result.Cuts=Cuts.Select(c=>c.Copy()).ToList();
   result.Zooms=Zooms.Select(z=>z.Copy()).ToList();
   result.ScreenBase=ScreenBase==null?null:ScreenBase.Copy();
   result.ScreenMotions=ScreenMotions.Select(c=>c.Copy()).ToList();
   result.Overlays=Overlays.Select(o=>o.Copy()).ToList();
   return result;
  }
  public string Serialize() { if(MixPreview||Titles.Count!=0||Style.Background=="flow"||Zooms.Any(z=>z.Push))Version=3;return Serializer().Serialize(this); }
  public static EditDocument Deserialize(string text) { return Serializer().Deserialize<EditDocument>(text); }
  public void Save(string path) {
   string pending=path+".tmp"; File.WriteAllText(pending,Serialize(),new UTF8Encoding(false));
   if(File.Exists(path)) File.Replace(pending,path,null); else File.Move(pending,path);
  }
  public void Validate() {
   if(Format!="dogsc-windows-editor"||(Version!=2&&Version!=3)||!File.Exists(Source)||Width<2||Height<2||!Finite(Duration)||Duration<=0||Style==null||Cuts==null||Cuts.Count==0||Pointer==null||Zooms==null) throw new Exception("项目不完整、版本不支持，或找不到视频素材。");
   if(!Finite(FrameRate)||FrameRate<=0||FrameRate>240)FrameRate=30;
   ValidateTimeline();
   if(Titles==null)Titles=new List<MotionTitle>();foreach(var t in Titles)t.Validate();
   if(Pointer.Any(p=>!Finite(p.Time)||!Finite(p.X)||!Finite(p.Y)))throw new Exception("鼠标轨迹无效。");
   if(Zooms.Any(z=>!Finite(z.Start)||!Finite(z.End)||!Finite(z.Scale)||!Finite(z.X)||!Finite(z.Y)||!Finite(z.Transition)||z.End<=z.Start||z.Start<0||z.Scale<1||z.Scale>3||z.Transition<.05||z.Transition>5))throw new Exception("运镜参数无效。");
   foreach(var z in Zooms)if(z.Focus!=null)z.Focus.Validate();
   if(new[]{Style.Left,Style.Right,Style.Top,Style.Bottom}.Any(v=>!Finite(v)||v<0)||Style.CropWidth<.019999||Style.CropHeight<.019999)throw new Exception("裁切范围无效。");
   double[] values={Style.Padding,Style.Radius,Style.Shadow,Style.Border,Style.Scale,Style.X,Style.Y,Style.Volume,Style.ZoomScale,Style.Opening};
   if(values.Any(v=>!Finite(v)))throw new Exception("画面参数无效。");
   Style.Padding=Clamp(Style.Padding,0,180);Style.Radius=Clamp(Style.Radius,0,80);Style.Scale=Clamp(Style.Scale,.5,1.5);Style.X=Clamp(Style.X,0,1);Style.Y=Clamp(Style.Y,0,1);Style.Volume=Clamp(Style.Volume,0,1);Style.ZoomScale=Clamp(Style.ZoomScale,1,3);
   if(Subtitles==null)Subtitles=new List<Subtitle>();
   foreach(var cue in Subtitles)cue.Validate();
   SubtitleSize=Finite(SubtitleSize)?Clamp(SubtitleSize,14,68):28;
   if(Camera==null)Camera=new CameraLayout();Camera.Validate();RecordingMarker.Validate(this);EffectModels.Validate(this);ScreenMotionModels.Validate(this);
  }
  public static bool Finite(double n) {return !double.IsNaN(n)&&!double.IsInfinity(n);}
  public static double Clamp(double n,double lo,double hi) {return Math.Max(lo,Math.Min(hi,n));}
  public double SourceTime(double time,out int index) { double offset=0;index=0;foreach(var c in Cuts){if(time<offset+c.Length||index==Cuts.Count-1)return c.At(time-offset);offset+=c.Length;index++;}return 0; }
  public List<PointerSample> TimelinePointer() {
   var result=new List<PointerSample>(); double offset=0;
   int segment=0;foreach(var cut in Cuts){
    if(cut.Asset!=null){
     result.Add(new PointerSample{Time=offset,Visible=false,Segment=segment*100000});
     offset+=cut.Length;segment++;continue;
    }
    var prior=Pointer.LastOrDefault(p=>p.Time<=cut.Start);if(prior!=null)result.Add(new PointerSample {Time=offset,X=prior.X,Y=prior.Y,Visible=prior.Visible,CursorKind=prior.CursorKind,Segment=segment*100000+prior.Segment});if(cut.Hold<=0)foreach(var p in Pointer.Where(p=>p.Time>=cut.Start&&p.Time<cut.End)) result.Add(new PointerSample {Time=offset+(p.Time-cut.Start)/cut.Speed,X=p.X,Y=p.Y,Click=p.Click,Visible=p.Visible,CursorKind=p.CursorKind,Segment=segment*100000+p.Segment});offset+=cut.Length;segment++;}
   return result.OrderBy(p=>p.Time).ToList();
  }
  public void GenerateZooms() {
   Zooms.RemoveAll(z=>z.Automatic);var events=TimelinePointer().Where(p=>p.Visible).ToList();var clicks=events.Where(p=>p.Click).ToList();int index=0;
   // Port of the current planner's temporal grouping, lead time, hold extension,
   // and connected envelopes (RecorderCore/AutoZoomPlanner.swift).
   while(index<clicks.Count) {
    var first=clicks[index];var last=first;index++;
    while(index<clicks.Count&&clicks[index].Time-last.Time<=1.4)last=clicks[index++];
    double start=Math.Max(0,first.Time-.7*.18),hold=Math.Max(last.Time+.9,start+.7);
    double activity=last.Time;PointerSample previous=last;
    foreach(var p in events.Where(p=>p.Time>last.Time)) {
     if(p.Time-activity>1.4)break;
     if(p.Click||Math.Abs(p.X-previous.X)+Math.Abs(p.Y-previous.Y)>.001){activity=p.Time;previous=p;}
    }
    hold=Math.Max(hold,activity+.55);if(index<clicks.Count)hold=Math.Min(hold,Math.Max(start+.1,clicks[index].Time-.126));
    var z=new Zoom {Start=start,End=Math.Min(Length,hold+.7),X=Clamp(first.X,.12,.88),Y=Clamp(first.Y,.12,.88),Automatic=true,Scale=Style.ZoomScale};
    if(z.End-z.Start>.02)Zooms.Add(z);
   }
   Zooms=Zooms.OrderBy(z=>z.Start).ToList();
  }
 }
 public class Pose { public double Zoom=1,ZoomX=1,ZoomY=1,X=.5,Y=.5; public double Opacity=1; public double OpeningScale=1; }
 public partial class MotionEvaluator {
  readonly EditDocument doc; readonly List<PointerSample> pointers;readonly PointerSample[] clicks;readonly StableFollow follow;
  public MotionEvaluator(EditDocument d){doc=d;pointers=d.TimelinePointer();clicks=pointers.Where(p=>p.Click&&p.Visible).ToArray();if(d.Style!=null&&d.Style.AutoZoom&&d.Style.Follow&&d.Zooms!=null&&d.Zooms.Any(z=>z.Automatic))follow=new StableFollow(pointers);}
  public static double Ease(double t,string easing){t=EditDocument.Clamp(t,0,1);if(t==0||t==1)return t;if(easing=="linear")return t;if(easing=="smooth")return t*t*(3-2*t);
   // RecorderCore/ZoomAnimation.swift springProgress, original MotionStyle defaults.
   const double mass=2.4,stiffness=210,damping=42;double omega=Math.Sqrt(stiffness/mass),zeta=Math.Min(damping/(2*Math.Sqrt(stiffness*mass)),.9999),wd=omega*Math.Sqrt(1-zeta*zeta);
   Func<double,double> response=s=>1-Math.Exp(-zeta*omega*s)*(Math.Cos(wd*s)+zeta*omega/wd*Math.Sin(wd*s));return EditDocument.Clamp(response(t*.72)/response(.72),0,1);
  }
  public Pose At(double t) {
   var pose=new Pose();bool sourceAnchor=false;
   foreach(var z in doc.Zooms){if(t<z.Start||t>z.End||(z.Automatic&&!doc.Style.AutoZoom))continue;
    double transition=Math.Min(z.Transition,(z.End-z.Start)/2);
    double v=t<z.Start+transition?Ease((t-z.Start)/transition,z.Easing):t>z.End-transition?1-Ease((t-z.End+transition)/transition,z.Easing):1;
    if(z.Push&&!z.Automatic)v=Ease((t-z.Start)/(z.End-z.Start),"smooth");
    double scale=1+(z.Scale-1)*v;if(scale<pose.Zoom)continue;pose.Zoom=scale;sourceAnchor=z.Automatic;pose.X=z.X;pose.Y=z.Y;
    if(z.Automatic&&doc.Style.Follow&&pointers.Count>0){
     double x,y;if(follow!=null&&follow.At(t,out x,out y)){pose.X=x;pose.Y=y;}
    }
   }
   var a=doc.Style;pose.ZoomX=pose.Zoom/a.CropWidth;pose.ZoomY=pose.Zoom/a.CropHeight;
   if(!sourceAnchor){pose.X=a.Left+pose.X*a.CropWidth;pose.Y=a.Top+pose.Y*a.CropHeight;}
   pose.X=EditDocument.Clamp(pose.X,a.Left+.5/pose.ZoomX,1-a.Right-.5/pose.ZoomX);
   pose.Y=EditDocument.Clamp(pose.Y,a.Top+.5/pose.ZoomY,1-a.Bottom-.5/pose.ZoomY);
   if(doc.Style.Opening>0&&t<doc.Style.Opening){double f=EditDocument.Clamp(t/doc.Style.Opening,0,1);f=f*f*(3-2*f);pose.Opacity=f;pose.OpeningScale=.92+.08*f;}
   return pose;
  }
 }
 public class SceneLayout {
  public RectangleF Frame; public RectangleF Video; public float Radius; public float Header;
  public static double Aspect(EditDocument d){switch(d.Style.Ratio){case "1:1":return 1;case "9:16":return 9.0/16;case "4:3":return 4.0/3;case "适应":return d.Width*d.Style.CropWidth/(d.Height*d.Style.CropHeight);default:return 16.0/9;}}
  public static int[] OutputSize(EditDocument d,int shortEdge){double ratio=Aspect(d);return ratio>=1?new[]{(int)Math.Round(shortEdge*ratio/2)*2,shortEdge}:new[]{shortEdge,(int)Math.Round(shortEdge/ratio/2)*2};}
  public static SceneLayout Make(EditDocument d,int width,int height,Pose p) {
   double unit=Math.Min(width,height)/720.0,pad=d.Style.Padding*unit;
   double availableW=Math.Max(16,width-pad*2),availableH=Math.Max(16,height-pad*2),header=d.Style.Frame=="none"?0:24*unit;
   double ratio=d.Width*d.Style.CropWidth/(d.Height*d.Style.CropHeight);double h=Math.Min(availableH-header,availableW/ratio),w=h*ratio;
   double scale=d.Style.Scale*p.OpeningScale;w*=scale;h*=scale;header*=scale;
   double x=(width-w)*d.Style.X,y=(height-h-header)*d.Style.Y;
   return new SceneLayout {Frame=new RectangleF((float)x,(float)y,(float)w,(float)(h+header)),Video=new RectangleF((float)x,(float)(y+header),(float)w,(float)h),Radius=(float)(d.Style.Radius*unit),Header=(float)header};
  }
 }
 static class StudioMedia {
  public static EditDocument Import(string path) {
   using(var p=Media.Start("ffprobe","-v error -show_entries stream=codec_type,width,height,avg_frame_rate:format=duration -of json "+Media.Q(path),true)) {
    var err=p.StandardError.ReadToEndAsync();string text=p.StandardOutput.ReadToEnd();p.WaitForExit();if(p.ExitCode!=0)throw new Exception(err.Result);
    var json=EditDocument.Serializer().Deserialize<Dictionary<string,object>>(text);var streams=(System.Collections.ArrayList)json["streams"];
    var video=streams.Cast<Dictionary<string,object>>().FirstOrDefault(s=>(string)s["codec_type"]=="video");if(video==null)throw new Exception("文件中没有视频轨道。");
    var format=(Dictionary<string,object>)json["format"];double duration=double.Parse(format["duration"].ToString(),CultureInfo.InvariantCulture);
    var d=new EditDocument {Source=Path.GetFullPath(path),Name=Path.GetFileNameWithoutExtension(path),Width=Convert.ToInt32(video["width"]),Height=Convert.ToInt32(video["height"]),Duration=duration,Audio=streams.Cast<Dictionary<string,object>>().Any(s=>(string)s["codec_type"]=="audio")};
    object rate;if(video.TryGetValue("avg_frame_rate",out rate)){var parts=rate.ToString().Split('/');double numerator,denominator;if(parts.Length==2&&double.TryParse(parts[0],NumberStyles.Float,CultureInfo.InvariantCulture,out numerator)&&double.TryParse(parts[1],NumberStyles.Float,CultureInfo.InvariantCulture,out denominator)&&denominator>0&&numerator>0)d.FrameRate=numerator/denominator;}
    d.Cuts.Add(new Cut {Start=0,End=duration});return d;
   }
  }
  public static void Run(string args,CancellationToken token) {
   using(var p=Media.Start("ffmpeg",args,false))using(token.Register(()=>{try{p.Kill();}catch{}})) {var errors=p.StandardError.ReadToEndAsync();p.StandardInput.Close();p.WaitForExit();token.ThrowIfCancellationRequested();if(p.ExitCode!=0)throw new Exception(errors.Result);}
  }
  public static byte[] Frame(string path,double time,int width,CancellationToken token=default(CancellationToken),int height=0) {
   token.ThrowIfCancellationRequested();using(var p=Media.Start("ffmpeg","-v error -threads 2 -filter_threads 1 -ss "+Media.N(Math.Max(0,time))+" -i "+Media.Q(path)+" -frames:v 1 -vf "+(height>0?MediaDecode.Fit(width,height):"scale="+width+":-2")+" -threads 1 -f image2pipe -vcodec png pipe:1",true))using(token.Register(()=>{try{if(!p.HasExited)p.Kill();}catch{}})) {
    var errors=p.StandardError.ReadToEndAsync();using(var ms=new MemoryStream()){p.StandardOutput.BaseStream.CopyTo(ms);p.WaitForExit();token.ThrowIfCancellationRequested();if(p.ExitCode!=0)throw new Exception(errors.Result);return ms.ToArray();}
   }
  }
 }
 static partial class StudioRenderer {
  sealed class ShadowCache:IDisposable {
   Bitmap layer;RectangleF previous;float radius,unit;double strength,opacity;bool seen;
   public bool Draw(Graphics target,RectangleF frame,float corner,float scale,double shadow,double alpha,int width,int height){bool same=seen&&previous==frame&&radius==corner&&unit==scale&&strength==shadow&&opacity==alpha;if(!same){if(layer!=null){layer.Dispose();layer=null;}previous=frame;radius=corner;unit=scale;strength=shadow;opacity=alpha;seen=true;return false;}if(layer==null){layer=new Bitmap(width,height,PixelFormat.Format32bppArgb);using(var g=Graphics.FromImage(layer)){g.SmoothingMode=target.SmoothingMode;DrawShadow(g,frame,corner,scale,shadow,alpha);}}target.DrawImageUnscaled(layer,0,0);return true;}
   public void Dispose(){if(layer!=null)layer.Dispose();}
  }
  static void DrawShadow(Graphics g,RectangleF frame,float radius,float unit,double shadow,double opacity){for(int i=10;i>=1;i--){var r=frame;float spread=i*unit*1.2f;r.Inflate(spread,spread);r.Y+=5*unit;using(var path=Round(r,radius+spread))using(var b=new SolidBrush(Color.FromArgb((int)(shadow*.13*opacity),0,0,0)))g.FillPath(b,path);}}
  public static GraphicsPath Round(RectangleF r,float radius) {if(radius<.1){var p=new GraphicsPath();p.AddRectangle(r);return p;}return Renderer.Rounded(r,Math.Min(radius,Math.Min(r.Width,r.Height)/2));}
  public static Color ColorOf(string hex){try{return ColorTranslator.FromHtml(hex);}catch{return Color.White;}}
  static void DrawBackground(Graphics g,EditDocument doc,int width,int height,Image wallpaper){
   var a=doc.Style;g.Clear(ColorOf(a.ColorA));
   if(a.Background=="gradient")using(var brush=new LinearGradientBrush(new Rectangle(0,0,width,height),ColorOf(a.ColorA),ColorOf(a.ColorB),45))g.FillRectangle(brush,0,0,width,height);
   else if(a.Background=="image"&&wallpaper!=null){double s=Math.Max((double)width/wallpaper.Width,(double)height/wallpaper.Height);g.DrawImage(wallpaper,new RectangleF((float)((width-wallpaper.Width*s)/2),(float)((height-wallpaper.Height*s)/2),(float)(wallpaper.Width*s),(float)(wallpaper.Height*s)));}
   if(a.Background=="dots"){float step=Math.Max(8,width/80f);using(var dot=new SolidBrush(Color.FromArgb(48,80,85,88)))for(float x=step/2;x<width;x+=step)for(float y=step/2;y<height;y+=step)g.FillEllipse(dot,x,y,1.2f,1.2f);}
  }
  internal sealed class SceneCache:IDisposable {
   readonly Bitmap background;readonly ShadowCache shadow=new ShadowCache();
   public SceneCache(EditDocument doc,int width,int height,Image wallpaper){background=new Bitmap(width,height,PixelFormat.Format32bppArgb);using(var g=Graphics.FromImage(background)){g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.SmoothingMode=SmoothingMode.AntiAlias;DrawBackground(g,doc,width,height,wallpaper);}}
   public void Render(Graphics g,Bitmap frame,EditDocument doc,MotionEvaluator motion,double time,int width,int height,Image wallpaper,Bitmap canvas){DrawCore(g,frame,doc,motion,time,width,height,wallpaper,canvas,background,shadow);}
   public void Dispose(){shadow.Dispose();background.Dispose();}
  }
  public static void Draw(Graphics g,Bitmap frame,EditDocument doc,MotionEvaluator motion,double time,int width,int height,Image wallpaper,Bitmap canvas=null){DrawCore(g,frame,doc,motion,time,width,height,wallpaper,canvas,null,null);}
  static void DrawCore(Graphics g,Bitmap frame,EditDocument doc,MotionEvaluator motion,double time,int width,int height,Image wallpaper,Bitmap canvas,Bitmap background,ShadowCache shadowCache) {
   var a=doc.Style;
   if(a.Background=="flow"){
    float angle=(float)(45+90*Math.Sin(Math.PI*time/6));
    using(var brush=new LinearGradientBrush(new Rectangle(0,0,width,height),ColorOf(a.ColorA),ColorOf(a.ColorB),angle))g.FillRectangle(brush,0,0,width,height);
   }else if(background==null)DrawBackground(g,doc,width,height,wallpaper);else g.DrawImageUnscaled(background,0,0);
   var pose=motion.At(time);pose.Opacity*=1-EffectRenderer.Suppression(doc,time);var layout=SceneLayout.Make(doc,width,height,pose);float unit=Math.Min(width,height)/720f;
   var projection=new ScreenProjection(layout.Frame,ScreenMotionModels.At(doc,time),width,height);
   if(projection.Identity(layout.Frame)){DrawScreen(g,frame,doc,motion,time,width,height,pose,layout,shadowCache);EffectRenderer.Spotlights(g,doc,time,layout,pose,width,height);}
   else {var r=layout.Frame;float expansion=(16+(float)a.Border)*unit;r.Inflate(expansion,expansion);var bounds=Rectangle.FromLTRB((int)Math.Floor(r.Left),(int)Math.Floor(r.Top),(int)Math.Ceiling(r.Right),(int)Math.Ceiling(r.Bottom));using(var card=new Bitmap(bounds.Width,bounds.Height,PixelFormat.Format32bppPArgb)){
    using(var cg=Graphics.FromImage(card)){cg.Clear(Color.Transparent);cg.TranslateTransform(-bounds.X,-bounds.Y);cg.InterpolationMode=g.InterpolationMode;cg.SmoothingMode=g.SmoothingMode;DrawScreen(cg,frame,doc,motion,time,width,height,pose,layout);using(var mask=Round(layout.Frame,layout.Radius)){cg.SetClip(mask);EffectRenderer.Spotlights(cg,doc,time,layout,pose,width,height);}}
    using(var projected=projection.Warp(card,bounds,width,height))g.DrawImageUnscaled(projected,0,0);
   }
   }motion.DrawLayers(g,time,width,height);doc.Camera.Draw(g,motion,doc,time,width,height);EffectRenderer.Backdrop(g,canvas,doc,time,width,height);EffectRenderer.Stickers(g,doc,motion,time,width,height);foreach(var title in doc.Titles)title.Draw(g,time,width,height);Subtitle.Render(g,doc,time,width,height);
  }
  static void DrawScreen(Graphics g,Bitmap frame,EditDocument doc,MotionEvaluator motion,double time,int width,int height,Pose pose,SceneLayout layout,ShadowCache shadowCache=null) {
   var a=doc.Style;float unit=Math.Min(width,height)/720f;
   if(pose.Opacity>.001){
   if(a.Shadow>0&&(shadowCache==null||!shadowCache.Draw(g,layout.Frame,layout.Radius,unit,a.Shadow,pose.Opacity,width,height)))DrawShadow(g,layout.Frame,layout.Radius,unit,a.Shadow,pose.Opacity);
   using(var outline=Round(layout.Frame,layout.Radius)){
    var state=g.Save();g.SetClip(outline);using(var b=new SolidBrush(Color.FromArgb((int)(255*pose.Opacity),a.Frame=="dark"?Color.FromArgb(42,43,45):Color.FromArgb(243,243,245))))g.FillRectangle(b,layout.Frame);
    var v=layout.Video;var crop=new RectangleF((float)((pose.X-.5/pose.ZoomX)*frame.Width),(float)((pose.Y-.5/pose.ZoomY)*frame.Height),(float)(frame.Width/pose.ZoomX),(float)(frame.Height/pose.ZoomY));
    using(var softened=EffectRenderer.ApplyBlur(frame,doc,time))using(var focused=SpatialFocus.Apply(softened??frame,doc,motion,pose,time)){var source=focused??softened??frame;if(pose.Opacity<.999){using(var attrs=new ImageAttributes()){var matrix=new ColorMatrix();matrix.Matrix33=(float)pose.Opacity;attrs.SetColorMatrix(matrix);g.DrawImage(source,Rectangle.Round(v),crop.X,crop.Y,crop.Width,crop.Height,GraphicsUnit.Pixel,attrs);}}else g.DrawImage(source,v,crop,GraphicsUnit.Pixel);}
    EffectRenderer.Cursor(g,doc,motion,time,layout,pose,width,height);
    if(layout.Header>0){Color[] colors={Color.FromArgb(255,96,86),Color.FromArgb(255,188,46),Color.FromArgb(40,200,64)};for(int i=0;i<3;i++)using(var b=new SolidBrush(Color.FromArgb((int)(255*pose.Opacity),colors[i])))g.FillEllipse(b,layout.Frame.X+(9+10*i)*unit,layout.Frame.Y+layout.Header/2-3*unit,6*unit,6*unit);
     using(var font=new Font("Microsoft YaHei UI",8*unit,GraphicsUnit.Pixel))using(var b=new SolidBrush(Color.FromArgb((int)(255*pose.Opacity),130,132,136)))using(var format=new StringFormat {Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})g.DrawString(doc.Name,font,b,new RectangleF(layout.Frame.X,layout.Frame.Y,layout.Frame.Width,layout.Header),format);}
    g.Restore(state);if(a.Border>0)using(var pen=new Pen(Color.FromArgb((int)(100*pose.Opacity),90,90,95),(float)(a.Border*unit)))g.DrawPath(pen,outline);
   }
   }
  }
 }
}
