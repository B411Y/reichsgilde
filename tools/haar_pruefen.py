"""HaarBart.gd mit Godot auf einer frischen, isolierten Kopie parsen.
Aufruf: python tools/haar_pruefen.py <Godot-EXE> <neuer Prüfpfad> [HaarBart.gd]
"""
from pathlib import Path
import subprocess, sys, os, re, time

def unsichtbar(args, ort):
    import ctypes as c
    from ctypes import wintypes as t
    class Start(c.Structure):
        _fields_ = [('cb',t.DWORD), ('reserviert',t.LPWSTR), ('desktop',t.LPWSTR),
                    ('titel',t.LPWSTR), ('werte',t.DWORD*8), ('zeigen',t.WORD),
                    ('leer',t.WORD), ('speicher',c.c_void_p), ('stdio',t.HANDLE*3)]
    class Prozess(c.Structure):
        _fields_ = [('prozess',t.HANDLE), ('thread',t.HANDLE), ('pid',t.DWORD), ('tid',t.DWORD)]
    u,k=c.windll.user32,c.windll.kernel32
    u.CreateDesktopW.restype=t.HANDLE
    name='R5Pruefung'+str(os.getpid())
    desk=u.CreateDesktopW(name,None,None,0,0x10000000,None)
    if not desk:
        raise c.WinError()
    si,pi=Start(),Prozess()
    si.cb=c.sizeof(si)
    si.desktop=name
    si.werte[7]=1
    try:
        cmd=c.create_unicode_buffer(subprocess.list2cmdline(args))
        if not k.CreateProcessW(args[0],cmd,None,None,False,0x08000040,None,str(ort),c.byref(si),c.byref(pi)):
            raise c.WinError()
        h=t.HANDLE(pi.prozess)
        k.CloseHandle(t.HANDLE(pi.thread))
        try:
            if k.WaitForSingleObject(h,120000)!=0:
                k.TerminateProcess(h,124)
                raise TimeoutError('Zeitlimit des eigenen Parserlaufs')
            code=t.DWORD()
            k.GetExitCodeProcess(h,c.byref(code))
            return code.value
        finally:
            k.CloseHandle(h)
    finally:
        u.CloseDesktop(t.HANDLE(desk))

def pruefen():
    start=time.monotonic()
    exe=str(Path(sys.argv[1]).resolve(strict=True))
    ziel=Path(sys.argv[2]).resolve()
    quelle=Path(sys.argv[3]) if len(sys.argv)>3 else Path(__file__).resolve().parents[1]/'game/scripts/HaarBart.gd'
    ziel.mkdir(parents=True,exist_ok=False)
    for var in ['APPDATA','LOCALAPPDATA','TEMP','TMP','XDG_DATA_HOME','XDG_CONFIG_HOME','XDG_CACHE_HOME']:
        p=ziel/var
        p.mkdir()
        os.environ[var]=str(p)
    (ziel/'project.godot').write_text('config_version=5\n[application]\nconfig/name="Haarpruefung"\n',encoding='utf-8')
    (ziel/'HaarBart.gd').write_bytes(quelle.read_bytes())
    log=ziel/'parser.log'
    args=[exe,'--headless','--path',str(ziel),'--log-file',str(log),'--check-only','--script','res://HaarBart.gd']
    code=unsichtbar(args,ziel) if os.name=='nt' else subprocess.run(args,cwd=ziel,timeout=120).returncode
    text=log.read_text(encoding='utf-8')
    print(text, f'Code {code}, {time.monotonic()-start:.2f} s')
    if code or 'Godot Engine' not in text or re.search(r'ERROR:|Parse Error|Vulkan |Using Device|OpenGL ',text,re.I):
        sys.exit(1)

if __name__=='__main__':
    pruefen()
