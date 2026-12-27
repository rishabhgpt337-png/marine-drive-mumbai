import requests,json,pathlib,concurrent.futures as cf
root=pathlib.Path(__file__).resolve().parent
dest=root.parent/'UnityProject/Assets/Resources/PBR'
dest.mkdir(exist_ok=True)
def get(url):
 r=requests.get(url,headers={'User-Agent':'MarineDriveLocal/1.0'},timeout=45);r.raise_for_status();return r
def asset(name):
 try:
  data=get('https://api.polyhaven.com/files/'+name).json()
  meta=get('https://api.polyhaven.com/info/'+name).json()
  out={'name':name,'author':meta.get('authors'),'license':'CC0','source':'https://polyhaven.com/a/'+name,'size':meta.get('dimensions'),'maps':{}}
  for k in ('Diffuse','nor_gl','Rough','AO'):
   if k not in data:continue
   m=data[k]['1k'].get('jpg') or data[k]['1k'].get('png')
   if not m:continue
   url=m['url'];path=dest/(name+'_'+k+'.'+url.split('.')[-1])
   if not path.exists(): path.write_bytes(get(url).content)
   out['maps'][k]=url
  print(name,list(out['maps']),flush=True);return out
 except Exception as e:print(e,flush=True)
with cf.ThreadPoolExecutor(3) as pool:
 assets=list(pool.map(asset,['asphalt_02','brushed_concrete','coast_sand_01','chipped_concrete','clay_plaster','asphalt_04']))
(root/'PBR.json').write_text(json.dumps(assets,indent=2))
