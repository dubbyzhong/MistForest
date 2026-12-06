from pathlib import Path
import subprocess, re, json
repo=Path.cwd()
project=repo/'MistForest-Unity'
editor=Path('/home/omo/Unity/Hub/Editor/6000.6.5f1/Editor/Data')
work=repo/'work/guest-name'
sources=[project/'Assets/MistForestClient/Scripts'/x for x in ['Utils/GuestNameGenerator.cs','I18n/GuestName/GuestNameI18n.cs','I18n/LoadingScene/LoginPanel/LoginPanelI18n.cs']]
refs=[editor/'NetStandard/ref/2.1.0/netstandard.dll',editor/'Managed/UnityEngine/UnityEngine.CoreModule.dll',editor/'Managed/UnityEngine/UnityEngine.UIElementsModule.dll']
refs += [project/'Library/ScriptAssemblies'/x for x in ['MistForestCore.dll','Unity.Localization.dll','Unity.ResourceManager.dll','Unity.Addressables.dll']]
cmd=['/home/omo/.dotnet/dotnet','/home/omo/.dotnet/sdk/10.0.401/Roslyn/bincore/csc.dll','-nologo','-target:library','-langversion:12','-nullable:enable','-warnaserror+','-nostdlib+',f'-out:{work / "GuestName.Localization.dll"}']
cmd += [f'-reference:{x}' for x in refs]
cmd += [str(x) for x in sources]
r=subprocess.run(cmd,text=True,capture_output=True)
print(r.stdout,r.stderr)
if r.returncode: raise SystemExit(r.returncode)
print('Actual Unity 6000.6.5f1 localization API compile: PASS')
for name,subdir,expected in [('LoginPanel','LoadingScene/LoginPanel',21),('GuestName','GuestName',12)]:
 p=project/'Assets/MistForestClient/Scripts/I18n'/subdir/'TableCollection'
 shared=(p/f'{name} String Table Shared Data.asset').read_text()
 ids=re.findall(r'm_Id: (\d+)\n    m_Key:',shared)
 assert len(ids)==expected and len(ids)==len(set(ids)),(name,ids)
 for lang in ['en-US','zh-CN']:
  data=(p/f'{name} String Table_{lang}.asset').read_text()
  translated=re.findall(r'm_Id: (\d+)\n    m_Localized:',data)
  assert ids==translated,(name,lang)
 print(f'{name}: {expected} keys, identical zh-CN/en-US IDs: PASS')
print('All validation passed')
