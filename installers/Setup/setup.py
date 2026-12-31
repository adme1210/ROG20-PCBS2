from pathlib import Path
import ctypes as c,hashlib,json,shutil
class Input(c.Structure):
 _fields_=[('p',c.c_char_p),('n',c.c_size_t),('edit',c.c_int)]
class Output(c.Structure):
 _fields_=[('p',c.c_void_p),('n',c.c_size_t)]
dll=c.WinDLL('msdelta.dll',use_last_error=True)
dll.DeltaFree.argtypes=[c.c_void_p]
dll.CreateDeltaB.argtypes=[c.c_int64]*3+[Input]*5+[c.c_void_p,c.c_uint,c.POINTER(Output)]
dll.ApplyDeltaB.argtypes=[c.c_int64,Input,Input,c.POINTER(Output)]
def chunk(a,b,create=False):
 x=Input(a,len(a),0);y=Input(b,len(b),0);z=Output()
 ok=dll.CreateDeltaB(1,0,0,x,y,Input(),Input(),Input(),None,0,c.byref(z)) if create else dll.ApplyDeltaB(0,x,y,c.byref(z))
 if not ok:raise c.WinError(c.get_last_error())
 try:return c.string_at(z.p,z.n)
 finally:dll.DeltaFree(z.p)



import struct
def delta(a,b,create=False):
 size=16*1024*1024
 if create:
  blocks=[]
  for i in range(0,len(b),size):
   d=chunk(a[max(i-size,0):i+size],b[i:i+size],True)
   blocks.extend([struct.pack('<I',len(d)),d])
  return b''.join(blocks)
 out=[];pos=0
 while pos<len(b):
  i=len(out)*size
  n=struct.unpack_from('<I',b,pos)[0];pos+=4
  out.append(chunk(a[max(i-size,0):i+size],b[pos:pos+n]));pos+=n
 return b''.join(out)

import sys,subprocess,tempfile,os
root=Path(__file__).resolve().parent
def require(ok,msg):
 if not ok:raise RuntimeError(msg)
def hashfile(f):
 if not f.exists():return None
 with f.open('rb') as stream:return hashlib.file_digest(stream,'sha256').hexdigest()
def stopped():
 require(b'pcbs2.exe' not in subprocess.check_output([str(Path(os.environ['SystemRoot'])/'System32/tasklist.exe'),'/FI','IMAGENAME eq PCBS2.exe','/FO','CSV','/NH']).lower(),'请先退出游戏 / Exit PCBS2 first')
def run(g,action):
 stopped()
 require(action in ['Install','Check','Restore'],'操作无效 / Invalid action')
 require((g/'PCBS2.exe').is_file(),'请选择含 PCBS2.exe 的目录 / Select the folder containing PCBS2.exe')
 files=json.loads((root/'files.json').read_text())
 backup=g/'ROG20-RC1516-original'
 require(not backup.is_symlink() and backup.resolve().parent==g,'备份路径异常 / Unsafe backup path')
 changes=[]
 for k,(old,new,name,ph) in files.items():
  dest=g/k;src=root/name if name.startswith('Runtime/') else root/'data'/name
  require(dest.resolve()==dest and dest.resolve().is_relative_to(g) and src.resolve()==src and src.is_relative_to(root) and '..' not in Path(name).parts,'路径异常 / Unsafe path')
  require(hashfile(src)==ph,'安装包损坏 / Corrupt package '+name)
  current=hashfile(dest)
  require(current in (old,new),'版本不兼容或存在冲突 / Unsupported build or conflicting mod: '+k)
  if action=='Restore' and current!=old:changes.append((k,old))
  if action=='Install' and current!=new:changes.append((k,new))
  if action=='Check':print('已安装 / Installed' if current==new else '原版 / Original',k)
 if action=='Check':return
 if not changes:print('已处于目标状态 / Already in requested state.');return
 if action=='Install':
  for key in ['winhttp.dll','BepInEx/core/BepInEx.Unity.IL2CPP.dll','BepInEx/interop/Assembly-CSharp.dll']:
   require((g/key).is_file(),'请安装 BepInEx 794 并运行一次游戏 / Install BepInEx IL2CPP x64 be.794 and run the game once first: '+key)
  require(len(changes)==len(files),'请先还原旧版本 / Mixed installation. Restore the earlier mod first.')
  backup.mkdir(exist_ok=True)
  for k,(old,*_) in files.items():
   if old:
    b=backup/Path(k).name
    if not b.exists():shutil.copy2(g/k,b)
    require(hashfile(b)==old,'备份不匹配 / Backup mismatch '+k)
 with tempfile.TemporaryDirectory(dir=g,prefix='ROG20-stage-') as tmp:
  tmp=Path(tmp);done=[]
  for k,want in changes:
   old,new,name,_=files[k];src=root/name if name.startswith('Runtime/') else root/'data'/name;t=tmp/str(list(files).index(k))
   if action=='Install':
    if old:t.write_bytes(delta((g/k).read_bytes(),src.read_bytes()))
    else:shutil.copyfile(src,t)
   elif old:shutil.copyfile(backup/Path(k).name,t)
   require(hashfile(t)==want,'准备文件失败 / Stage failed '+k)
  stopped()
  try:
   for k,want in changes:
    old,new,name,_=files[k];d=g/k;stage=tmp/str(list(files).index(k));prev=stage.with_suffix('.prev')
    require(hashfile(d)==(old if action=='Install' else new),'文件已变动 / File changed '+k)
    d.parent.mkdir(parents=True,exist_ok=True)
    if d.exists():shutil.copyfile(d,prev)
    if want:os.replace(stage,d)
    else:d.unlink()
    done.append((d,prev))
    require(hashfile(d)==want,'回读失败 / Readback failed '+k)
  except Exception:
   for d,prev in reversed(done):
    if prev.exists():os.replace(prev,d)
    else:d.unlink(missing_ok=True)
   raise
 print('安装成功' if action=='Install' else '还原成功',action,'OK',len(changes),'files')
if __name__=='__main__':
 try:
  path=input('Paste PCBS2 game folder / 游戏根目录 > ').strip().strip('"')
  require(path,'未选择目录 / No folder selected')
  run(Path(path).resolve(),sys.argv[1])
 except Exception as e:print('错误 / ERROR',e);sys.exit(1)
