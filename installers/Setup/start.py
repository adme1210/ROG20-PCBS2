from pathlib import Path
import sys,os,zipfile,json,shutil,tempfile,urllib.request,contextlib,io
base=Path(__file__).resolve().parent
sys.path.insert(0,str(base))
from setup import run,require,hashfile,stopped
digest='0db23e255f957d8c8e1eb5fa4c3a02487b14b9440eb2864abf30e9ec76ca1f60'
url='https://builds.bepinex.dev/projects/bepinex_be/794/BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.794+54792c7.zip'
def loader(g,install):
 keys=json.loads((base/'loader.json').read_text())
 present=any((g/k).exists() for k in ['BepInEx/core','winhttp.dll','doorstop_config.ini','dotnet','version.dll','MelonLoader'])
 if present:
  for k,h in keys.items():
   if k in ['changelog.txt','.doorstop_version','doorstop_config.ini']:continue
   require(hashfile(g/k)==h,'加载器不匹配 / Loader mismatch: '+k)
  require((g/'doorstop_config.ini').is_file(),'Missing doorstop_config.ini')
 else:
  if not install:return '缺少加载器 / Loader missing'
  with tempfile.TemporaryDirectory(dir=g) as tmp:
   z=base/'be794.zip'
   if not z.exists():
    z=Path(tmp)/'be.zip'
    with urllib.request.urlopen(urllib.request.Request(url,headers={'User-Agent':'ROG20-Setup/1.0'}),timeout=60) as resp,z.open('wb') as out:shutil.copyfileobj(resp,out)
   require(hashfile(z)==digest,'加载器校验失败 / Loader hash mismatch')
   with zipfile.ZipFile(z) as a:a.extractall(tmp)
   stopped()
   done=[]
   try:
    for k,h in keys.items():
     dst=g/k
     require(dst.resolve()==dst and not dst.exists(),'冲突 / Conflict: '+k)
     dst.parent.mkdir(parents=True,exist_ok=True)
     with dst.open('xb') as out:
      done.append(dst)
      with (Path(tmp)/k).open('rb') as src:shutil.copyfileobj(src,out)
     require(hashfile(dst)==h,k)
   except Exception:
    for d in reversed(done):d.unlink(missing_ok=True)
    raise
 if not (g/'BepInEx/interop/Assembly-CSharp.dll').is_file():
  return '请手动进入游戏主菜单，正常退出后再次点安装。\nLaunch to the main menu, exit normally, then click Install again.'
def action(g,op):
 g=g.resolve()
 require(g!=base and g not in base.parents,'请将安装包解压到游戏目录外 / Extract outside game folder')
 with contextlib.redirect_stdout(io.StringIO()):
  if op=='Restore':
   run(g,op)
   return '已恢复，保留加载器与设置 / Restored. Loader and settings retained.'
  run(g,'Check')
  files=json.loads((base/'files.json').read_text())
  count=sum(hashfile(g/k)==v[1] for k,v in files.items())
  require(count in (0,len(files)),'混合版本，请先还原 / Mixed installation. Restore first.')
  msg=loader(g,op=='Install')
  if msg:return msg
  if op=='Install':
   run(g,op)
   require(all(hashfile(g/k)==v[1] for k,v in files.items()),'回读失败 / Verification failed')
   count=len(files)
  return ('已安装 / Installed' if count else '原版 / Original')+'   %s / %s'%(count,len(files))
def discover():
 import string
 for d in string.ascii_uppercase[2:]:
  for s in ['game','Games','Epic Games','Program Files/Epic Games','Program Files (x86)/Steam/steamapps/common','SteamLibrary/steamapps/common']:
   for n in ['PC Building Simulator 2','PCBS2','PCBuildingSimulator2']:
    p=Path(d+':/')/s/n
    if (p/'PCBS2.exe').is_file():return str(p)
 return ''
def ui():
 import tkinter as tk
 from tkinter import filedialog,messagebox
 import threading,queue
 w=tk.Tk();w.title('ROG Edition 20   /   RC15.16     •     All-in-One')
 bg='#111217';gold='#ecc575';w.configure(bg=bg,padx=32,pady=26)
 def label(t,sz=11,c='white'):
  a=tk.Label(w,text=t,font=('Microsoft YaHei UI',sz,'bold'),fg=c,bg=bg,justify='left',wraplength=660)
  a.pack(anchor='w',pady=6);return a
 label('ROG  /  EDITION 20',24,gold)
 label('PC BUILDING SIMULATOR 2     •     1.17.0 RC15.16')
 label('游戏目录  /  Select the folder containing PCBS2.exe',10,gold)
 e=tk.Entry(w,font=('Segoe UI',12),width=66,bg='#262931',fg='white',insertbackground='white');e.pack(fill='x',ipady=7)
 e.insert(0,discover())
 row=tk.Frame(w,bg=bg);row.pack(pady=18)
 status=label('请先备份存档并退出游戏。 / Back up saves and exit the game first.',10)
 q=queue.Queue()
 def go(op):
  if op=='Browse':
   p=filedialog.askdirectory()
   if p:e.delete(0,'end');e.insert(0,p)
   return
  if not e.get().strip():return go('Browse')
  if op=='Restore' and not messagebox.askyesno('Restore','已移除存档中的 MOD 配件？\nRemoved all mod parts from saves?'):return
  p=Path(e.get().strip().strip('"'))
  for b in row.winfo_children():b.config(state='disabled')
  e.config(state='disabled');status.config(text='处理中，请勿启动游戏或关闭窗口… / Working. Keep the game closed.')
  w.protocol('WM_DELETE_WINDOW',lambda:None)
  def task():
   try:q.put(action(p,op))
   except Exception as ex:q.put('错误 / Error: '+str(ex))
  def poll():
   if q.empty():w.after(200,poll);return
   status.config(text=q.get());e.config(state='normal')
   for b in row.winfo_children():b.config(state='normal')
   w.protocol('WM_DELETE_WINDOW',w.destroy)
  threading.Thread(target=task).start();poll()
 for op,cn in [('Browse','浏览'),('Check','检查'),('Install','安装'),('Restore','恢复')]:
  tk.Button(row,text=cn+'  '+op,command=lambda x=op:go(x),font=('Microsoft YaHei UI',11,'bold'),bg=gold if op=='Install' else '#333640',fg='black' if op=='Install' else 'white',relief='flat',padx=15,pady=8).pack(side='left',padx=4)
 w.mainloop()
if __name__=='__main__':ui()

