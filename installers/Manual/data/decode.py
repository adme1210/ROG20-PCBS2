"""Local AC01 frame conversion. This helper never downloads tools or media."""
from PIL import Image, ImageOps
from pathlib import Path
import hashlib,sys,struct,os,io,tempfile,shutil,subprocess,stat,re
from functools import lru_cache
FORMATS=('.jpg','.jpeg','.gif','.png','.apng','.webp','.bmp','.mp4')
MAX_BYTES=32*1024**2
EXE='3256173f3f8bffd7df12227c68adf68025edb1832273a9530688a7bb1ed8edec'

def safe(p):
    if p.is_symlink() or getattr(p.lstat(),'st_file_attributes',0)&stat.FILE_ATTRIBUTE_REPARSE_POINT:
        raise ValueError('Refusing link or junction')
    return p

def write_frames(frames,out):
    with out.open('wb') as f:
        f.write(b'AC01')
        size=None
        for i,(pic,delay) in enumerate(frames):
            if i>=240:raise ValueError('Too many frames')
            pic.thumbnail((384,240))
            bg=Image.new('RGB',pic.size)
            bg.paste(pic,mask=pic.getchannel('A'))
            if size is None:
                bg.save(out.with_suffix('.png'))
                size=bg.size;f.write(struct.pack('<ii',*size))
            if bg.size!=size or f.tell()+4+bg.width*bg.height*4>40*1024**2:raise ValueError('Cache exceeds limit')
            f.write(struct.pack('<i',max(20,min(60000,round(delay or 100)))))
            f.write(bg.transpose(Image.Transpose.FLIP_TOP_BOTTOM).convert('RGBA').tobytes())
        if size is None:raise ValueError('No video frames')

def encode(data,out):
    if len(data)>MAX_BYTES:raise ValueError('32 MiB')
    with Image.open(io.BytesIO(data),formats=['GIF','JPEG','PNG','WEBP','BMP']) as im:
        if max(im.size)>4096 or im.width*im.height>8000000:raise ValueError('size')
        # APNG may include a static cover at seek(0). It has no place in the timeline.
        start=1 if im.format=='PNG' and im.info.get('default_image') else 0
        def frames():
            total=0
            for index in range(241):
                try:im.seek(index+start)
                except EOFError:break
                if max(im.size)>4096 or im.width*im.height>8000000:raise ValueError('size')
                total+=im.width*im.height
                if total>80000000 or index==240:raise ValueError('frames')
                pic=ImageOps.exif_transpose(im).convert('RGBA')
                yield pic,im.info.get('duration')
        write_frames(frames(),out)

@lru_cache(maxsize=1)
def codec(parent):
    tools=safe(parent/'Tools')
    ff=safe(safe(tools/'imageio-ffmpeg-0.8.2')/'ffmpeg.exe')
    h=hashlib.sha256()
    with ff.open('rb') as src:
        for block in iter(lambda:src.read(1024*1024),b''):h.update(block)
    if h.hexdigest()!=EXE:raise ValueError('Decoder checksum mismatch')
    return str(ff.absolute())

def video(data,out,lib):
    try:ff=codec(lib.parent)
    except FileNotFoundError:raise ValueError('MP4 support requires InstallVideo.cmd') from None
    if data[4:8]!=b'ftyp':raise ValueError('Expected an MP4 container')
    with tempfile.TemporaryDirectory(dir=out.parent) as work:
        tmp=Path(work);(tmp/'source.mp4').write_bytes(data)
        # Static input/output names in a private directory, no network, audio, or subtitles.
        args=[ff,'-nostdin','-hide_banner','-loglevel','error','-xerror','-threads','2',
              '-protocol_whitelist','file','-max_pixels','8388608','-an','-sn','-dn','-f','mov','-i','source.mp4',
              '-map','0:V:0','-an','-sn','-dn','-map_metadata','-1','-frames:v','181',
              '-vf',"fps=12:round=up,scale=w='min(iw,320)':h='min(ih,180)':force_original_aspect_ratio=decrease,setsar=1",
              '-c:v','ppm','-pix_fmt','rgb24','%04d.ppm']
        p=subprocess.run(args,cwd=tmp,stdin=subprocess.DEVNULL,stdout=subprocess.DEVNULL,stderr=subprocess.PIPE,
                         creationflags=getattr(subprocess,'CREATE_NO_WINDOW',0),timeout=45)
        if p.returncode:raise ValueError('MP4 decode failed '+p.stderr[:180].decode('utf8','replace'))
        images=sorted(tmp.glob('*.ppm'))
        if len(images)>180:raise ValueError('MP4 duration exceeds 15 seconds')
        def frames():
            for i,path in enumerate(images):
                with Image.open(path,formats=['PPM']) as frame:
                    yield frame.convert('RGBA'),round((i+1)*1000/12)-round(i*1000/12)
        write_frames(frames(),out)

def ready(dest):
    safe(dest)
    if not (dest/'name.txt').is_file():return False
    safe(dest/'name.txt')
    clip=safe(dest/'clip.ac')
    with clip.open('rb') as f:magic,w,h=struct.unpack('<4sii',f.read(12))
    count,extra=divmod(clip.stat().st_size-12,w*h*4+4) if 0<w<=384 and 0<h<=240 else (0,1)
    return magic==b'AC01' and clip.stat().st_size<=40*1024**2 and not extra and 1<=count<=240

