"""Build-local overlays. Does not execute installers or modify a distribution folder."""
from pathlib import Path
import argparse,json,re,hashlib,shutil
HERE=Path(__file__).resolve().parent

def csharp(value):return json.dumps(value,ensure_ascii=False)
def dialog_sources(text):
    """Give SetupLanguage.Dialog source captions and a message it can render again.

    Dialog translates its captions itself and redraws after the Language... button.
    A caption translated beforehand would be reverse-translated then, and one word
    can stand for two captions in a language (Vietnamese Install/Settings).
    """
    marker='SetupLanguage.Dialog(';wrapped=re.compile(r'SetupLanguage\.T\(("(?:\\.|[^"\\])*")\)\Z')
    output=[];position=0
    while True:
        start=text.find(marker,position)
        if start<0:output.append(text[position:]);break
        index=start+len(marker);last=index;depth=1;quoted=False;arguments=[]
        while depth:
            character=text[index]
            if quoted:
                if character=='\\':index+=1
                elif character=='"':quoted=False
            elif character=='"':quoted=True
            elif character in '([{':depth+=1
            elif character in ')]}':depth-=1
            elif character==',' and depth==1:arguments.append(text[last:index]);last=index+1
            index+=1
        arguments.append(text[last:index-1])
        if not 3<=len(arguments)<=4:raise ValueError('Unexpected setup dialog call')
        for number,argument in enumerate(arguments):
            core=argument.strip();caption=wrapped.match(core)
            if number==1:
                if 'SetupLanguage.' in core:arguments[number]=argument.replace(core,'() => '+core,1)
            elif caption:arguments[number]=argument.replace(core,caption[1],1)
        output.append(text[position:start]+marker+','.join(arguments)+')');position=index
    return ''.join(output)
