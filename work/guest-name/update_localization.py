from pathlib import Path
import json
root=Path('MistForest-Unity/Assets/MistForestClient/Scripts/I18n')
login=[
('GuestNameTitle','游客名字','Guest Name'),
('GuestNameHint','点击骰子换个名字，也可以直接修改','Roll a name, or type your own'),
('GuestNamePlaceholder','输入游客名字（最多32个字符）','Enter a name (up to 32 characters)'),
('GuestNameConfirm','确认','Confirm'),
('GuestNameRandomize','随机名字','Random name'),
('GuestNameRequired','请输入游客名字','Please enter a guest name'),
('GuestNameInvalid','名字需为1–32个字符','Use 1–32 characters for your name'),
('GuestNameConflict','这个名字已被使用，请换一个','That name is taken. Try another'),
]
guest=[
('Lost','迷途','Lost'),
('MistSeeking','寻雾','MistSeeking'),
('Lurking','潜行','Lurking'),
('WindListening','听风','WindListening'),
('Sylvan','林间','Sylvan'),
('Nameless','无名','Nameless'),
('Wanderer','旅者','Wanderer'),
('Sentinel','守望者','Sentinel'),
('Hunter','猎人','Hunter'),
('Ranger','游侠','Ranger'),
('Sprite','精灵','Sprite'),
('Thief','盗贼','Thief'),
]
def shared(rows,start):
 return ''.join(f'  - m_Id: {start+i}\n    m_Key: {key}\n    m_Metadata:\n      m_Items: []\n' for i,(key,_,_) in enumerate(rows))
def localized(rows,start,index):
 return ''.join(f'  - m_Id: {start+i}\n    m_Localized: {json.dumps(row[index],ensure_ascii=True)}\n    m_Metadata:\n      m_Items: []\n' for i,row in enumerate(rows))
p=root/'LoadingScene/LoginPanel/TableCollection'
shared_path=p/'LoginPanel String Table Shared Data.asset'
s=shared_path.read_text()
assert 'GuestNameTitle' not in s
needle='  m_Metadata:\n    m_Items: []\n  m_KeyGenerator:'
s=s.replace(needle, shared(login,298454496903169)+needle)
shared_path.write_text(s)
for language,idx in [('zh-CN',1),('en-US',2)]:
 path=p/f'LoginPanel String Table_{language}.asset'
 s=path.read_text()
 s=s.replace('  references:\n',localized(login,298454496903169,idx)+'  references:\n')
 path.write_text(s)
p=root/'GuestName/TableCollection'
path=p/'GuestName String Table Shared Data.asset'
s=path.read_text().replace('m_TableCollectionNameGuidString: 00000000000000000000000000000000','m_TableCollectionNameGuidString: 84313b3f39c8f2f0da4481486cdc7b0d')
s=s.replace('  m_Entries: []\n', '  m_Entries:\n'+shared(guest,1))
path.write_text(s)
for language,idx in [('zh-CN',1),('en-US',2)]:
 path=p/f'GuestName String Table_{language}.asset'
 s=path.read_text().replace('  m_TableData: []\n', '  m_TableData:\n'+localized(guest,1,idx))
 path.write_text(s)
report={
 'loginTableGuid':'f4de92eece99205e3ab9d0c43327e42e',
 'guestTableGuid':'84313b3f39c8f2f0da4481486cdc7b0d',
 'loginIds':{key:298454496903169+i for i,(key,_,_) in enumerate(login)},
 'guestIds':{key:1+i for i,(key,_,_) in enumerate(guest)},
 'maximumEnglishNameLength':max(len(a[2])+len(b[2])+5 for a in guest[:6] for b in guest[6:]),
 'maximumChineseNameLength':max(len(a[1])+len(b[1])+5 for a in guest[:6] for b in guest[6:]),
}
Path('work/guest-name/localization_mapping.json').write_text(json.dumps(report,ensure_ascii=False,indent=2))
print(json.dumps(report,ensure_ascii=False,indent=2))
