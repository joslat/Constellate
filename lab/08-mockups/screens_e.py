import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from lib2 import *
# Workspace now, one harness: the checkpoint story. Sessions on a trail in time order, the decision they were
# given above them, what they made below them.
SX={1:220,2:420,3:620,4:860}; TY=420; DY=250
CR=['Everything','Checkpoint Lab','resume-import']
def decision_head():
    cap(150,196,'Decision'); mono(150+tw('DECISION',10.5,500)+16,196,'import.checkpoint',12,T)
def also(y,dim=False):
    cap(150,y,'Also in this task'); x=150+tw('ALSO IN THIS TASK',10.5,500)+20
    diamond(x+7,y-4,6,stroke=T2,sw=1.25,fill=G); circ(x+7,y-4,1.6,T2); mono(x+22,y,'summary.format',11.5,T2)
    tx(x+30+tw('summary.format',11.5,400,'m'),y,'R1, said by you at 10:00. Chat 2 holds it. This change does not touch it.',11.5,T3)
def made(x,y0,y1,stroke=E,sw=1,dash=''): line(x,y0,x,y1,stroke,sw,dash)
def col_chat1(op=1,warn=False):
    c=WARN if warn else E; made(SX[1],500,548,c,1.5 if warn else 1); filen(SX[1],560,'ImportBatch.cs@1',op=op,stroke=WARN if warn else T2)
    made(SX[1],570,628,c,1.5 if warn else 1); chk(SX[1],640,False,'Stopped at row 17','23 of 24 rows  ·  10:31',op=op)
def col_chat2(op=1): made(SX[2],500,548); filen(SX[2],560,'SummaryExport.cs@1',op=op)
def now_waiting():
    begin(); head('Workspace now  ·  task','resume-import','Recover every input row exactly once after an interruption  ·  3 sessions so far, one after another')
    decision_head()
    line(SX[1]+18,DY+15,SX[1]+2,TY-18,T3,1.25); plabel(SX[1]+16,340,'ctx-import-01','#9299ab','start')
    line(250,DY+12,SX[3]-34,TY-28,T3,1.25); plabel(432,336,'ctx-review-01')
    rev(240,DY,'assumed','R1','an assumption, 10:01','Save the cursor, then write the row.')
    line(SX[3]-6,TY-44,590+4,DY+18,WARN,1.5,'2 4'); plabel(SX[3]+34,330,'proposes',WARN,'start')
    rev(590,DY,'proposed','R2','proposed by chat 3, waits on you','Write each row and its checkpoint in one transaction.')
    line(150,TY,1010,TY,LN,1.5)
    sess(SX[1],TY,'chat 1','Implementer','10:02 to 10:12'); sess(SX[2],TY,'chat 2','Exporter','10:14 to 10:22')
    sess(SX[3],TY,'chat 3','Reviewer','since 10:36',st='wait')
    col_chat1(); tag(SX[1]+17,676+12,'cited by chat 3',WARN,'start'); col_chat2()
    also(748)
    tx(150,786,'Above a session: what it was given. Below it: what it made. A dashed diamond is not yet a rule of yours.',11.5,T3)
    comp={'to':('CP','Copilot  ·  chat 3'),'text':'The importer must save each row and its checkpoint together.','note':'answers its proposal','deliver':'Your sentence becomes the rule, word for word'}
    chips=[dict(CP1[0],st='wait')]
    frame2(CR,1,1,chips,lane=[('CP','Chat 3 proposes a new rule for import.checkpoint','1:20',[('Answer in your words','p'),('Not now','o')])],clock='10:46:20',t=46.3,strip=STRIP[:3],comp=comp,dots=(1,),wait=45)
    thread([('sep','GitHub Copilot  ·  chat 3  ·  Reviewer'),('tool','read_decision import.checkpoint: R1'),('tool','read_evidence r1-17-before: 23 of 24'),('sep',''),
            ('agent','CP','10:45','The importer saves its cursor before it writes the row. If it stops between the two, that row is lost. The check at row 17 shows it: 23 of 24 rows arrived. I propose a new rule.'),
            ('gate','Proposes R2 for import.checkpoint','1:20'),('code',['Write each row and its checkpoint','in one transaction.']),])
    para(1100,412,'An agent can propose a rule and bring evidence. It becomes a rule when you say it. Constellate keeps your sentence as you wrote it and links the rule to it.',320,11.5,T3,17)
    end('now-a-waiting')

def sect(y,title,n,color=T3):
    line(1100,y,1420,y,LN); cap(1100,y+24,f'{title}  ·  {n}',color); return y+48