def add(p,lib):
    if p.suffix.lower() not in FORMATS:raise ValueError('Unsupported file')
    if not safe(p).is_file() or p.stat().st_size>MAX_BYTES:raise ValueError('32 MiB')
    with p.open('rb') as src:data=src.read(MAX_BYTES+1)
    if len(data)>MAX_BYTES:raise ValueError('32 MiB')
    key=hashlib.sha256(data).hexdigest();dest=safe(lib)/key
    if dest.exists():
        if not ready(dest):raise ValueError('Incomplete existing cache')
        return key
    staging=lib/'.incoming'
    staging.mkdir(exist_ok=True)
    with tempfile.TemporaryDirectory(dir=safe(staging)) as d:
        tmp=Path(d)/'entry';tmp.mkdir()
        if p.suffix.lower()=='.mp4':
            video(data,tmp/'clip.ac',lib)
        else:
            encode(data,tmp/'clip.ac')
            (tmp/('original'+p.suffix.lower())).write_bytes(data)
        (tmp/'name.txt').write_text(p.stem,encoding='utf8')
        if not ready(tmp):raise ValueError('Invalid cache')
        try:tmp.rename(dest)
        except OSError:
            if not dest.exists() or not ready(dest):raise
    return key

def dialog(op):
    from tkinter import Tk
    window=Tk()
    try:
        window.withdraw();window.attributes('-topmost',True)
        return op(window)
    finally:window.destroy()

def pick():
    from tkinter import filedialog
    return [Path(p) for p in dialog(lambda w:filedialog.askopenfilenames(parent=w,title={'1':'导入显示素材','2':'匯入顯示素材'}.get(os.getenv('ROG20_LANG'),'Import display media'),
                      filetypes=[({'1':'图片与视频','2':'圖片與影片'}.get(os.getenv('ROG20_LANG'),'Images and videos'),' '.join('*'+s for s in FORMATS))]))]

def new_name(initial):
    from tkinter import simpledialog
    return dialog(lambda w:simpledialog.askstring({'1':'重命名','2':'重命名'}.get(os.getenv('ROG20_LANG'),'Rename'),{'1':'显示名称（最多 48 个字符）','2':'顯示名稱（最多 48 個字符）'}.get(os.getenv('ROG20_LANG'),'Display name (48 characters max)'),initialvalue=initial,parent=w))

def log_error(lib,label,exc):
    try:
        path=safe(lib)/'errors.txt'
        if path.exists():safe(path)
        with path.open('a',encoding='utf8') as f:print(label,exc,file=f)
    except (OSError,ValueError):pass

def atomic(path,data):
    path.parent.mkdir(parents=True,exist_ok=True)
    tmp=None
    try:
        with tempfile.NamedTemporaryFile(dir=safe(path.parent),delete=False) as f:
            tmp=Path(f.name);f.write(data)
        os.replace(tmp,path)
    finally:
        if tmp is not None:tmp.unlink(missing_ok=True)

def rename(lib,key):
    if not re.fullmatch('[0-9a-f]{64}',key) or not ready(lib/key):raise ValueError('Invalid media key')
    name=lib/key/'name.txt'
    initial=name.read_text(encoding='utf8')
    answer=(new_name(initial) or '').strip()
    if not answer:return 'cancel','',0,0
    if len(answer)>48 or not answer.isprintable():raise ValueError('Invalid media name')
    if not ready(lib/key) or name.read_text(encoding='utf8')!=initial:raise ValueError('Media changed')
    atomic(name,answer.encode('utf8'))
    return 'ok',key,1,0

def ingest(mode,lib,result=None,key=''):
    def progress(n,total):
        if result is not None:
            try:atomic(Path(str(result)+'.progress'),f'{n}/{total}\n'.encode('ascii'))
            except OSError:pass
    try:
        lib.mkdir(parents=True,exist_ok=True);safe(lib)
        if mode=='rename':return rename(lib,key)
        inbox=lib/'Inbox';inbox.mkdir(exist_ok=True);safe(inbox)
        if mode=='pick':
            files=pick()
            if not files:return 'cancel','',0,0
        elif mode=='scan':
            files=sorted((p for p in inbox.iterdir() if p.is_file() and p.suffix.lower() in FORMATS),
                         key=lambda p:p.name.casefold())
            if not files:return 'empty','',0,0
        else:raise ValueError('expected pick, scan or rename')
    except Exception as e:
        log_error(lib,mode,e)
        return 'error','',0,1
    success=failed=0;last=''
    progress(0,len(files))
    for i,p in enumerate(files):
        try:last=add(p,lib);success+=1
        except Exception as e:log_error(lib,p.name,e);failed+=1
        progress(i+1,len(files))
    return ('ok' if success else 'error'),last,success,failed

def save_result(path,outcome):
    atomic(path,('\n'.join(map(str,outcome))+'\n').encode('utf-8'))

if __name__=='__main__':
    result=Path(sys.argv[3]) if len(sys.argv)>3 else None
    outcome=ingest(sys.argv[1],Path(sys.argv[2]),result,sys.argv[4] if len(sys.argv)>4 else '')
    if result is not None:save_result(result,outcome)

