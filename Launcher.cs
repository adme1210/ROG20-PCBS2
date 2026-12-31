using System;
using System.IO;
using System.Diagnostics;
using System.Windows.Forms;
class Launcher {
 [STAThread] static void Main(){
 try{
 string dir=AppDomain.CurrentDomain.BaseDirectory;
 foreach(string name in new[]{"Runtime/pythonw.exe","start.py","setup.py","files.json","loader.json"})
 if(!File.Exists(Path.Combine(dir,name)))throw new Exception("Extract the entire ZIP first. 请先完整解压安装包。");
 var p=new ProcessStartInfo(Path.Combine(dir,"Runtime/pythonw.exe"),"-B -X utf8 start.py"){WorkingDirectory=dir,UseShellExecute=false};
 using(var child=Process.Start(p)){child.WaitForExit();if(child.ExitCode!=0)throw new Exception("Setup failed. 安装器无法运行。");}
 }catch(Exception ex){MessageBox.Show(ex.Message,"ROG Edition 20");}
 }
}