def prepare(upstream,inputs,output):
    output.mkdir(parents=True,exist_ok=True)
    repo=HERE.parents[1]
    # The precompiled setup program keeps the tables as C# literals. The helper it leaves under
    # Assets for the license scripts is compiled by Unity on every script change, so that one
    # reads them from a data file, exactly like the package copy (see generate_language.py).
    import generate_language
    generate_language.render_standalone(output/'SetupLanguage.cs')
    generate_language.write_helper(output/'Helper')
    src=upstream/'Assets/InstallerSource/VPMPackageAutoInstaller.cs'
    text=src.read_text(encoding='utf-8-sig').replace('using UnityEngine;','using UnityEngine;\nusing SetupLanguage = UnisakiStudio.Setup.Language;')
    text=text.replace('EditorUtility.DisplayDialog(', 'SetupLanguage.Dialog(').replace('EditorUtility.DisplayProgressBar(', 'SetupLanguage.Progress(')
    # Translate only human-readable pieces of compound confirmation messages.
    for phrase in ["You're installing the following packages:","\\n\\nThis will add following repositories:","\\n\\nYou're also deleting the following files/folders:","\\n\\nYou're also deleting the following legacy Packages:","The following packages are incompatible with current unity!\\n","\\nPlease change unity version before installing packages!","Installing package failed due to conflicts:\\n","Please see console for more details"," version "]:
        literal='"'+phrase+'"'
        text=text.replace(literal,'SetupLanguage.T('+literal+')')
    start=text.index('        private static string MinimumUnityVersionMessage(')
    end=text.index('        internal static void ResolveUnityPackageManger()',start)
    text=text[:start]+'''        private static string MinimumUnityVersionMessage(ushort major, byte minor) =>
            SetupLanguage.Format("This tool requires Unity {0}.{1} or later. Upgrade Unity before installing.", major, minor);

'''+text[end:]
    text=text.replace('''return "You're installing tools that require VRCSDK for Unity 2019.x " +
                           "but you're using other versions of VRCSDK!\\n" +
                           "Please use older VRCSDK or wait for tool updates!";''','''return SetupLanguage.T("You're installing tools that require VRCSDK for Unity 2019.x but you're using other versions of VRCSDK! Please use older VRCSDK or wait for tool updates!");''')
    # Re-render the human-readable parts after the dialog's Language... action.
    # Package IDs, versions, repository URLs and cleanup paths remain the resolved inputs.
    start=text.index('                var confirmMessage = new StringBuilder(SetupLanguage.T("You\'re installing the following packages:"));')
    end=text.index('                if (!SetupLanguage.Dialog("Confirm", confirmMessage.ToString(), "Install", "Cancel"))',start)
    body=text[start:end].rstrip()
    text=text[:start]+'                string ConfirmationMessage()\n                {\n'+''.join('    '+line+'\n' for line in body.splitlines())+'                    return confirmMessage.ToString();\n                }\n\n'+text[end:]
    text=text.replace('SetupLanguage.Dialog("Confirm", confirmMessage.ToString(), "Install", "Cancel")', 'SetupLanguage.Dialog("Confirm", ConfirmationMessage, "Install", "Cancel")')
    # Keep the actual exception visible, including after choosing another language.
    # Full exception/stack logging remains in the upstream catch block.
    error_dialog='SetupLanguage.Dialog("ERROR", "Error installing packages", "ok");'
    if text.count(error_dialog) != 1:
        raise ValueError('Expected one generic package-installation error dialog')
    text=text.replace(error_dialog, 'SetupLanguage.Dialog("ERROR", () => InstallerError.Message(e, SetupLanguage.Current), "ok");')
    # Capture the actual install directory before removing its DLL. Packages imported
    # without a folder asset get a fresh folder GUID from Unity.
    start=text.index('            foreach (var remove in ToBeRemoved)')
    end=text.index('        private static void SetDirty(',start)
    text=text[:start]+(HERE/'RemoveInstallerAssets.cs.in').read_text(encoding='utf-8')+'\n'+text[end:]
    helper=output/'Helper/SetupLanguage.cs'
    with helper.open('a', encoding='utf-8') as stream:
        stream.write('\n'+(HERE/'SharedSetupCleanup.cs.in').read_text(encoding='utf-8'))
    text+='\n'+(HERE/'InstallerError.cs.in').read_text(encoding='utf-8')
    (output/'VPMPackageAutoInstaller.cs').write_text(text,encoding='utf-8')
    # Preserve every non-UI part of each license activator. In particular do not change
    # registration keys, activation values, product IDs or cleanup targets.
    licenses=[]
    literal=re.compile(r'"(?:\\.|[^"\\])*"')
    for original in sorted(inputs.glob('*LicenseActivator.cs')):
        lines=[]
        for line in original.read_text(encoding='utf-8-sig').splitlines():
            # Console lines keep their original text. Translating the "already activated"
            # log ran from InitializeOnLoad and built every language table on each reload.
            if '[MenuItem(' not in line and 'const string' not in line and '$"' not in line and 'Debug.Log' not in line:
                def replace(m):
                    try:value=json.loads(m[0])
                    except ValueError:return m[0]
                    return 'SetupLanguage.T('+m[0]+')' if re.search('[\u3040-\u30ff\u4e00-\u9fff]',value) else m[0]
                line=literal.sub(replace,line)
            else:
                # Short status words occur inside interpolated expressions.
                for word in ['有効','未登録']:line=line.replace('"'+word+'"','SetupLanguage.T("'+word+'")')
            line=line.replace('EditorUtility.DisplayDialog(', 'SetupLanguage.Dialog(')
            lines.append(line)
        patched='\n'.join(lines)+'\n'
        patched=patched.replace('SetupLanguage.T("ライセンスはソフトウェア用のレジストリ内にインストールされます。")', 'SetupLanguage.StorageNotice')
        # A retained activator still exposes its menu commands, silently.
        patched=re.sub(r'^[ \t]*Debug\.Log\("\[[^"]+既に有効化されています。"\);\n', '', patched, flags=re.M)
        patched=patched.replace('File.Delete(scriptPath);', 'if (!AssetDatabase.DeleteAsset(scriptPath)) return;')
        patched=dialog_sources(patched)
        patched='using SetupLanguage = UnisakiStudio.Setup.Language;\n'+patched
        (output/original.name).write_text(patched,encoding='utf-8')
        licenses.append(original.name)
    notices=[]
    for title,relative in [('VPMPackageAutoInstaller','LICENSE'),('SimpleJson','Assets/InstallerSource/SimpleJson~/LICENSE'),('semver.net','Assets/InstallerSource/semver.net~/LICENSE')]:
        notices.append(title+'\n'+(upstream/relative).read_text(encoding='utf-8-sig').strip())
    # Keep existing upstream notices and the fixed-caption artwork font attribution.
    notices.append((HERE/'Bootstrap/BootstrapFontNotice.txt').read_text(encoding='utf-8-sig').strip())
    (output/'LICENSE-VPMPackageAutoInstaller.txt').write_text('\n\n'.join(notices)+'\n',encoding='utf-8')
    manifest={'upstream':str(upstream),'source':str(src),'licenses':licenses,'generated_sources':{p.name:hashlib.sha256(p.read_bytes()).hexdigest() for p in output.glob('*.cs')}}
    (output/'sources.json').write_text(json.dumps(manifest,indent=2)+'\n',encoding='utf-8')
    return output

if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('--upstream',type=Path,required=True);p.add_argument('--inputs',type=Path,required=True);p.add_argument('--output',type=Path,required=True);a=p.parse_args();print(prepare(a.upstream.resolve(),a.inputs.resolve(),a.output.resolve()))
