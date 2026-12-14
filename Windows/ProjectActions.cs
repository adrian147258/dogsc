using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace DogSC.Replica {
    public partial class Studio {
        async void CollectMedia(){
            if(Doc==null)return;
            using(var picker=new System.Windows.Forms.FolderBrowserDialog()){
                picker.Description="选择保存位置。将新建一个文件夹，复制项目、原始视频、摄像头和当前背景。";
                if(picker.ShowDialog(new FormsWindowOwner(Window))!=System.Windows.Forms.DialogResult.OK)return;
                string folder=Path.Combine(picker.SelectedPath,"DogSC-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,6));
                try{
                    var snapshot=Doc.RenderSnapshot();
                    Status("正在收集工程素材…");
                    await Task.Run(()=>ProjectFolder.Create(snapshot,folder));
                    Status("已保存工程副本 · "+folder);
                }catch(Exception ex){Error(ex);}
            }
        }

        void ShortcutGuide(){
            AppDialogs.Notice(Window,"快捷键速查",
                "播放或暂停    空格          逐帧查看    ← / →\n"+
                "分割    Ctrl+B                  删除片段    Delete\n"+
                "复制效果    Ctrl+C          粘贴效果    Ctrl+V\n"+
                "仅粘贴属性    Ctrl+Shift+V\n"+
                "撤销    Ctrl+Z                   重做    Ctrl+Y\n"+
                "打开    Ctrl+O                   保存    Ctrl+S\n"+
                "录制时添加标记    Ctrl+Alt+M\n"+
                "显示快捷键    Ctrl+/");
        }

        void AboutPort(){
            var card=new AppDialogWindow(Window,"关于 DogSC",
                "神烦老狗原作的非官方 Windows 移植 · MIT\n基于 "+Updates.Current+" 的开发分支\n\n原作与移植版均为开源项目。项目菜单中可检查 Windows 发行版更新。",
                new[]{new DialogAction("original","原作"),new DialogAction("code","源码"),new DialogAction("issues","反馈"),new DialogAction("cancel","关闭",true)});
            var support=UI.Button("请原作者喝杯咖啡…",()=>AuthorSupport.Show(card));
            support.Margin=new Thickness(0,0,0,16);
            card.InsertBeforeActions(support);
            card.ShowDialog();
            if(card.Result=="original")Process.Start("https://github.com/laogou717/dogsc");
            if(card.Result=="code")Process.Start("https://github.com/adrian147258/dogsc");
            if(card.Result=="issues")Process.Start("https://github.com/adrian147258/dogsc/issues");
        }
    }

    // Mirrors AppSupportSheet.swift. Only open the existing, unmodified
    // upstream resource on explicit request. No web requests or checkout.
    static class AuthorSupport {
        public static void Show(Window owner) {
            var card=new AppDialogWindow(owner,"请原作者喝杯咖啡","神烦老狗原作 · 免费开源 · 自愿支持",
                new[]{new DialogAction("cancel","关闭",true)});
            card.Width=454;
            try {
                var bitmap=new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption=BitmapCacheOption.OnLoad;
                using(var input=typeof(AuthorSupport).Assembly.GetManifestResourceStream("DogSC.AppreciationCode.jpg")){
                    if(input==null)throw new FileNotFoundException();
                    bitmap.StreamSource=input;
                    bitmap.EndInit();
                }
                bitmap.Freeze();
                var image=new Image{Source=bitmap,Height=Math.Min(400,Math.Max(140,SystemParameters.WorkArea.Height-250)),
                    Stretch=Stretch.Uniform,Margin=new Thickness(0,0,0,14)};
                RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.HighQuality);
                System.Windows.Automation.AutomationProperties.SetName(image,"原作者提供的赞赏码");
                card.InsertBeforeActions(image);
            }catch(Exception){
                card.InsertBeforeActions(UI.Text("赞赏码暂时无法显示",13));
            }
            card.ShowDialog();
        }
    }
}
