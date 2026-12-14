// Port of RecorderCore/RecordingMarker.swift and DogSCApp/EditorEffectTransfer.swift.
// MIT, Copyright (c) 2026 神烦老狗.
using System;
using System.Collections.Generic;
using System.Linq;

namespace DogSC.Replica {
    public sealed class RecordingMarker {
        public string Id = Guid.NewGuid().ToString("N");
        public int Number;
        public double SourceTime;

        public static void Validate(EditDocument doc) {
            if (doc.Markers == null) doc.Markers = new List<RecordingMarker>();
            var ids = new HashSet<string>();
            foreach (var item in doc.Markers)
                if (item==null || string.IsNullOrEmpty(item.Id) || !ids.Add(item.Id) || item.Number<1 ||
                    !EditDocument.Finite(item.SourceTime) || item.SourceTime<0 || item.SourceTime>doc.Duration)
                    throw new InvalidOperationException("录制标记无效。");
        }

        public static IEnumerable<KeyValuePair<double,RecordingMarker>> OnTimeline(EditDocument doc) {
            // Source times survive trimming and reordering. Half-open cuts avoid
            // duplicating a marker exactly on a split. Reused ranges may repeat it.
            double offset = 0;
            foreach (var cut in doc.Cuts) {
                if(cut.Asset==null&&cut.Hold==0)foreach (var m in doc.Markers.Where(m=>m.SourceTime>=cut.Start && m.SourceTime<cut.End).OrderBy(m=>m.SourceTime))
                    yield return new KeyValuePair<double,RecordingMarker>(offset+(m.SourceTime-cut.Start)/cut.Speed,m);
                offset += cut.Length;
            }
        }
    }

    // The clipboard holds a detached snapshot, never a live project reference.
    sealed class EffectClipboard {
        readonly string payload;
        public readonly string Kind;
        readonly double duration;
        public EffectClipboard(object effect) {
            var zoom=effect as Zoom;
            var screen=effect as ScreenMotionClip;
            var overlay=effect as OverlayClip;
            if (zoom!=null) { Kind="zoom"; duration=zoom.End-zoom.Start; }
            else if (screen!=null) { Kind="screen"; duration=screen.End-screen.Start; }
            else if (overlay!=null) { Kind=Family(overlay); duration=overlay.End-overlay.Start; }
            else throw new ArgumentException("请先选择效果片段。");
            payload = EditDocument.Serializer().Serialize(effect);
        }

        static string Family(OverlayClip clip) { return clip.Kind=="camera" ? "camera" : clip.Kind=="sticker" ? "sticker" : "soften"; }

        public bool CanApply(object target) {
            return (target is Zoom && Kind=="zoom") || (target is ScreenMotionClip && Kind=="screen") ||
                (target is OverlayClip && Kind==Family((OverlayClip)target));
        }

        // Check fit before creating an undo entry. Seven logical pixels is the
        // tolerance used in EditorEffectTransfer. Both clip edges can snap.
        public double Placement(EditDocument d,double proposed,double tolerance) {
            if (Kind=="camera" && string.IsNullOrEmpty(d.Camera.Source))throw new InvalidOperationException("请先导入摄像头素材。");
            var spans=new List<Tuple<double,double>>();
            if (Kind=="zoom") spans.AddRange(d.Zooms.Select(z=>Tuple.Create(z.Start,z.End)));
            else if (Kind=="screen") spans.AddRange(d.ScreenMotions.Select(c=>Tuple.Create(c.Start,c.End)));
            else spans.AddRange(d.Overlays.Where(o=>Family(o)==Kind).Select(o=>Tuple.Create(o.Start,o.End)));
            var candidates=spans.SelectMany(s=>new[]{s.Item2,s.Item1-duration}).Concat(new[]{0d,d.Length-duration});
            var near=candidates.Where(t=>Math.Abs(t-proposed)<=tolerance).OrderBy(t=>Math.Abs(t-proposed));
            double start=near.Concat(new[]{proposed}).First();
            if (start < -1e-6 || start+duration>d.Length+1e-6 || duration<=0 ||
                ((Kind=="zoom" || Kind=="screen" || Kind=="camera") && spans.Any(s=>start<s.Item2-1e-6 && start+duration>s.Item1+1e-6)))
                throw new InvalidOperationException("此处空间不足，请移动到空白位置粘贴。");
            return Math.Max(0,start);
        }

        public int Paste(EditDocument doc,double start,object target) {
            if (target!=null && !CanApply(target)) throw new InvalidOperationException("请选择同类效果粘贴属性。");
            var json=EditDocument.Serializer();
            if (Kind=="zoom") {
                var copy=json.Deserialize<Zoom>(payload);
                var z=(Zoom)target;
                if (z!=null) {
                    copy.Start=z.Start; copy.End=z.End;
                    return Replace(doc.Zooms,z,copy);
                }
                copy.Start=start; copy.End=start+duration;
                doc.Zooms.Add(copy); doc.Zooms.Sort((a,b)=>a.Start.CompareTo(b.Start));
                return doc.Zooms.IndexOf(copy);
            }
            if (Kind=="screen") {
                var copy=json.Deserialize<ScreenMotionClip>(payload);
                var c=(ScreenMotionClip)target;
                copy.AnimationStart=copy.AnimationEnd=null;
                if (c!=null) {
                    copy.Start=c.Start; copy.End=c.End; copy.Id=c.Id;
                    return Replace(doc.ScreenMotions,c,copy);
                }
                copy.Id=Guid.NewGuid().ToString("N"); copy.Start=start; copy.End=start+duration;
                doc.ScreenMotions.Add(copy); doc.ScreenMotions.Sort((a,b)=>a.Start.CompareTo(b.Start));
                return doc.ScreenMotions.IndexOf(copy);
            }
            var item=json.Deserialize<OverlayClip>(payload);
            var original=(OverlayClip)target;
            if (original!=null) {
                item.Id=original.Id; item.Start=original.Start; item.End=original.End;
                if (Kind=="sticker") {
                    item.ImageData=original.ImageData; item.Name=original.Name;
                    item.ImageWidth=original.ImageWidth; item.ImageHeight=original.ImageHeight;
                }
                return Replace(doc.Overlays,original,item);
            }
            item.Id=Guid.NewGuid().ToString("N"); item.Start=start; item.End=start+duration;
            doc.Overlays.Add(item);
            return doc.Overlays.Count-1;
        }

        static int Replace<T>(List<T> track,T original,T replacement) {
            int index=track.IndexOf(original);
            track[index]=replacement;
            return index;
        }
    }
}
