using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows;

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

        void AboutPort(){
            var card=new AppDialogWindow(Window,"关于 DogSC",
                "神烦老狗原作的非官方 Windows 移植 · MIT\n基于 "+Updates.Current+" 的开发分支\n\n原作与移植版均为开源项目。项目菜单中可检查 Windows 发行版更新。",
                new[]{new DialogAction("original","原作"),new DialogAction("code","源码"),new DialogAction("issues","反馈"),new DialogAction("cancel","关闭",true)});
            card.ShowDialog();
            if(card.Result=="original")Process.Start("https://github.com/laogou717/dogsc");
            if(card.Result=="code")Process.Start("https://github.com/adrian147258/dogsc");
            if(card.Result=="issues")Process.Start("https://github.com/adrian147258/dogsc/issues");
        }
    }
}
