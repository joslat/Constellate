import re, os, sys, json, collections
from neo4j import GraphDatabase
ROOTS=sys.argv[1:]
KW=('MATCH','OPTIONAL MATCH','MERGE','CREATE','CALL','UNWIND','WITH','RETURN','SHOW','DROP','FOREACH','DETACH','PROFILE','EXPLAIN')
lits=[]
for root in ROOTS:
    for dp,dn,fn in os.walk(root):
        if '/obj' in dp or '/bin' in dp: continue
        for f in fn:
            if not f.endswith('.cs'): continue
            p=os.path.join(dp,f); s=open(p,encoding='utf-8',errors='replace').read()
            # raw string literals (optionally interpolated)
            for m in re.finditer(r'(\$*)"""(.*?)"""',s,flags=re.S):
                lits.append((p,len(m.group(1)),m.group(2)))
            s2=re.sub(r'\$*""".*?"""','',s,flags=re.S)
            for m in re.finditer(r'(\$?)@"((?:[^"]|"")*)"',s2,flags=re.S):
                lits.append((p,len(m.group(1)),m.group(2).replace('""','"')))
            s3=re.sub(r'\$?@"(?:[^"]|"")*"','',s2,flags=re.S)
            for m in re.finditer(r'(\$?)"((?:[^"\\\n]|\\.)*)"',s3):
                t=m.group(2)
                if len(t)>30: lits.append((p,len(m.group(1)),t.replace('\\"','"').replace('\\n','\n')))
stmts=[]
for p,dollars,t in lits:
    q=t.strip()
    if not q.upper().startswith(KW): continue
    if len(q)<25 or not re.search(r'\b(RETURN|SET|CREATE|MERGE|DELETE|YIELD|INDEX|CONSTRAINT|SHOW|REMOVE)\b',q,flags=re.I): continue
    templ=False
    if dollars:
        hole=r'\{\{[^{}]*\}\}' if dollars>=2 else r'\{[^{}]*\}'
        if re.search(hole,q):
            templ=True
            def sub(m):
                pre=q[max(0,m.start()-14):m.start()]
                if re.search(r'(\.\.|LIMIT\s+|SKIP\s+|\*\d*|dimensions`?:\s*)$',pre,flags=re.I): return '4'
                if pre.rstrip().endswith(':') or pre.endswith('`'): return 'Lbl'
                if pre.endswith("'"): return 'x'
                return ''
            q=re.sub(hole,sub,q)
    stmts.append((p,templ,q))
seen=set(); uniq=[]
for p,templ,q in stmts:
    k=re.sub(r'\s+',' ',q)
    if k in seen: continue
    seen.add(k); uniq.append((p,templ,q))
def params(q):
    d={}
    for n in set(re.findall(r'\$([A-Za-z_][A-Za-z0-9_]*)',q)):
        l=n.lower()
        if 'embed' in l or 'vector' in l: d[n]=[0.1,0.2,0.3,0.4]
        elif re.search(r'(limit|top|^k$|fetchk|count|skip|max|min|threshold|score|size|hops|depth|dim|weight|alpha|gamma|days|hours|window|offset|page)',l): d[n]=5
        elif re.search(r'(ids|list|items|batch|rows|names|labels|types|keys|values|tags|sessions|entities|facts|props)$',l): d[n]=[]
        elif re.search(r'(props|properties|metadata|map)$',l): d[n]={}
        elif re.search(r'^(is|has|include|only|force)|enabled$|flag$',l): d[n]=True
        else: d[n]='x'
    return d
drv=GraphDatabase.driver('bolt://127.0.0.1:17687',auth=None)
res=[];
with drv.session() as s:
    info=s.run("CALL dbms.components() YIELD name, versions RETURN name, versions").data(); print('server:',info)
    for p,templ,q in uniq:
        ddl=bool(re.match(r'\s*(CREATE\s+(CONSTRAINT|VECTOR|FULLTEXT|RANGE|TEXT|POINT|LOOKUP)?\s*INDEX|CREATE\s+CONSTRAINT|DROP\s+|SHOW\s+)',q,flags=re.I))
        text=q if ddl else 'EXPLAIN '+q
        try:
            s.run(text,params(q)).consume(); res.append((p,templ,ddl,q,None))
        except Exception as e:
            msg=re.sub(r'\s+',' ',str(e))[:260]; res.append((p,templ,ddl,q,msg))
json.dump([{'file':os.path.relpath(p,'/tmp/h/amd/src'),'templ':t,'ddl':d,'q':q,'err':e} for p,t,d,q,e in res],open('/tmp/amtest/results.json','w'))
tot=len(res); ok=sum(1 for r in res if r[4] is None)
print(f'statements: {tot}  ok: {ok}  failed: {tot-ok}')
for name,sel in [('plain',lambda r:not r[1]),('templated',lambda r:r[1]),('schema DDL',lambda r:r[2])]:
    g=[r for r in res if sel(r)]; print(f'  {name}: {sum(1 for r in g if r[4] is None)}/{len(g)} ok')
def norm(m):
    m=re.sub(r"'[^']*'","'…'",m); m=re.sub(r'\d+','N',m); return m[:120]
c=collections.Counter(norm(r[4]) for r in res if r[4])
for m,n in c.most_common(22): print(f'{n:4d} × {m}')
