import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from lib2 import *
import lib as _l
# The loop as an animation: Workspace now on the checkpoint story, from the first assumption to the path back to your words.
# Every frame is a drawing of the design. None is a screenshot of running code.
SX={1:220,2:420,3:620,4:860}; TY=420; DY=250
CR=['Everything','Checkpoint Lab','resume-import']
SENT='The importer must save each row and its checkpoint together.'
STEPS=[
 dict(n=1,cap='A task starts with a rule that nobody stated.',clock='10:01:20',t=1.3,sub='no session yet'),
 dict(n=1,cap='A chat works from that rule. Constellate records that it was given.',clock='10:02:40',t=2.7,c1='work',sub='1 session'),
 dict(n=1,cap='What it makes hangs below it.',clock='10:11:50',t=11.8,c1='work',f1=1,sub='1 session'),
 dict(n=2,cap='Another chat works on something else. The rule does not touch it.',clock='10:22:10',t=22.2,c1='end',f1=1,c2=1,sub='2 sessions so far, one after another'),
 dict(n=3,cap='A check fails: 23 of 24 rows.',clock='10:31:10',t=31.2,c1='end',f1=1,c2=1,k1=1,sub='2 sessions so far  ·  1 check failed',panel='check'),
 dict(n=4,cap='A reviewer chat reads the rule and the failed check.',clock='10:37:00',t=37.0,c1='end',f1=1,c2=1,k1=1,c3='work',sub='3 sessions so far, one after another'),
 dict(n=4,cap='It proposes a new rule. It can propose. It cannot decide.',clock='10:45:30',t=45.5,c1='end',f1=1,c2=1,k1=1,c3='wait',r2='proposed',lane=1,panel='thread',comp='',sub='3 sessions so far  ·  1 waits on you'),
 dict(n=5,cap='You answer in your own words.',clock='10:46:10',t=46.2,c1='end',f1=1,c2=1,k1=1,c3='wait',r2='proposed',lane=1,panel='thread',comp='The importer must save',sub='3 sessions so far  ·  1 waits on you'),
 dict(n=5,cap='You answer in your own words.',clock='10:46:30',t=46.5,c1='end',f1=1,c2=1,k1=1,c3='wait',r2='proposed',lane=1,panel='thread',comp='The importer must save each row and its',sub='3 sessions so far  ·  1 waits on you'),
 dict(n=5,cap='You answer in your own words.',clock='10:46:50',t=46.8,c1='end',f1=1,c2=1,k1=1,c3='wait',r2='proposed',lane=1,panel='thread',comp=SENT,sub='3 sessions so far  ·  1 waits on you'),
 dict(n=6,cap='Your sentence is the rule. One query finds what was made under the old one.',clock='10:47:10',t=47.2,c1='end',f1=1,c2=1,k1=1,c3='rest',r2='you',impact=1,panel='impact',sub='You changed a rule at 10:47  ·  1 file was made under the old one'),
 dict(n=7,cap='A fresh chat gets the task id and nothing else. It reads the rule.',clock='10:49:40',t=49.7,c1='end',f1=1,c2=1,k1=1,c3='end',r2='you',impact=1,c4='work',panel='chat4',sub='4 sessions so far, one after another'),
 dict(n=7,cap='It fixes the importer.',clock='10:55:20',t=55.3,c1='end',f1=1,c2=1,k1=1,c3='end',r2='you',impact=1,c4='work',f4=1,panel='chat4',sub='4 sessions so far, one after another'),
 dict(n=8,cap='The check passes: 24 of 24 rows.',clock='10:58:10',t=58.2,c1='end',f1=1,c2=1,k1=1,c3='end',r2='you',impact=1,c4='work',f4=1,k4=1,panel='chat4',sub='A fresh chat read the rule and fixed the importer  ·  the check passes'),
 dict(n=8,cap='Why did it pass? Follow the line back.',clock='10:58:30',t=58.5,c1='end',f1=1,c2=1,k1=1,c3='end',r2='you',c4='work',f4=1,k4=1,path=1,panel='steps',sub='A fresh chat read the rule and fixed the importer  ·  the check passes'),
 dict(n=8,cap='Why did it pass? Follow the line back.',clock='10:58:30',t=58.5,c1='end',f1=1,c2=1,k1=1,c3='end',r2='you',c4='work',f4=1,k4=1,path=2,panel='steps',sub='A fresh chat read the rule and fixed the importer  ·  the check passes'),
 dict(n=8,cap='Why did it pass? Follow the line back.',clock='10:58:30',t=58.5,c1='end',f1=1,c2=1,k1=1,c3='end',r2='you',c4='work',f4=1,k4=1,path=3,panel='steps',sub='A fresh chat read the rule and fixed the importer  ·  the check passes'),
 dict(n=8,cap='Why did it pass? Follow the line back.',clock='10:58:30',t=58.5,c1='end',f1=1,c2=1,k1=1,c3='end',r2='you',c4='work',f4=1,k4=1,path=4,panel='steps',sub='A fresh chat read the rule and fixed the importer  ·  the check passes'),
 dict(n=8,cap='From a result to the sentence you typed. Five hops in the graph.',clock='10:58:30',t=58.5,c1='end',f1=1,c2=1,k1=1,c3='end',r2='you',c4='work',f4=1,k4=1,path=5,panel='steps',sub='A fresh chat read the rule and fixed the importer  ·  the check passes'),
]
def decision_head():
    cap(150,196,'Decision'); mono(150+tw('DECISION',10.5,500)+16,196,'import.checkpoint',12,T)