def row(y,m,left,right='',sub='',subc=T2):
    disc(1109,y-4,m); tx(1126,y,left,12.5,T); tx(1420,y,right,11.5,T3,400,'end'); y+=24
    if sub: mono(1126,y-2,sub,11,subc); y+=22
    return y
def now_impact():
    begin(); head('Workspace now  ·  task','resume-import','You changed a rule at 10:47  ·  1 file was made under the old one')
    decision_head()
    line(SX[1]+18,DY+15,SX[1]+2,TY-18,WARN,1.75,'5 4'); plabel(SX[1]+16,340,'ctx-import-01',WARN,'start')
    line(250,DY+12,SX[3]-34,TY-28,E,1)
    rev(240,DY,'old','R1','replaced at 10:47','Save the cursor, then write the row.')
    arrow(560,DY,410,DY,T3,1.25); cap(485,DY-9,'replaces',anchor='middle')
    rev(590,DY,'you','R2','said by you, 10:47','The importer must save each row and its checkpoint together.',sel=True)
    line(598,DY+22,SX[3]-2,TY-42,T2,1.5); plabel(SX[3]+12,338,'sent by you, 10:47',T2,'start')
    line(150,TY,1010,TY,LN,1.5)
    sess(SX[1],TY,'chat 1','Implementer','10:02 to 10:12'); tag(SX[1]+24,TY-17,'worked from R1',WARN,'start')
    sess(SX[2],TY,'chat 2','Exporter','10:14 to 10:22',op=0.45); tag(SX[2]+24,TY-17,'not affected',T3,'start')
    sess(SX[3],TY,'chat 3','Reviewer','since 10:36',st='rest')
    col_chat1(warn=True); col_chat2(op=0.45)
    also(748)
    tx(150,786,'Amber marks what was done under a rule that has since been replaced.',11.5,T3)
    frame2(CR,1,0,[dict(CP1[0],st='rest')],clock='10:47:40',t=47.7,strip=STRIP[:3])
    y=108; diamond(1106,y-4,6,stroke=T,sw=1.5,fill='none'); circ(1106,y-4,1.8,T); cap(1122,y,'Decision'); mono(1420,y,'import.checkpoint',11.5,T3,'end'); y+=30
    y=para(1100,y,'The importer must save each row and its checkpoint together.',320,15,T,21,600)+3
    y=para(1100,y,'Said by you at 10:47, in answer to chat 3. It replaces R1, which was an assumption.',320,13,T2,20)+12
    y=sect(y,'Worked from R1',1,WARN); y=row(y,'CP','chat 1  ·  Implementer','ended 10:12','ImportBatch.cs@1  ·  check failed',WARN)
    y=sect(y+2,'Told',1); y=row(y,'CP','chat 3  ·  Reviewer','sent by you, 10:47')
    y=sect(y+2,'Not affected',1); y=row(y,'CP','chat 2  ·  Exporter','holds summary.format')
    y=acts(y+2,[('Start a fresh session','p'),('Show on timeline','o')])
    para(1100,y+4,'This list is one query over the ledger: every session that received a revision which is no longer the head.',320,11.5,T3,17)
    end('now-b-impact')
