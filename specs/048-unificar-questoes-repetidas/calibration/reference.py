import json,re,html,unicodedata,sys,collections
from multiprocessing import Pool
FOOT=re.compile(r'(pmrp|vnsp|vunesp)\s*\d{3,}.{0,80}?(?=$|\n)|confidencial até[^\n]*',re.I)
def norm(h):
    t=html.unescape(re.sub(r'<[^>]+>','\n',h)); t=FOOT.sub(' ',t)
    t=unicodedata.normalize('NFD',t.lower()); return ''.join(c for c in t if c.isalnum() and c.isascii())
def words(h):
    t=unicodedata.normalize('NFD',html.unescape(re.sub(r'<[^>]+>',' ',h)).lower()); t=''.join(c for c in t if not unicodedata.combining(c)); return set(re.findall(r'\w{3,}',t))
def lev(a,b):  # Myers bit-parallel
    if not a: return len(b)
    if not b: return len(a)
    P=collections.defaultdict(int)
    for i,c in enumerate(a): P[c]|=1<<i
    m=len(a);full=(1<<m)-1;hi=1<<(m-1);pv=full;mv=0;s=m
    for c in b:
        e=P.get(c,0);x=e|mv;h=(((e&pv)+pv)^pv)|e;ph=mv|~(h|pv)&full;mh=pv&h
        if ph&hi:s+=1
        if mh&hi:s-=1
        ph=(ph<<1|1)&full;mh=(mh<<1)&full;pv=mh|~(x|ph)&full;mv=ph&x
    return s
def sim(a,b):
    return 1.0 if a==b else 1-lev(a,b)/max(len(a),len(b))
def score(p):
    a,b=Q[p[0]],Q[p[1]]
    st=sim(a['s'],b['s']); left=list(b['a']); tot=0
    for x in a['a']:
        if not left: break
        v=[sim(x,y) for y in left]; k=max(range(len(v)),key=v.__getitem__); tot+=v[k]; left.pop(k)
    n=max(len(a['a']),len(b['a'])); al=tot/n if n else st
    return p[0],p[1],round(st,3),round(al,3)
def load(f):
    global Q
    Q=json.load(open(f,encoding='utf-8'))
    for q in Q: q['s']=norm(q['st']); q['a']=[norm(x) for x in q['alts']]; q['w']=words(q['st']+' '+' '.join(q['alts'])); q['e']={e['ExamId'] for e in q['exams']}
if __name__=='__main__':
    d,name=sys.argv[1:]; f=f'{d}/{name}.json'; load(f); c=[]
    for i,a in enumerate(Q):
        for j in range(i+1,len(Q)):
            b=Q[j]
            if a['type']==b['type'] and not a['e']&b['e'] and a['w'] and len(a['w']&b['w'])>=.45*max(1,min(len(a['w']),len(b['w']))): c.append((i,j))
    with Pool(4,load,(f,)) as p: r=p.map(score,c,chunksize=200)
    r=[(Q[i]['id'],Q[j]['id'],s,a) for i,j,s,a in r]
    json.dump(r,open(f'{d}/{name}-ref.json','w'))
    h=collections.Counter((min(s,a)*20//1/20) for _,_,s,a in r); print(name,len(c),'cand; hist min(st,alt):',{round(k,2):h[k] for k in sorted(h,reverse=True)[:12]})