def made(x,y0,y1,stroke=E,sw=1,dash=''): line(x,y0,x,y1,stroke,sw,dash)
def sect(y,title,n,color=T3):
    line(1100,y,1420,y,LN); cap(1100,y+24,f'{title}  ·  {n}',color); return y+48
def row(y,m,left,right='',sub='',subc=T2):
    disc(1109,y-4,m); tx(1126,y,left,12.5,T); tx(1420,y,right,11.5,T3,400,'end'); y+=24
    if sub: mono(1126,y-2,sub,11,subc); y+=22
    return y
def caption(n,text):
    # the story line of the animation: not part of the application
    y=782; w_=tw(text,17,600)+86
    rect(150,y-26,w_,40,PR,LS,1,20); circ(172,y-6,11,'none',T,1.5); tx(172,y-1,str(n),12.5,T,700,'middle'); tx(194,y,text,17,T,600)
    tx(1058,74,'DESIGN PREVIEW  ·  ANIMATED MOCK-UP',10.5,T3,500,'end',ls=0.5)
def draw(i,s):
    g=lambda k,d=None: s.get(k,d)
    begin(); head('Workspace now  ·  task','resume-import','Recover every input row exactly once after an interruption  ·  '+g('sub') if i<10 else g('sub'))
    decision_head(); p=g('path',0); dim=0.45 if p else 1; imp=g('impact') and not p
    r2=g('r2'); c1,c3,c4=g('c1'),g('c3'),g('c4')
    # deliveries
    if c1:
        if imp: line(SX[1]+18,DY+15,SX[1]+2,TY-18,WARN,1.75,'5 4'); plabel(SX[1]+16,340,'ctx-import-01',WARN,'start')
        elif p: line(SX[1]+18,DY+15,SX[1]+2,TY-18,E,1)
        else: line(SX[1]+18,DY+15,SX[1]+2,TY-18,T3,1.25); plabel(SX[1]+16,340,'ctx-import-01','#9299ab','start')
    if c3:
        if r2=='you': line(250,DY+12,SX[3]-12 if p else SX[3]-34,TY-12 if p else TY-28,E,1)
        else: line(250,DY+12,SX[3]-34,TY-28,T3,1.25); plabel(432,336,'ctx-review-01')
    # revisions
    if r2=='you':
        rev(240,DY,'old','R1','replaced at 10:47','Save the cursor, then write the row.',op=0.6 if p else 1)
        if not p:
            arrow(560,DY,410,DY,T3,1.25); cap(485,DY-9,'replaces',anchor='middle')
            rev(590,DY,'you','R2','said by you, 10:47',SENT,sel=bool(imp) and not c4)
            if c3=='rest': line(598,DY+22,SX[3]-2,TY-42,T2,1.5); plabel(SX[3]+12,338,'sent by you, 10:47',T2,'start')
            else: line(594,DY+16,SX[3]-2,TY-16,E,1)
        else:
            line(594,DY+16,SX[3]-2,TY-16,E,1)
            if p>=5:
                you(590,186); tx(608,190.5,'You, 10:47',12.5,T,600); tx(616+tw('You, 10:47',12.5,600),190.5,'typed as your answer to chat 3',11.5,T3)
                line(590,196,590,DY-17,T,2)
            rev(590,DY,'you','R2','said by you',SENT,sel=(p==4))
    else:
        rev(240,DY,'assumed','R1','an assumption, 10:01','Save the cursor, then write the row.')
        if r2=='proposed':
            line(SX[3]-6,TY-44,590+4,DY+18,WARN,1.5,'2 4'); plabel(SX[3]+34,330,'proposes',WARN,'start')
            rev(590,DY,'proposed','R2','proposed by chat 3, waits on you','Write each row and its checkpoint in one transaction.')
    if c4:
        hot=p>=4
        line(601,DY+11,SX[4]-26,TY-33,T if (hot or not p) else E,2 if (hot or not p) else 1)
        if hot or not p: plabel(724,330,'ctx-import-02  ·  tool returned 10:49',T)
    # the trail and the sessions
    line(150,TY,1010,TY,LN,1.5)
    if c1=='work': sess(SX[1],TY,'chat 1','Implementer','since 10:02',st='work')
    elif c1:
        sess(SX[1],TY,'chat 1','Implementer','10:02 to 10:12',op=dim)
        if imp: tag(SX[1]+24,TY-17,'worked from R1',WARN,'start')
    if g('c2'):
        o2=0.45 if (imp or p) else 1; sess(SX[2],TY,'chat 2','Exporter','10:14 to 10:22',op=o2)
        if imp and not c4: tag(SX[2]+24,TY-17,'not affected',T3,'start')
    if c3=='end': sess(SX[3],TY,'chat 3','Reviewer','10:36 to 10:48',op=dim)
    elif c3: sess(SX[3],TY,'chat 3','Reviewer','since 10:36',st=c3)
    if c4:
        sess(SX[4],TY,'chat 4','Implementer','since 10:49',st='work')
        if p==3: poly(hexpts(SX[4],TY,31),'none',T,2)
        tag(SX[4]+48,TY-34,'got the task id only',T2,'start')
    # what they made
    if g('f1'):
        y0=500 if c1=='work' else 474
        if imp:
            made(SX[1],500,548,WARN,1.5); filen(SX[1],560,'ImportBatch.cs@1',stroke=WARN)
            if g('k1'): made(SX[1],570,628,WARN,1.5); chk(SX[1],640,False,'Stopped at row 17','23 of 24 rows  ·  10:31')
        else:
            made(SX[1],526 if c1=='work' else 500,548); filen(SX[1],560,'ImportBatch.cs@1',op=dim)
            if g('k1'):
                made(SX[1],570,628); chk(SX[1],640,False,'Stopped at row 17','23 of 24 rows  ·  10:31',op=dim,sel=(g('panel')=='check'))
                if r2=='proposed': tag(SX[1]+17,676+12,'cited by chat 3',WARN,'start')
    if g('c2'): made(SX[2],500,548); filen(SX[2],560,'SummaryExport.cs@1',op=0.45 if (imp or p) else 1)
    if g('f4'):
        w1=T if p>=3 else E; made(SX[4],526,548,w1,2 if p>=3 else 1); filen(SX[4],560,'ImportBatch.cs@2',stroke=T if p>=2 else T2,sel=(p==2))
        if g('k4'):
            w2=T if p>=2 else E; made(SX[4],569,625,w2,2 if p>=2 else 1)
            chk(SX[4],640,True,'Stopped at row 17','24 of 24 rows  ·  10:58',sel=(p>=1))
            if p: made(SX[4],655,684,E,1); chk(SX[4],696,True,'Read the rule before it edited','AgentEval  ·  10:58')
    caption(g('n'),g('cap'))
    # the frame
    strip=[]; t=g('t')
    for (a_,b_) in ((2,12),(14,22),(36,48),(49,60)):
        if t>=a_: strip.append((a_,min(b_,t),'CP'))
    st='wait' if c3=='wait' else ('work' if (c1=='work' or c3=='work' or c4) else 'rest')
    used=1+int(t/15); chips=[{'m':'CP','st':st,'before':58,'sess':used,'label':f'{58+used}%  ·  resets 1 Dec'}]
    pn=g('panel','rule'); comp=None; lane=None
    if g('lane'): lane=[('CP','Chat 3 proposes a new rule for import.checkpoint','1:20',[('Answer in your words','p'),('Not now','o')])]
    if g('comp') is not None:
        comp={'to':('CP','Copilot  ·  chat 3'),'note':'answers its proposal','deliver':'Your sentence becomes the rule, word for word'}
        if g('comp'): comp['text']=g('comp')
        else: comp['ph']='Answer in your own words'
    frame2(CR,1,1 if pn=='thread' else 0,chips,lane=lane,clock=g('clock'),t=t,strip=strip,comp=comp,dots=(1,) if lane else (),wait=45 if lane else None)
    if pn=='rule':
        y=insp('dec','Decision','import.checkpoint','Save the cursor, then write the row.','An assumption, made when the task started at 10:01. Nobody has stated this rule.',[])
        n=(1 if c1 else 0)+(1 if c3 else 0)
        if n:
            y=sect(y-6,'Received by',n); y=row(y,'CP','chat 1  ·  Implementer','tool returned, 10:02')
            if c3: y=row(y,'CP','chat 3  ·  Reviewer','tool returned, 10:36')
        para(1100,y+8,'A dashed diamond is an assumption. It stands until you say something about it.',320,11.5,T3,17)
    elif pn=='check':
        y=108; rect(1100,y-11,13,13,'none',CRIT,1.5,3); line(1103.4,y-7.6,1109.6,y-1.4,CRIT,1.5); line(1109.6,y-7.6,1103.4,y-1.4,CRIT,1.5); cap(1122,y,'Check'); mono(1420,y,'r1-17-before',11.5,T3,'end'); y+=30
        y=para(1100,y,'Failed: 23 of 24 rows',320,15,T,21,600)+3
        y=para(1100,y,'The importer was stopped at row 17, before its commit, and started again. Row 17 never arrived.',320,13,T2,20)+12
        y=sect(y,'Ran against',1); y=row(y,'CP','ImportBatch.cs@1','written by chat 1')
        para(1100,y+8,'A check is tied to the version of the file it ran against, and through it to the rule that file was written under.',320,11.5,T3,17)
    elif pn=='thread':
        thread([('sep','GitHub Copilot  ·  chat 3  ·  Reviewer'),('tool','read_decision import.checkpoint: R1'),('tool','read_evidence r1-17-before: 23 of 24'),('sep',''),
            ('agent','CP','10:45','The importer saves its cursor before it writes the row. If it stops between the two, that row is lost. The check at row 17 shows it: 23 of 24 rows arrived. I propose a new rule.'),
            ('gate','Proposes R2 for import.checkpoint','1:20'),('code',['Write each row and its checkpoint','in one transaction.']),])
        para(1100,412,'An agent can propose a rule and bring evidence. It becomes a rule when you say it. Constellate keeps your sentence as you wrote it and links the rule to it.',320,11.5,T3,17)
    elif pn=='impact':
        y=108; diamond(1106,y-4,6,stroke=T,sw=1.5,fill='none'); circ(1106,y-4,1.8,T); cap(1122,y,'Decision'); mono(1420,y,'import.checkpoint',11.5,T3,'end'); y+=30
        y=para(1100,y,SENT,320,15,T,21,600)+3
        y=para(1100,y,'Said by you at 10:47, in answer to chat 3. It replaces R1, which was an assumption.',320,13,T2,20)+12
        y=sect(y,'Worked from R1',1,WARN); y=row(y,'CP','chat 1  ·  Implementer','ended 10:12','ImportBatch.cs@1  ·  check failed',WARN)
        y=sect(y+2,'Told',1); y=row(y,'CP','chat 3  ·  Reviewer','sent by you, 10:47')
        y=sect(y+2,'Not affected',1); y=row(y,'CP','chat 2  ·  Exporter','holds summary.format')
        y=acts(y+2,[('Start a fresh session','p'),('Show on timeline','o')])
        para(1100,y+4,'This list is one query over the ledger: every session that received a revision which is no longer the head.',320,11.5,T3,17)
    elif pn=='chat4':
        rows=[('Started with','The task id, resume-import','text'),('Read from the mind','import.checkpoint R2, at 10:49','text')]
        if g('f4'): rows.append(('Wrote','ImportBatch.cs@2','mono'))
        if g('k4'): rows.append(('Check','r2-17-before passed: 24 of 24 rows','text'))
        y=insp('CP','Session','chat 4','GitHub Copilot  ·  Implementer','A fresh chat. Nobody told it about the rule. It asked the mind, and the answer is recorded as a delivery.',rows)
        para(1100,y+6,'Chat 1, its file and its failed check stay amber: they were made under the rule you replaced.',320,11.5,T3,17)
    elif pn=='steps':
        y=108; rect(1100,y-11,13,13,'none',GOOD,1.5,3); path(f'M 1103.2 {y-4.4} L 1105.6 {y-1.8} L 1110 {y-7.2}',GOOD,1.5); cap(1122,y,'Check'); mono(1420,y,'r2-17-before',11.5,T3,'end'); y+=30
        y=para(1100,y,'Passed: 24 of 24 rows',320,15,T,21,600)+3
        y=para(1100,y,'The importer was stopped at row 17, before its commit, and started again. Every row arrived once.',320,13,T2,20)+12
        line(1100,y,1420,y,LN); cap(1100,y+24,'How it came to pass'); y+=50
        steps=[('Check r2-17-before','passed at 10:58'),('ImportBatch.cs@2','written by chat 4'),('Chat 4, Implementer','started with the task id and nothing else'),('Packet ctx-import-02','returned by read_decision at 10:49'),('import.checkpoint R2','proposed by chat 3, on the evidence of r1-17-before'),('You, 10:47','')]
        shown={1:1,2:2,3:3,4:5,5:6}[p]
        for j,(a_,b_) in enumerate(steps[:shown]):
            last=j==len(steps)-1
            if j<shown-1: line(1105,y+4,1105,y+38,LS,1)
            circ(1105,y-4,3.5,T if (last or j==shown-1) else G,T if (last or j==shown-1) else LS,1.25); tx(1122,y,a_,12.5,T,600 if (last or j==shown-1) else 400)
            if b_: tx(1122,y+17,b_,11.5,T3)
            y+=42 if not last else 12
        if shown==6:
            rect(1122,y,298,56,R,LS,1,6); para(1134,y+22,SENT,276,13,T,19); acts(y+70,[('Open the check','o'),('Show the query','o')])
    end(f'loop-{i:02d}')
_l.OUT=os.path.join(os.path.dirname(os.path.abspath(__file__)),'anim'); os.makedirs(_l.OUT,exist_ok=True)
import lib2 as _l2
for i,s in enumerate(STEPS): draw(i,s)
print('frames',len(STEPS))