def now_fresh():
    begin(); head('Workspace now  ·  task','resume-import','A fresh chat got the task id, read the rule and fixed the importer  ·  the check passes')
    decision_head(); d=0.45
    line(SX[1]+18,DY+15,SX[1]+2,TY-18,E,1); line(250,DY+12,SX[3]-12,TY-12,E,1); line(594,DY+16,SX[3]-2,TY-16,E,1)
    rev(240,DY,'old','R1','replaced at 10:47','Save the cursor, then write the row.',op=0.6)
    you(590,186); tx(608,190.5,'You, 10:47',12.5,T,600); tx(616+tw('You, 10:47',12.5,600),190.5,'typed as your answer to chat 3',11.5,T3)
    line(590,196,590,DY-17,T,2)
    rev(590,DY,'you','R2','said by you','The importer must save each row and its checkpoint together.')
    line(601,DY+11,SX[4]-26,TY-33,T,2); plabel(724,330,'ctx-import-02  ·  tool returned 10:49',T)
    line(150,TY,1010,TY,LN,1.5)
    sess(SX[1],TY,'chat 1','Implementer','10:02 to 10:12',op=d); sess(SX[2],TY,'chat 2','Exporter','10:14 to 10:22',op=d); sess(SX[3],TY,'chat 3','Reviewer','10:36 to 10:48',op=d)
    sess(SX[4],TY,'chat 4','Implementer','since 10:49',st='work'); tag(SX[4]+48,TY-34,'got the task id only',T2,'start')
    col_chat1(op=d); col_chat2(op=d)
    made(SX[4],526,548,T,2); filen(SX[4],560,'ImportBatch.cs@2',stroke=T); made(SX[4],569,625,T,2)
    chk(SX[4],640,True,'Stopped at row 17','24 of 24 rows  ·  10:58',sel=True)
    made(SX[4],655,684,E,1); chk(SX[4],696,True,'Read the rule before it edited','AgentEval  ·  10:58')
    also(748)
    tx(150,786,'The white line runs from the check back to your words. Every step on it is one relationship in the ledger.',11.5,T3)
    frame2(CR,1,0,CP1,clock='10:58:30',t=58.5,strip=STRIP)
    y=108; rect(1100,y-11,13,13,'none',GOOD,1.5,3); path(f'M 1103.2 {y-4.4} L 1105.6 {y-1.8} L 1110 {y-7.2}',GOOD,1.5); cap(1122,y,'Check'); mono(1420,y,'r2-17-before',11.5,T3,'end'); y+=30
    y=para(1100,y,'Passed: 24 of 24 rows',320,15,T,21,600)+3
    y=para(1100,y,'The importer was stopped at row 17, before its commit, and started again. Every row arrived once.',320,13,T2,20)+12
    line(1100,y,1420,y,LN); cap(1100,y+24,'How it came to pass'); y+=50
    steps=[('Check r2-17-before','passed at 10:58'),('ImportBatch.cs@2','written by chat 4'),('Chat 4, Implementer','started with the task id and nothing else'),('Packet ctx-import-02','returned by read_decision at 10:49'),('import.checkpoint R2','proposed by chat 3, on the evidence of r1-17-before'),('You, 10:47','')]
    for i,(a_,b_) in enumerate(steps):
        last=i==len(steps)-1
        if not last: line(1105,y+4,1105,y+38,LS,1)
        circ(1105,y-4,3.5,T if last else G,T if last else LS,1.25); tx(1122,y,a_,12.5,T,600 if last else 400)
        if b_: tx(1122,y+17,b_,11.5,T3)
        y+=42 if not last else 12
    rect(1122,y,298,56,R,LS,1,6); para(1134,y+22,'The importer must save each row and its checkpoint together.',276,13,T,19)
    acts(y+70,[('Open the check','o'),('Show the query','o')])
    end('now-c-fresh')
def band(y,h,name,what):
    rect(120,y,920,h,P,LN,1,10,fo=0.55); bx_,by_=142,y+25
    bx_=1010-tw(what,11.5)-tw(name,11.5,400,'m')-22
    circ(bx_,by_-9,2.4,'none',T3,1.25); circ(bx_,by_+1,2.4,'none',T3,1.25); circ(bx_+8,by_-5,2.4,'none',T3,1.25); line(bx_,by_-6.6,bx_,by_-1.4,T3,1.25); path(f'M {bx_+8} {by_-2.6} Q {bx_+8} {by_+1} {bx_+2.4} {by_+1}',T3,1.25)
    tx(1020,by_,what,11.5,T3,400,'end'); mono(1010-tw(what,11.5),by_,name,11.5,T,'end')
def now_worktrees():
    begin(); head('Workspace now  ·  task','resume-import','2 worktrees, 2 live sessions  ·  one of them still works from the old rule')
    Dy=222; cap(150,176,'Decision'); mono(150+tw('DECISION',10.5,500)+16,176,'import.checkpoint',12,T)
    band(292,196,'checkpoint-lab','home checkout  ·  feature/resume-import'); band(504,196,'checkpoint-lab-tests','linked worktree  ·  tests/recovery')
    ya,yb=376,588
    line(SX[1]+18,Dy+15,SX[1]+2,ya-18,E,1); line(250,Dy+12,SX[3]-30,ya-22,E,1)
    path(f'M 226 {Dy} H 92 V {yb} H 716',WARN,1.75,'5 4'); plabel(330,yb-9,'ctx-tests-01  ·  tool returned 10:40',WARN)
    rev(240,Dy,'old','R1','replaced at 10:47','Save the cursor, then write the row.')
    arrow(560,Dy,410,Dy,T3,1.25); cap(485,Dy-9,'replaces',anchor='middle')
    rev(590,Dy,'you','R2','said by you, 10:47','The importer must save each row and its checkpoint together.')
    line(597,Dy+15,SX[3]-1,ya-36,T2,1.5); plabel(SX[3]+2,268,'sent by you, 10:47',T2,'start')
    line(150,ya,1010,ya,LN,1.5); line(150,yb,1010,yb,LN,1.5)
    sess(SX[1],ya,'chat 1','Implementer','10:02 to 10:12'); sess(SX[2],ya,'chat 2','Exporter','10:14 to 10:22'); sess(SX[3],ya,'chat 3','Reviewer','since 10:36',st='rest',r=18)
    sess(760,yb,'chat 5','Tester','since 10:40',st='work',r=18); tag(760+42,yb-26,'still on R1',WARN,'start')
    tx(150,734,'One working store, in the home checkout, serves every worktree of the repository. Each worktree keeps its own .mind/ on its own branch.',11.5,T3)
    tx(150,754,'A band is a worktree. Sessions in different bands can run at the same time, and they read the same rules.',11.5,T3)
    frame2(CR,1,0,[dict(CP1[0],st='work',sess=7,label='65%  ·  resets 1 Dec')],lane=[('CP','Chat 5 still works from R1','0:25',[('Tell it now','p'),('At its next stop','o')])],clock='10:48:10',t=48.2,strip=STRIP[:3]+[(40,48.2,'CP')],dots=(1,),wait=47)
    y=insp('CP','Session','chat 5','GitHub Copilot  ·  Tester','It works in a linked worktree, at the same time as chat 3. Both read one working store.',
        [('Worktree','../checkpoint-lab-tests','mono'),('Branch','tests/recovery','mono'),('Holds','import.checkpoint R1, replaced at 10:47','text'),('Next','R2 is queued for it. It arrives when its turn ends.','text')])
    y=acts(y+2,[('Tell it now','p'),('At its next stop','o')])
    para(1100,y+4,'Constellate finds the home checkout through the common directory that Git reports, so a session in any worktree reaches the same store.',320,11.5,T3,17)
    end('now-d-worktrees')
def now_second():
    begin(); head('Workspace now  ·  task','resume-import','Handed over from GitHub Copilot to Claude Code at 11:20  ·  the rule went with it')
    decision_head()
    line(594,DY+16,SX[2]+6,TY-14,E,1)
    rev(240,DY,'old','R1','replaced at 10:47','Save the cursor, then write the row.',op=0.6)
    rev(590,DY,'you','R2','said by you, 10:47','The importer must save each row and its checkpoint together.')
    cx_=720; line(601,DY+12,cx_-16,TY-42,T,2); plabel(700,326,'ctx-import-03  ·  tool returned 11:21',T,'start')
    line(150,TY,1010,TY,LN,1.5)
    for i in range(3): poly(hexpts(184+22*i,TY,8),G,BLUE,1.5,0.6)
    tx(206,TY+32,'chats 1 to 3',12,T2,400,'middle'); mono(206,TY+49,'ended',10.5,T3,'middle')
    sess(SX[2],TY,'chat 4','Implementer','10:49 to 11:20')
    line(SX[2]+15,TY,cx_-42,TY,T2,2); rect(556,TY-9,18,18,G,T2,1.5,4); line(560.5,TY-3,569.5,TY-3,T2,1.25); line(560.5,TY+1,569.5,TY+1,T2,1.25); line(560.5,TY+5,566,TY+5,T2,1.25)
    cap(565,TY-20,'hand-over, 11:20',T2,'middle'); mono(565,TY+27,'task  ·  packet  ·  branch  ·  note',10,T3,'middle')
    sess(cx_,TY,'session 1','Implementer','since 11:20',m='CC',st='work')
    made(SX[2],500,548); filen(SX[2],560,'ImportBatch.cs@2'); made(SX[2],570,628); chk(SX[2],640,True,'Stopped at row 17','24 of 24 rows  ·  10:58')
    made(cx_,526,548); filen(cx_,560,'ImportBatch.cs@3'); made(cx_,570,628); chk(cx_,640,True,'Stopped at row 7, after its commit','running',run=True)
    also(748)
    tx(150,786,'A rule you stated in a Copilot chat, read by Claude Code through the same tool. A session carries the colour of its harness.',11.5,T3)
    chips=[{'m':'CP','st':'rest','before':92,'sess':4,'label':'96%','state':'low'},{'m':'CC','st':'work','before':27,'sess':4,'label':'31%','hearts':5}]
    frame2(CR,1,0,chips,clock='11:26:10',t=86.2,win=(15,90),strip=[(36,48,'CP'),(49,80,'CP'),(80,86.2,'CC')])
    y=insp('CC','Session','session 1','Claude Code  ·  Implementer','It continues chat 4. Copilot had used 96% of this month, the overseer proposed the hand-over, and you agreed.',
        [('Came with it','The task, a packet with import.checkpoint R2 and summary.format R1, and a note of 3 lines','text'),('Branch','feature/resume-import at 4c1d9e2','mono'),('Read from the mind','import.checkpoint R2, at 11:21','text'),('Transcript of chat 4','Stays with Copilot. The note points to it.','text')])
    acts(y+2,[('Open the note','o'),('Show on timeline','o')])
    end('now-e-second-harness')
for f in (now_waiting,now_impact,now_fresh,now_worktrees,now_second): f()
print('e done')
